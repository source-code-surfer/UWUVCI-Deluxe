using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Port of ajd4096/inject_gba psb.py (BSD-2-Clause, copyright 2015 Andrew
    // Dalgleish), the same scheme as Morilli's inject_gba_C (psb.exe): replace the
    // "system/roms/*" subfile in alldata.bin and rewrite the file_info offset/length
    // table in alldata.psb, then re-compress with the MArchive (mdf/zlib +
    // MD5("MX8wgGEJ2+M47"+basename) keystream) handled by MdfCodec.
    public static class GbaPsbInjector
    {
        public static (byte[] PsbM, byte[] Bin) Inject(byte[] psbM, string psbMName, byte[] bin, byte[] rom)
        {
            byte[] psb = MdfCodec.Decode(psbM, psbMName);
            var doc = PsbDocument.Parse(psb);
            doc.LoadBin(bin);
            doc.ReplaceRom(rom);
            byte[] newBin = doc.JoinBin();
            return (MdfCodec.Encode(doc.Pack(), psbMName), newBin);
        }

        public static byte[] ExtractRom(byte[] psbM, string psbMName, byte[] bin)
        {
            byte[] psb = MdfCodec.Decode(psbM, psbMName);
            var doc = PsbDocument.Parse(psb);
            doc.LoadBin(bin);
            return doc.ExtractRom();
        }

        public static string[] ListSubfiles(byte[] psbM, string psbMName, byte[] bin)
        {
            byte[] psb = MdfCodec.Decode(psbM, psbMName);
            var doc = PsbDocument.Parse(psb);
            doc.LoadBin(bin);
            var names = new string[doc.FileInfoCount];
            for (int i = 0; i < names.Length; i++)
                names[i] = doc.FileInfoName(i) + " [" + doc.FileInfoLength(i) + "]";
            return names;
        }
    }

    internal sealed class PsbDocument
    {
        private const int Alignment = 0x800;

        private byte[] _raw;
        private uint _offsetNames;
        private uint _offsetStrings;
        private uint _offsetStringsData;
        private uint _offsetChunkOffsets;
        private uint _offsetChunkLengths;
        private uint _offsetChunkData;
        private uint _offsetEntries;

        private byte[] _rawNames;
        private byte[] _rawStringsOffsets;
        private byte[] _rawStringsData;
        private byte[] _rawChunkOffsets;
        private byte[] _rawChunkLengths;
        private byte[] _rawChunkData;

        private readonly List<string> _names = new List<string>();
        private readonly List<FileInfoEntry> _fileInfo = new List<FileInfoEntry>();
        private readonly List<byte[]> _subfiles = new List<byte[]>();
        private PsbValue _entries;

        internal sealed class FileInfoEntry
        {
            public int NameIndex;
            public long Offset;
            public long Length;
        }

        internal sealed class PsbValue
        {
            public int Type;
            public long Int;
            public int[] IntArray = Array.Empty<int>();
            public float Float;
            public double Double;
            public List<PsbValue> Values = new List<PsbValue>();
            public List<PsbNameValue> NameValues = new List<PsbNameValue>();
        }

        internal sealed class PsbNameValue
        {
            public int NameIndex;
            public PsbValue Value;
        }

        public static PsbDocument Parse(byte[] data)
        {
            var doc = new PsbDocument { _raw = data };
            var r = new PsbReader(data);

            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "PSB\0")
                throw new InvalidDataException("Not a PSB file.");
            r.ReadUInt32();
            r.ReadUInt32();
            doc._offsetNames = r.ReadUInt32();
            doc._offsetStrings = r.ReadUInt32();
            doc._offsetStringsData = r.ReadUInt32();
            doc._offsetChunkOffsets = r.ReadUInt32();
            doc._offsetChunkLengths = r.ReadUInt32();
            doc._offsetChunkData = r.ReadUInt32();
            doc._offsetEntries = r.ReadUInt32();

            doc.UnpackNames(r);
            doc.UnpackStrings(r);
            doc.UnpackChunks(r);
            doc.UnpackEntries(r);
            return doc;
        }

        public void LoadBin(byte[] bin)
        {
            _subfiles.Clear();
            foreach (var fi in _fileInfo)
                _subfiles.Add(bin.Slice((int)fi.Offset, (int)fi.Length));
        }

        public byte[] JoinBin()
        {
            long offset = 0;
            for (int i = 0; i < _subfiles.Count; i++)
            {
                _fileInfo[i].Offset = offset;
                _fileInfo[i].Length = _subfiles[i].Length;
                offset += AlignUp(_subfiles[i].Length);
            }

            using var ms = new MemoryStream();
            foreach (var sub in _subfiles)
            {
                ms.Write(sub, 0, sub.Length);
                int pad = AlignUp(sub.Length) - sub.Length;
                ms.Write(new byte[pad], 0, pad);
            }
            return ms.ToArray();
        }

        public void ReplaceRom(byte[] rom)
        {
            for (int i = 0; i < _fileInfo.Count; i++)
            {
                if (_names[_fileInfo[i].NameIndex].Contains("system/roms"))
                {
                    _subfiles[i] = MdfCodec.Encode(rom, _names[_fileInfo[i].NameIndex]);
                    return;
                }
            }
            throw new InvalidDataException("No system/roms entry in alldata PSB.");
        }

        public byte[] ExtractRom()
        {
            for (int i = 0; i < _fileInfo.Count; i++)
            {
                if (_names[_fileInfo[i].NameIndex].Contains("system/roms"))
                    return MdfCodec.Decode(_subfiles[i], _names[_fileInfo[i].NameIndex]);
            }
            throw new InvalidDataException("No system/roms entry in alldata PSB.");
        }

        public int FileInfoCount => _fileInfo.Count;

        public string FileInfoName(int i) => _names[_fileInfo[i].NameIndex];

        public long FileInfoLength(int i) => _fileInfo[i].Length;

        public byte[] Pack()
        {
            RebuildFileInfoBranch(_entries);
            byte[] entries = PackValueToBytes(_entries, string.Empty);

            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write(new byte[40]);

            uint offsetNames = (uint)ms.Position;
            w.Write(_rawNames);

            uint offsetEntries = (uint)ms.Position;
            w.Write(entries);

            uint offsetStrings = (uint)ms.Position;
            w.Write(_rawStringsOffsets);

            uint offsetStringsData = (uint)ms.Position;
            w.Write(_rawStringsData);

            uint offsetChunkOffsets = (uint)ms.Position;
            w.Write(_rawChunkOffsets);

            uint offsetChunkLengths = (uint)ms.Position;
            w.Write(_rawChunkLengths);

            uint offsetChunkData = (uint)ms.Position;
            w.Write(_rawChunkData);

            w.Flush();
            var buf = ms.ToArray();
            WriteHeader(buf, offsetNames, offsetStrings, offsetStringsData,
                offsetChunkOffsets, offsetChunkLengths, offsetChunkData, offsetEntries);
            return buf;
        }

        private void RebuildFileInfoBranch(PsbValue node)
        {
            foreach (var nv in node.NameValues)
            {
                if (_names[nv.NameIndex] == "file_info")
                {
                    var list = new List<PsbNameValue>();
                    foreach (var fi in _fileInfo)
                    {
                        var pair = new PsbValue { Type = 32 };
                        pair.Values.Add(new PsbValue { Type = 100, Int = fi.Offset });
                        pair.Values.Add(new PsbValue { Type = 100, Int = fi.Length });
                        list.Add(new PsbNameValue { NameIndex = fi.NameIndex, Value = pair });
                    }
                    nv.Value = new PsbValue { Type = 33, NameValues = list };
                    return;
                }
                RebuildFileInfoBranch(nv.Value);
            }
        }

        private static void WriteHeader(byte[] buf, uint names, uint strings, uint stringsData,
            uint chunkOffsets, uint chunkLengths, uint chunkData, uint entries)
        {
            buf[0] = (byte)'P'; buf[1] = (byte)'S'; buf[2] = (byte)'B'; buf[3] = 0;
            WriteU32(buf, 4, 2);
            WriteU32(buf, 8, 0);
            WriteU32(buf, 12, names);
            WriteU32(buf, 16, strings);
            WriteU32(buf, 20, stringsData);
            WriteU32(buf, 24, chunkOffsets);
            WriteU32(buf, 28, chunkLengths);
            WriteU32(buf, 32, chunkData);
            WriteU32(buf, 36, entries);
        }

        private static void WriteU32(byte[] buf, int off, uint v)
        {
            buf[off] = (byte)(v & 0xFF);
            buf[off + 1] = (byte)((v >> 8) & 0xFF);
            buf[off + 2] = (byte)((v >> 16) & 0xFF);
            buf[off + 3] = (byte)((v >> 24) & 0xFF);
        }

        private static int AlignUp(int len) => (len + Alignment - 1) / Alignment * Alignment;

        private void UnpackNames(PsbReader r)
        {
            r.Seek((int)_offsetNames);
            int[] offsets = ReadIntArray(r);
            int[] jumps = ReadIntArray(r);
            int[] starts = ReadIntArray(r);
            _rawNames = _raw.Slice((int)_offsetNames, r.Position - (int)_offsetNames);

            _names.Clear();
            foreach (int start in starts)
            {
                var chars = new List<byte>();
                int b = jumps[start];
                while (b != 0)
                {
                    int c = jumps[b];
                    int d = offsets[c];
                    chars.Add((byte)(b - d));
                    b = c;
                }
                chars.Reverse();
                _names.Add(Encoding.UTF8.GetString(chars.ToArray()));
            }
        }

        private void UnpackStrings(PsbReader r)
        {
            r.Seek((int)_offsetStrings);
            int[] stringOffsets = ReadIntArray(r);
            _rawStringsOffsets = _raw.Slice((int)_offsetStrings, r.Position - (int)_offsetStrings);

            int dataEnd = (int)_offsetStringsData;
            foreach (int o in stringOffsets)
            {
                int pos = (int)_offsetStringsData + o;
                while (pos < _raw.Length && _raw[pos] != 0) pos++;
                dataEnd = Math.Max(dataEnd, pos + 1);
            }
            _rawStringsData = _raw.Slice((int)_offsetStringsData, dataEnd - (int)_offsetStringsData);
        }

        private void UnpackChunks(PsbReader r)
        {
            r.Seek((int)_offsetChunkOffsets);
            int[] chunkOffsets = ReadIntArray(r);
            _rawChunkOffsets = _raw.Slice((int)_offsetChunkOffsets, r.Position - (int)_offsetChunkOffsets);

            r.Seek((int)_offsetChunkLengths);
            int[] chunkLengths = ReadIntArray(r);
            _rawChunkLengths = _raw.Slice((int)_offsetChunkLengths, r.Position - (int)_offsetChunkLengths);

            int dataEnd = (int)_offsetChunkData;
            for (int i = 0; i < chunkOffsets.Length; i++)
                dataEnd = Math.Max(dataEnd, (int)_offsetChunkData + chunkOffsets[i] + chunkLengths[i]);
            _rawChunkData = _raw.Slice((int)_offsetChunkData, dataEnd - (int)_offsetChunkData);
        }

        private void UnpackEntries(PsbReader r)
        {
            r.Seek((int)_offsetEntries);
            _entries = ReadValue(r);
            ExtractFileInfo(_entries);
        }

        private void ExtractFileInfo(PsbValue node)
        {
            foreach (var nv in node.NameValues)
            {
                if (_names[nv.NameIndex] == "file_info" && nv.Value.Type == 33)
                {
                    foreach (var fe in nv.Value.NameValues)
                    {
                        var pair = fe.Value;
                        _fileInfo.Add(new FileInfoEntry
                        {
                            NameIndex = fe.NameIndex,
                            Offset = pair.Values[0].Int,
                            Length = pair.Values[1].Int,
                        });
                    }
                    return;
                }
                ExtractFileInfo(nv.Value);
            }
        }

        private PsbValue ReadValue(PsbReader r)
        {
            int t = r.PeekByte();
            var v = new PsbValue { Type = t };

            if (t <= 4)
            {
                r.ReadByte();
                v.Int = 0;
            }
            else if (t <= 12)
            {
                r.ReadByte();
                v.Int = r.ReadLittleEndian(t - 4);
            }
            else if (t <= 20)
            {
                r.ReadByte();
                int count = (int)r.ReadLittleEndian(t - 12);
                int sizeEntries = r.ReadByte() - 12;
                var arr = new int[count];
                for (int i = 0; i < count; i++)
                    arr[i] = (int)r.ReadLittleEndian(sizeEntries);
                v.IntArray = arr;
            }
            else if (t <= 24)
            {
                r.ReadByte();
                v.Int = r.ReadLittleEndian(t - 20);
            }
            else if (t <= 28)
            {
                r.ReadByte();
                v.Int = r.ReadLittleEndian(t - 24);
            }
            else if (t == 29)
            {
                r.ReadByte();
                v.Float = 0;
            }
            else if (t == 30)
            {
                r.ReadByte();
                v.Float = r.ReadSingle();
            }
            else if (t == 31)
            {
                r.ReadByte();
                v.Double = r.ReadDouble();
            }
            else if (t == 32)
            {
                r.ReadByte();
                int[] offsets = ReadIntArray(r);
                int basePos = r.Position;
                foreach (int o in offsets)
                {
                    r.Seek(basePos + o);
                    v.Values.Add(ReadValue(r));
                }
            }
            else if (t == 33)
            {
                r.ReadByte();
                int[] names = ReadIntArray(r);
                int[] offsets = ReadIntArray(r);
                int basePos = r.Position;
                for (int i = 0; i < names.Length; i++)
                {
                    r.Seek(basePos + offsets[i]);
                    v.NameValues.Add(new PsbNameValue { NameIndex = names[i], Value = ReadValue(r) });
                }
            }
            else
            {
                throw new InvalidDataException("Unknown PSB type " + t);
            }
            return v;
        }

        private int[] ReadIntArray(PsbReader r)
        {
            int t = r.PeekByte();
            r.ReadByte();
            int count = (int)r.ReadLittleEndian(t - 12);
            int sizeEntries = r.ReadByte() - 12;
            var arr = new int[count];
            for (int i = 0; i < count; i++)
                arr[i] = (int)r.ReadLittleEndian(sizeEntries);
            return arr;
        }

        private byte[] PackValueToBytes(PsbValue v, string name)
        {
            using var ms = new MemoryStream();
            PackValue(ms, v, name);
            return ms.ToArray();
        }

        private void PackValue(Stream s, PsbValue v, string name)
        {
            int t = v.Type;
            if (t <= 4)
            {
                s.WriteByte((byte)t);
            }
            else if (t <= 12)
            {
                if (v.Int == 0)
                {
                    s.WriteByte(4);
                }
                else
                {
                    int size = GetIntSize(v.Int);
                    s.WriteByte((byte)(4 + size));
                    WriteLittleEndian(s, v.Int, size);
                }
            }
            else if (t == 100)
            {
                if (v.Int == 0)
                {
                    s.WriteByte(4);
                }
                else
                {
                    int size = GetUnsignedIntSize(v.Int);
                    s.WriteByte((byte)(4 + size));
                    WriteLittleEndian(s, v.Int, size);
                }
            }
            else if (t <= 20)
            {
                int[] arr = v.IntArray;
                int sizeCount = GetIntSize(arr.Length);
                s.WriteByte((byte)(12 + sizeCount));
                WriteLittleEndian(s, arr.Length, sizeCount);
                int max = arr.Length == 0 ? 0 : arr.Max();
                int sizeEntries = GetIntSize(max);
                s.WriteByte((byte)(12 + sizeEntries));
                foreach (int x in arr) WriteLittleEndian(s, x, sizeEntries);
            }
            else if (t <= 24)
            {
                int size = GetIntSize(v.Int);
                s.WriteByte((byte)(20 + size));
                WriteLittleEndian(s, v.Int, size);
            }
            else if (t <= 28)
            {
                int size = GetIntSize(v.Int);
                s.WriteByte((byte)(24 + size));
                WriteLittleEndian(s, v.Int, size);
            }
            else if (t == 29)
            {
                s.WriteByte(29);
            }
            else if (t == 30)
            {
                s.WriteByte(30);
                var fb = BitConverter.GetBytes(v.Float);
                s.Write(fb, 0, 4);
            }
            else if (t == 31)
            {
                s.WriteByte(31);
                var db = BitConverter.GetBytes(v.Double);
                s.Write(db, 0, 8);
            }
            else if (t == 32)
            {
                s.WriteByte(32);
                var parts = new List<byte[]>();
                var offs = new List<int>();
                int offset = 0;
                foreach (var child in v.Values)
                {
                    parts.Add(PackValueToBytes(child, name + "|" + offs.Count));
                    offs.Add(offset);
                    offset += parts[parts.Count - 1].Length;
                }
                PackValue(s, new PsbValue { Type = 13, IntArray = offs.ToArray() }, string.Empty);
                foreach (var p in parts) s.Write(p, 0, p.Length);
            }
            else if (t == 33)
            {
                s.WriteByte(33);
                var parts = new List<byte[]>();
                var names = new List<int>();
                var offs = new List<int>();
                int offset = 0;
                foreach (var nv in v.NameValues)
                {
                    parts.Add(PackValueToBytes(nv.Value, name + "|" + _names[nv.NameIndex]));
                    names.Add(nv.NameIndex);
                    offs.Add(offset);
                    offset += parts[parts.Count - 1].Length;
                }
                PackValue(s, new PsbValue { Type = 13, IntArray = names.ToArray() }, string.Empty);
                PackValue(s, new PsbValue { Type = 13, IntArray = offs.ToArray() }, string.Empty);
                foreach (var p in parts) s.Write(p, 0, p.Length);
            }
            else
            {
                throw new InvalidDataException("Unknown PSB type " + t);
            }
        }

        private static int GetIntSize(long value)
        {
            for (int s = 1; s < 8; s++)
                if (value < (1L << (8 * s))) return s;
            return 8;
        }

        private static int GetUnsignedIntSize(long value)
        {
            for (int s = 1; s < 8; s++)
                if (value < (1L << (8 * s - 1))) return s;
            return 8;
        }

        private static void WriteLittleEndian(Stream s, long value, int size)
        {
            for (int i = 0; i < size; i++)
                s.WriteByte((byte)((value >> (8 * i)) & 0xFF));
        }
    }

    internal sealed class PsbReader
    {
        private readonly byte[] _data;
        private int _pos;

        public PsbReader(byte[] data) { _data = data; _pos = 0; }

        public int Position => _pos;

        public void Seek(int offset) => _pos = offset;

        public byte[] ReadBytes(int count)
        {
            var b = new byte[count];
            Buffer.BlockCopy(_data, _pos, b, 0, count);
            _pos += count;
            return b;
        }

        public byte ReadByte() => _data[_pos++];

        public int PeekByte() => _data[_pos];

        public uint ReadUInt32()
        {
            uint v = BitConverter.ToUInt32(_data, _pos);
            _pos += 4;
            return v;
        }

        public long ReadLittleEndian(int size)
        {
            long v = 0;
            for (int i = 0; i < size; i++)
                v |= (long)_data[_pos + i] << (8 * i);
            _pos += size;
            return v;
        }

        public float ReadSingle()
        {
            float v = BitConverter.ToSingle(_data, _pos);
            _pos += 4;
            return v;
        }

        public double ReadDouble()
        {
            double v = BitConverter.ToDouble(_data, _pos);
            _pos += 8;
            return v;
        }
    }

    internal static class ByteArrayExtensions
    {
        public static byte[] Slice(this byte[] data, int offset, int length)
        {
            var b = new byte[length];
            Buffer.BlockCopy(data, offset, b, 0, length);
            return b;
        }
    }
}
