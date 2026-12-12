using System;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    public static class WiiVideoModePatcherTests
    {
        public static void Run()
        {
            TestNtscToPal();
            TestPalToNtsc();
            TestUnrelatedBytesUntouched();
        }

        private static byte[] MakeDol(byte mode)
        {
            byte[] dol = new byte[0x100];
            dol[0x40] = 0xCC;
            dol[0x41] = mode;
            byte[] pattern = { 0x02, 0x80, 0x01, 0xE0, 0x01, 0xE0, 0x00, 0x28, 0x00, 0x00, 0x02, 0x80 };
            Array.Copy(pattern, 0, dol, 0x42, pattern.Length);
            return dol;
        }

        private static void TestNtscToPal()
        {
            byte[] dol = MakeDol(0x02);
            WiiVideoModePatcher.PatchNtscToPal(dol);

            Check(dol[0x41] == 0x16, "NTSC 480i should become PAL 480i (0x16)");
            Check(dol[0x42] == 0x02 && dol[0x43] == 0x80, "fbWidth should stay 640");
            Check(dol[0x44] == 0x01 && dol[0x45] == 0xE0, "efbHeight should stay 480");
        }

        private static void TestPalToNtsc()
        {
            byte[] dol = MakeDol(0x04);
            WiiVideoModePatcher.PatchPalToNtsc(dol);

            Check(dol[0x41] == 0x08, "PAL 576i should become 0x08");
            Check(dol[0x42] == 0x02 && dol[0x43] == 0x80, "fbWidth should become 640");
            Check(dol[0x44] == 0x01 && dol[0x45] == 0xE0, "efbHeight should become 480");
        }

        private static void TestUnrelatedBytesUntouched()
        {
            byte[] dol = MakeDol(0xFF);
            byte[] before = (byte[])dol.Clone();
            WiiVideoModePatcher.PatchNtscToPal(dol);

            Check(System.Linq.Enumerable.SequenceEqual(dol, before), "an unknown mode must not change the DOL");
        }

        private static void Check(bool condition, string name)
        {
            if (!condition)
                throw new Exception("WiiVideoModePatcher test failed: " + name);
        }
    }
}
