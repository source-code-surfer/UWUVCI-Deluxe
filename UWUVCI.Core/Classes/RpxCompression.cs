using System;
using System.IO;
using System.IO.Compression;

namespace UWUVCI_AIO_WPF.Classes
{
    // Clean-room RPX/RPL compress/decompress matching wiiurpxtool's observable behavior.
    // Format facts (public RPX/RPL spec, reverseengineering.wiki "Fact:RPX and RPL",
    // Hykem format research) and the behavior verified against a real RPX:
    //
    // - Deflated-section payload (SHF_RPL_ZLIB = 0x08000000):
    //       BE u32 inflated size, immediately followed by a zlib stream (0x78 0x9C ...).
    //   There is NO CRC field inside the payload.
    // - Per-section CRC32 lives in the separate .crcs section (SHT_RPL_CRCS = 0x80000003),
    //   one u32 per section, computed over each section's UNCOMPRESSED content.
    // - Decompress (-d): sections are emitted in ascending original-file-offset order,
    //   each relinked to a running 0x40-aligned offset; deflated sections are inflated and
    //   their SHF_RPL_ZLIB flag cleared; the ELF header and the .crcs table are rewritten.
    // - Compress (-c): zlib level 6; small sections (< 16 KiB) are only compressed when the
    //   result is strictly smaller (else kept raw); larger sections are always compressed.
    public static class RpxCompression
    {
        private const uint DeflatedFlag = 0x08000000;
        private const uint TypeCrcs = 0x80000003;
        private const uint TypeFileInfo = 0x80000004;
        private const ushort RpxEType = 0xFE01;
        private const int Chunk = 16384;

        private struct Section
        {
            public uint Name, Type, Flags, Addr, Offset, Size, Link, Info, Align, EntSize;
        }

        public static byte[] InflateSection(byte[] section)
        {
            if (section.Length < 5)
                throw new InvalidDataException("Section too small.");

            uint inflatedSize = ReadBeU32(section, 0);
            byte[] deflated = new byte[section.Length - 4];
            Buffer.BlockCopy(section, 4, deflated, 0, deflated.Length);
            return InflateRaw(deflated, (int)inflatedSize);
        }

        public static byte[] DeflateSection(byte[] inflated)
        {
            byte[] deflated = DeflateRaw(inflated);
            var output = new byte[4 + deflated.Length];
            WriteBeU32(output, 0, (uint)inflated.Length);
            Buffer.BlockCopy(deflated, 0, output, 4, deflated.Length);
            return output;
        }

        public static byte[] Decompress(byte[] rpx)
        {
            int pos = 0;
            ReadHeader(rpx, ref pos, out ushort shnum, out uint shoff, out ushort shentsize);
            Section[] sections = ReadSections(rpx, shoff, shentsize, shnum);

            int[] order = SortByOffset(sections);

            using var output = new MemoryStream(rpx.Length + 1024 * 1024);
            // ELF header (52 bytes) + 12 zero bytes, then zero-pad up to the section-header table end.
            output.Write(rpx, 0, 52);
            WriteBeU32(output, 0);
            WriteBeU32(output, 0);
            WriteBeU32(output, 0);
            uint shdrDataEnd = shoff + (uint)(shnum * shentsize);
            PadTo(output, shdrDataEnd);

            uint[] crcs = new uint[shnum];
            uint crcDataOffset = 0;

            foreach (int i in order)
            {
                Section s = sections[i];
                sections[i].Offset = (uint)output.Length;

                byte[] raw = ReadRange(rpx, (int)s.Offset, (int)s.Size);
                byte[] content;
                if ((s.Flags & DeflatedFlag) != 0)
                {
                    content = InflateSection(raw);
                    sections[i].Size = (uint)content.Length;
                    sections[i].Flags &= ~DeflatedFlag;
                }
                else
                {
                    content = raw;
                }

                output.Write(content, 0, content.Length);
                crcs[i] = Crc32(content);
                PadTo(output, 0x40);

                if ((s.Type & TypeCrcs) == TypeCrcs)
                {
                    crcs[i] = 0;
                    crcDataOffset = sections[i].Offset;
                }
            }

            WriteSections(output, shoff, sections);
            WriteCrcs(output, crcDataOffset, crcs);
            return output.ToArray();
        }

        public static byte[] Compress(byte[] rpx)
        {
            int pos = 0;
            ReadHeader(rpx, ref pos, out ushort shnum, out uint shoff, out ushort shentsize);
            Section[] sections = ReadSections(rpx, shoff, shentsize, shnum);

            int[] order = SortByOffset(sections);

            using var output = new MemoryStream(rpx.Length);
            output.Write(rpx, 0, 52);
            WriteBeU32(output, 0);
            WriteBeU32(output, 0);
            WriteBeU32(output, 0);
            uint shdrDataEnd = shoff + (uint)(shnum * shentsize);
            PadTo(output, shdrDataEnd);

            uint[] crcs = new uint[shnum];
            uint crcDataOffset = 0;

            foreach (int i in order)
            {
                Section s = sections[i];
                byte[] raw = ReadRange(rpx, (int)s.Offset, (int)s.Size);
                sections[i].Offset = (uint)output.Length;

                bool fileInfo = (s.Type & TypeFileInfo) == TypeFileInfo;
                bool crcsType = (s.Type & TypeCrcs) == TypeCrcs;
                bool alreadyDeflated = (s.Flags & DeflatedFlag) != 0;

                crcs[i] = Crc32(raw);

                if (fileInfo || crcsType || alreadyDeflated)
                {
                    output.Write(raw, 0, raw.Length);
                }
                else
                {
                    byte[] deflated = TryCompress(raw, out bool compressed);
                    if (compressed)
                    {
                        output.Write(deflated, 0, deflated.Length);
                        sections[i].Size = (uint)deflated.Length;
                        sections[i].Flags |= DeflatedFlag;
                    }
                    else
                    {
                        output.Write(raw, 0, raw.Length);
                    }
                }

                PadTo(output, 0x40);

                if (crcsType)
                {
                    crcs[i] = 0;
                    crcDataOffset = sections[i].Offset;
                }
            }

            WriteSections(output, shoff, sections);
            WriteCrcs(output, crcDataOffset, crcs);
            return output.ToArray();
        }

        // Compress a section for the compress() path: only deflate small sections when the
        // zlib result is strictly smaller than the raw bytes (wiiurpxtool's small-section rule).
        private static byte[] TryCompress(byte[] raw, out bool compressed)
        {
            if (raw.Length < Chunk)
            {
                byte[] deflated = DeflateRaw(raw);
                if (deflated.Length + 4 < raw.Length)
                {
                    var wrapped = new byte[4 + deflated.Length];
                    WriteBeU32(wrapped, 0, (uint)raw.Length);
                    Buffer.BlockCopy(deflated, 0, wrapped, 4, deflated.Length);
                    compressed = true;
                    return wrapped;
                }
                compressed = false;
                return raw;
            }

            var outBytes = new byte[4 + raw.Length];
            WriteBeU32(outBytes, 0, (uint)raw.Length);
            byte[] deflatedLarge = DeflateRaw(raw);
            Array.Resize(ref outBytes, 4 + deflatedLarge.Length);
            Buffer.BlockCopy(deflatedLarge, 0, outBytes, 4, deflatedLarge.Length);
            compressed = true;
            return outBytes;
        }

        private static void ReadHeader(byte[] rpx, ref int pos, out ushort shnum, out uint shoff, out ushort shentsize)
        {
            if (rpx.Length < 52)
                throw new InvalidDataException("Not an RPX: too small.");
            if (rpx[0] != 0x7F || rpx[1] != 0x45 || rpx[2] != 0x4C || rpx[3] != 0x46)
                throw new InvalidDataException("Not an ELF file.");

            pos = 16;
            ushort eType = ReadBeU16(rpx, pos); pos += 2;
            pos += 2; // e_machine
            if (eType != RpxEType)
                throw new InvalidDataException("Not an RPX (e_type != 0xFE01).");
            pos += 4; // e_version
            pos += 4; // e_entry
            pos += 4; // e_phoff
            shoff = ReadBeU32(rpx, pos); pos += 4;
            pos += 4; // e_flags
            pos += 2; // e_ehsize
            pos += 2; // e_phentsize
            pos += 2; // e_phnum
            shentsize = ReadBeU16(rpx, pos); pos += 2;
            shnum = ReadBeU16(rpx, pos); pos += 2;
            pos += 2; // e_shstrndx
        }

        private static Section[] ReadSections(byte[] rpx, uint shoff, ushort shentsize, ushort shnum)
        {
            var sections = new Section[shnum];
            for (int i = 0; i < shnum; i++)
            {
                int o = (int)shoff + i * shentsize;
                sections[i] = new Section
                {
                    Name = ReadBeU32(rpx, o),
                    Type = ReadBeU32(rpx, o + 4),
                    Flags = ReadBeU32(rpx, o + 8),
                    Addr = ReadBeU32(rpx, o + 12),
                    Offset = ReadBeU32(rpx, o + 16),
                    Size = ReadBeU32(rpx, o + 20),
                    Link = ReadBeU32(rpx, o + 24),
                    Info = ReadBeU32(rpx, o + 28),
                    Align = ReadBeU32(rpx, o + 32),
                    EntSize = ReadBeU32(rpx, o + 36),
                };
            }
            return sections;
        }

        private static int[] SortByOffset(Section[] sections)
        {
            int count = 0;
            foreach (Section s in sections)
                if (s.Offset != 0)
                    count++;

            var order = new int[count];
            int n = 0;
            for (int i = 0; i < sections.Length; i++)
                if (sections[i].Offset != 0)
                    order[n++] = i;

            Array.Sort(order, (a, b) => sections[a].Offset.CompareTo(sections[b].Offset));
            return order;
        }

        private static void WriteSections(Stream output, uint shoff, Section[] sections)
        {
            output.Position = shoff;
            foreach (Section s in sections)
            {
                WriteBeU32(output, s.Name);
                WriteBeU32(output, s.Type);
                WriteBeU32(output, s.Flags);
                WriteBeU32(output, s.Addr);
                WriteBeU32(output, s.Offset);
                WriteBeU32(output, s.Size);
                WriteBeU32(output, s.Link);
                WriteBeU32(output, s.Info);
                WriteBeU32(output, s.Align);
                WriteBeU32(output, s.EntSize);
            }
        }

        private static void WriteCrcs(Stream output, uint offset, uint[] crcs)
        {
            output.Position = offset;
            foreach (uint c in crcs)
                WriteBeU32(output, c);
        }

        private static byte[] ReadRange(byte[] data, int offset, int count)
        {
            var result = new byte[count];
            Buffer.BlockCopy(data, offset, result, 0, count);
            return result;
        }

        private static void PadTo(Stream output, uint alignment)
        {
            while (output.Position % alignment != 0)
                output.WriteByte(0);
        }

        private static byte[] InflateRaw(byte[] zlibData, int expectedSize)
        {
            using var input = new MemoryStream(zlibData);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            var output = new MemoryStream(expectedSize);
            zlib.CopyTo(output);
            if (output.Length != expectedSize)
                throw new InvalidDataException("Inflated size does not match header.");
            return output.ToArray();
        }

        private static byte[] DeflateRaw(byte[] data)
        {
            using var output = new MemoryStream();
            using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
                zlib.Write(data, 0, data.Length);
            return output.ToArray();
        }

        private static ushort ReadBeU16(byte[] b, int o) => (ushort)(b[o] << 8 | b[o + 1]);

        private static uint ReadBeU32(byte[] b, int o) =>
            (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);

        private static void WriteBeU32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static void WriteBeU32(Stream s, uint v)
        {
            s.WriteByte((byte)(v >> 24));
            s.WriteByte((byte)(v >> 16));
            s.WriteByte((byte)(v >> 8));
            s.WriteByte((byte)v);
        }

        private static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                    crc = (crc >> 1) ^ (0xEDB88320u & (uint)-(int)(crc & 1));
            }
            return ~crc;
        }
    }
}
