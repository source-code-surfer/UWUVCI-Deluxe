using System;
using System.IO;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Clean-room pce.pkg builder: LE u32 total size, pceconfig.bin, then two identical ROM sections.
    public static class BuildPcePkg
    {
        public static byte[] Build(byte[] romData, string romName)
        {
            if (romName.Length > 64)
                throw new InvalidDataException("Shorten full ROM name to 64 characters.");

            byte[] name = Encoding.ASCII.GetBytes(romName);
            var rest = new byte[4 + 4 + 14 + 32 + 64 + 64 + (4 + 1 + name.Length + romData.Length) * 2];
            int o = 0;

            WriteLeU32(rest, 0, (uint)(rest.Length - 4));
            o = 4;

            // pceconfig section size marker (constant 0xA0 in the reference encoder).
            WriteLeU32(rest, o, 160);
            o += 4;

            byte[] pceconfig = Encoding.ASCII.GetBytes("pceconfig.bin");
            Buffer.BlockCopy(pceconfig, 0, rest, o, pceconfig.Length);
            o += pceconfig.Length;
            rest[o++] = 0;
            o += 32;
            o += WritePaddedName(rest, o, name);
            o += WritePaddedName(rest, o, name);

            o = WriteRomSection(rest, o, name, romData);
            o = WriteRomSection(rest, o, name, romData);

            return rest;
        }

        private static int WritePaddedName(byte[] buf, int offset, byte[] name)
        {
            Buffer.BlockCopy(name, 0, buf, offset, name.Length);
            int padded = 64;
            for (int i = name.Length; i < padded; i++)
                buf[offset + i] = 0;
            return padded;
        }

        private static int WriteRomSection(byte[] buf, int offset, byte[] name, byte[] romData)
        {
            WriteLeU32(buf, offset, (uint)romData.Length);
            offset += 4;
            Buffer.BlockCopy(name, 0, buf, offset, name.Length);
            offset += name.Length;
            buf[offset++] = 0;
            Buffer.BlockCopy(romData, 0, buf, offset, romData.Length);
            offset += romData.Length;
            return offset;
        }

        private static void WriteLeU32(byte[] b, int o, uint v)
        {
            b[o] = (byte)v;
            b[o + 1] = (byte)(v >> 8);
            b[o + 2] = (byte)(v >> 16);
            b[o + 3] = (byte)(v >> 24);
        }
    }
}
