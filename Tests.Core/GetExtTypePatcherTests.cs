using System;
using System.IO;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    internal static class GetExtTypePatcherTests
    {
        public static void Run()
        {
            byte[] dol = BuildGetExtTypeADol();
            GetExtTypePatcher.Patch(dol);
            Check(ReadBe32(dol, 0x104 + 0x40) == 0x38000001, "first lbz patched to li r0,1");
            Check(ReadBe32(dol, 0x104 + 0x48) == 0x38000001, "second lbz patched to li r0,1");

            byte[] noMatch = BuildGetExtTypeADol();
            Array.Fill(noMatch, (byte)0x60);
            noMatch[0] = 0; noMatch[1] = 0; noMatch[2] = 1; noMatch[3] = 0;
            GetExtTypePatcher.Patch(noMatch);

            byte[] notDol = new byte[16];
            try
            {
                GetExtTypePatcher.Patch(notDol);
                Check(false, "non-dol input should throw");
            }
            catch (InvalidDataException)
            {
            }
        }

        private static byte[] BuildGetExtTypeADol()
        {
            const int func = 0x104;
            var dol = new byte[func + 0xD4 + 4 + 64];
            dol[0] = 0; dol[1] = 0; dol[2] = 1; dol[3] = 0;
            WriteBe32(dol, 0x100, 0x4E800020);

            for (int i = 0; i < 16; i++) WriteBe32(dol, func + i * 4, 0x60000000);
            WriteBe32(dol, func + 0x40, 0x88010000);
            WriteBe32(dol, func + 0x44, 0x60000000);
            WriteBe32(dol, func + 0x48, 0x88010000);

            int o = func + 0x4C;
            for (int i = 0; i < 18; i++) { WriteBe32(dol, o, 0x38000000); o += 4; }
            for (int i = 0; i < 4; i++) { WriteBe32(dol, o, 0x90010000); o += 4; }
            for (int i = 0; i < 3; i++) { WriteBe32(dol, o, 0x48000001); o += 4; }
            for (int i = 0; i < 7; i++) { WriteBe32(dol, o, 0x48000000); o += 4; }
            for (int i = 0; i < 2; i++) { WriteBe32(dol, o, 0x7C000378); o += 4; }

            WriteBe32(dol, func + 0xD4, 0x4E800020);
            return dol;
        }

        private static uint ReadBe32(byte[] b, int o) =>
            (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);

        private static void WriteBe32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception("GetExtTypePatcher test failed: " + name);
        }
    }
}
