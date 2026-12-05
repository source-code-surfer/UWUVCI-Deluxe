using System;
using System.IO;

namespace UWUVCI_AIO_WPF.Classes
{
    public static class RetroInject
    {
        private const int WupMagic = 0x2D505557;

        public static byte[] Inject(byte[] elf, byte[] rom)
        {
            int wupIndex = FindWupMagic(elf);
            if (wupIndex < 0)
                throw new InvalidDataException("WUP magic not found.");

            bool romIsNes = IsNesMagic(rom, 0);
            byte[] vcMagic = new byte[4];
            Buffer.BlockCopy(elf, wupIndex + 16, vcMagic, 0, 4);
            bool vcIsNes = IsNesMagic(elf, wupIndex + 16);

            byte vcSizeKey;
            int vcInject;
            if (vcIsNes)
            {
                vcSizeKey = elf[wupIndex - 14];
                vcInject = wupIndex + 16;
            }
            else
            {
                vcSizeKey = elf[wupIndex - 22];
                vcInject = wupIndex + 12;
            }

            int vcSize = LookupVcSize(vcSizeKey);
            if (vcIsNes)
                vcSize += 16;

            if (rom.Length > vcSize)
                throw new InvalidDataException("Rom is too large to be injected.");
            if (romIsNes != vcIsNes)
                throw new InvalidDataException("Elf and rom need to be of the same type ((S)NES).");

            byte[] output = new byte[elf.Length];
            Buffer.BlockCopy(elf, 0, output, 0, vcInject);
            Buffer.BlockCopy(rom, 0, output, vcInject, rom.Length);
            Buffer.BlockCopy(elf, vcInject + rom.Length, output, vcInject + rom.Length, elf.Length - vcInject - rom.Length);
            return output;
        }

        private static int FindWupMagic(byte[] elf)
        {
            for (int i = 0; i + 4 <= elf.Length; i += 4)
            {
                if (elf[i] == 0x57 && elf[i + 1] == 0x55 && elf[i + 2] == 0x50 && elf[i + 3] == 0x2D)
                    return i;
            }
            return -1;
        }

        private static bool IsNesMagic(byte[] buffer, int offset)
        {
            if (offset + 4 > buffer.Length)
                return false;
            return (buffer[offset] == 0x4E && buffer[offset + 1] == 0x45 && buffer[offset + 2] == 0x53 && buffer[offset + 3] == 0x1A)
                || (buffer[offset] == 0x4E && buffer[offset + 1] == 0x45 && buffer[offset + 2] == 0x53 && buffer[offset + 3] == 0x00);
        }

        private static int LookupVcSize(byte key)
        {
            switch (key)
            {
                case 0x00: return 0x8000;
                case 0x01: return 0x10000;
                case 0x02: return 0x20000;
                case 0x0C: return 0x20000;
                case 0x04: return 0x40000;
                case 0x06: return 0x60000;
                case 0x08: return 0x80000;
                case 0x10: return 0x100000;
                case 0x20: return 0x200000;
                case 0x30: return 0x300000;
                case 0x40: return 0x400000;
                default: throw new InvalidDataException("Unexpected VC size key.");
            }
        }
    }
}
