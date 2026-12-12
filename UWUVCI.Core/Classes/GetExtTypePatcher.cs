using System;
using System.IO;

namespace UWUVCI_AIO_WPF.Classes
{
    // Port of FIX94/GetExtTypePatcher (MIT): patches older Wii titles that don't
    // detect the emulated classic controller by rewriting the GetExtType function's
    // two "lbz r0, x(rX)" loads to "li r0, 1" in main.dol. Scans PPC code for a blr
    // (function boundary), then matches the following function against three known
    // instruction-signature variants (A/B/C) before patching.
    public static class GetExtTypePatcher
    {
        private sealed class Signature
        {
            public uint Length;
            public uint Loads;
            public uint Stores;
            public uint FCalls;
            public uint Branch;
            public uint Moves;

            public Signature(uint length, uint loads, uint stores, uint fCalls, uint branch, uint moves)
            {
                Length = length; Loads = loads; Stores = stores; FCalls = fCalls; Branch = branch; Moves = moves;
            }

            public bool Matches(Signature other) =>
                Length == other.Length && Loads == other.Loads && Stores == other.Stores &&
                FCalls == other.FCalls && Branch == other.Branch && Moves == other.Moves;
        }

        private static readonly Signature VariantA = new Signature(0xD4, 18, 4, 3, 7, 2);
        private static readonly Signature VariantB = new Signature(0xFC, 19, 4, 3, 9, 2);
        private static readonly Signature VariantC = new Signature(0x26C, 59, 2, 16, 12, 10);

        public static void Patch(byte[] dol)
        {
            if (dol.Length < 4 || dol[0] != 0x00 || dol[1] != 0x00 || dol[2] != 0x01 || dol[3] != 0x00)
                throw new InvalidDataException("Not a dol file.");

            for (int i = 0x100; i + 4 < dol.Length; i += 4)
            {
                if (ReadBe32(dol, i) != 0x4E800020)
                    continue;

                int func = i + 4;
                var sig = Measure(dol, func);

                if (sig.Matches(VariantA) || sig.Matches(VariantB))
                {
                    if (IsLbz(dol, func + 0x40) && IsLbz(dol, func + 0x48))
                    {
                        WriteBe32(dol, func + 0x40, 0x38000001);
                        WriteBe32(dol, func + 0x48, 0x38000001);
                        return;
                    }
                }
                else if (sig.Matches(VariantC))
                {
                    if (IsLbz(dol, func + 0x38) && IsLbz(dol, func + 0x44))
                    {
                        WriteBe32(dol, func + 0x38, 0x38000001);
                        WriteBe32(dol, func + 0x44, 0x38000001);
                        return;
                    }
                }
            }
        }

        private static bool IsLbz(byte[] dol, int offset) =>
            offset + 4 <= dol.Length && (ReadBe32(dol, offset) & 0xFFE00000) == 0x88000000;

        private static Signature Measure(byte[] dol, int start)
        {
            var sig = new Signature(0, 0, 0, 0, 0, 0);
            int i;
            for (i = 0; i < 0x2000 && start + i + 4 <= dol.Length; i += 4)
            {
                uint word = ReadBe32(dol, start + i);
                if ((word & 0xFC000003) == 0x48000001) sig.FCalls++;
                if ((word & 0xFC000003) == 0x48000000) sig.Branch++;
                if ((word & 0xFFFF0000) == 0x40800000) sig.Branch++;
                if ((word & 0xFFFF0000) == 0x41800000) sig.Branch++;
                if ((word & 0xFFFF0000) == 0x40810000) sig.Branch++;
                if ((word & 0xFFFF0000) == 0x41820000) sig.Branch++;
                if ((word & 0xFC000000) == 0x80000000) sig.Loads++;
                if ((word & 0xFF000000) == 0x38000000) sig.Loads++;
                if ((word & 0xFF000000) == 0x3C000000) sig.Loads++;
                if ((word & 0xFC000000) == 0x90000000) sig.Stores++;
                if ((word & 0xFC000000) == 0x94000000) sig.Stores++;
                if ((word & 0xFF000000) == 0x7C000000) sig.Moves++;
                if (word == 0x4E800020) break;
            }
            sig.Length = (uint)i;
            return sig;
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
    }
}
