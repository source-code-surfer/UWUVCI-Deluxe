using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UWUVCI.Application.Ports;

namespace UWUVCI.Application.Managed
{
    public sealed class WiiUDecryptor : IDecryptRunner
    {
        private const int EncryptedTitleKeyOffset = 0x1BF;
        private const int HashDataSize = 0xFC00;
        private const int HashTableSize = 0x0400;
        private const int TotalBlockSize = 0x10000;
        private const uint FstMagic = 0x46535400;

        public void Decrypt(string cKey, string inputPath, string outputPath)
        {
            if (string.IsNullOrWhiteSpace(cKey))
                throw new ArgumentException("Common key is required.", nameof(cKey));
            if (string.IsNullOrWhiteSpace(inputPath))
                throw new ArgumentException("Input path is required.", nameof(inputPath));
            if (string.IsNullOrWhiteSpace(outputPath))
                throw new ArgumentException("Output path is required.", nameof(outputPath));

            byte[] commonKey = HexToBytes(cKey);

            string tmdPath = Path.Combine(inputPath, "title.tmd");
            string tikPath = Path.Combine(inputPath, "title.tik");
            if (!File.Exists(tmdPath)) throw new FileNotFoundException("title.tmd not found.", tmdPath);
            if (!File.Exists(tikPath)) throw new FileNotFoundException("title.tik not found.", tikPath);

            var tmd = WiiUTmd.Parse(File.ReadAllBytes(tmdPath));
            byte[] titleId = HexToBytes(tmd.TitleId);
            byte[] ticket = File.ReadAllBytes(tikPath);

            byte[] encryptedTitleKey = new byte[16];
            Buffer.BlockCopy(ticket, EncryptedTitleKeyOffset, encryptedTitleKey, 0, 16);

            byte[] titleKeyIv = new byte[16];
            Buffer.BlockCopy(titleId, 0, titleKeyIv, 0, 8);
            byte[] titleKey = AesCbcDecrypt(commonKey, titleKeyIv, encryptedTitleKey);

            Directory.CreateDirectory(outputPath);

            var c0 = tmd.GetContent(0);
            string c0Path = FindContentFile(inputPath, c0.Id);
            byte[] fstBytes = DecryptWholeContent(titleKey, c0Path);

            if (ReadBeU32(fstBytes, 0) != FstMagic)
                throw new InvalidDataException("Content 0 is not a valid FST (wrong key or title).");

            uint fstInfoCount = ReadBeU32(fstBytes, 8);
            int feOffset = (int)(32 + fstInfoCount * 32);
            uint fileEntryCount = ReadBeU32(fstBytes, feOffset + 8);
            int nameOffset = feOffset + (int)fileEntryCount * 16;

            var outputs = new List<FstFileOut>();
            var dirStack = new List<int>();
            var dirStackEnd = new List<uint>();

            for (uint i = 1; i < fileEntryCount; i++)
            {
                while (dirStack.Count > 0 && dirStackEnd[dirStack.Count - 1] == i)
                {
                    dirStack.RemoveAt(dirStack.Count - 1);
                    dirStackEnd.RemoveAt(dirStackEnd.Count - 1);
                }

                int eo = feOffset + (int)i * 16;
                uint typeName = ReadBeU32(fstBytes, eo);
                int type = (int)((typeName >> 24) & 0xFF);

                if ((type & 1) != 0)
                {
                    dirStack.Add((int)i);
                    dirStackEnd.Add(ReadBeU32(fstBytes, eo + 8));
                    continue;
                }

                int nameOffsetInEntry = (int)(typeName & 0xFFFFFF);
                var parts = new List<string>();
                foreach (int di in dirStack)
                {
                    uint dtn = ReadBeU32(fstBytes, feOffset + di * 16);
                    parts.Add(ReadName(fstBytes, nameOffset + (int)(dtn & 0xFFFFFF)));
                }
                parts.Add(ReadName(fstBytes, nameOffset + nameOffsetInEntry));

                uint fileOffset = ReadBeU32(fstBytes, eo + 4);
                uint fileLength = ReadBeU32(fstBytes, eo + 8);
                ushort flags = ReadBeU16(fstBytes, eo + 12);
                ushort contentId = ReadBeU16(fstBytes, eo + 14);

                if ((type & 0x80) != 0)
                    continue;

                outputs.Add(new FstFileOut(string.Join("/", parts), contentId, fileOffset, fileLength, flags));
            }

            foreach (var f in outputs)
            {
                var content = tmd.GetContent(f.ContentId);
                string dest = Path.Combine(outputPath, f.Path.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                string src = FindContentFile(inputPath, content.Id);

                ulong cntOffset = f.FileOffset;
                if ((f.Flags & 4) == 0)
                    cntOffset <<= 5;

                if ((content.Type & 0x2003) == 0x2003)
                    ExtractHashed(src, cntOffset, f.FileLength, dest, titleKey, f.ContentId);
                else
                    ExtractPlain(src, cntOffset, f.FileLength, dest, titleKey, f.ContentId);
            }
        }

        private static byte[] DecryptWholeContent(byte[] titleKey, string appPath)
        {
            byte[] encrypted = File.ReadAllBytes(appPath);
            return AesCbcDecrypt(titleKey, new byte[16], encrypted);
        }

        private static void ExtractPlain(string src, ulong offset, uint length, string dest, byte[] titleKey, ushort contentId)
        {
            var iv = new byte[16];
            iv[0] = (byte)((contentId >> 8) & 0xFF);
            iv[1] = (byte)(contentId & 0xFF);

            using var input = File.OpenRead(src);
            using var output = File.Create(dest);
            input.Seek((long)offset, SeekOrigin.Begin);

            using var aes = Aes.Create();
            aes.Key = titleKey;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;
            using var crypto = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read);
            CopyPartial(crypto, output, (int)length);
        }

        private static void ExtractHashed(string src, ulong fileOffset, uint size, string dest, byte[] titleKey, ushort contentId)
        {
            ulong dataSize = HashDataSize;
            ulong realOffset = fileOffset / dataSize * TotalBlockSize;
            ulong soffset = fileOffset - (fileOffset / dataSize * dataSize);
            ulong writeSize = dataSize;
            if (soffset + size > dataSize)
                writeSize = dataSize - soffset;

            using var input = File.OpenRead(src);
            using var output = File.Create(dest);
            input.Seek((long)realOffset, SeekOrigin.Begin);

            ulong blockNumber = (fileOffset / dataSize) & 0xF;

            while (size > 0)
            {
                if (writeSize > size)
                    writeSize = size;

                byte[] fullBlock = new byte[TotalBlockSize];
                int read = input.Read(fullBlock, 0, TotalBlockSize);
                if (read < TotalBlockSize) break;

                byte[] hashTable = new byte[HashTableSize];
                Buffer.BlockCopy(fullBlock, 0, hashTable, 0, HashTableSize);

                // Hash-tree block: the 0x400-byte hash table is AES-CBC decrypted with an
                // all-zero IV; the data IV is the first 16 bytes of the h0 hash for this
                // block's slot (h0 index = block index mod 16). No content-id tweak.
                byte[] decHashes = AesCbcDecrypt(titleKey, new byte[16], hashTable);

                byte[] h0 = new byte[20];
                Buffer.BlockCopy(decHashes, (int)(20 * blockNumber), h0, 0, 20);

                var dataIv = new byte[16];
                Buffer.BlockCopy(h0, 0, dataIv, 0, 16);

                byte[] data = new byte[HashDataSize];
                Buffer.BlockCopy(fullBlock, HashTableSize, data, 0, HashDataSize);
                byte[] decData = AesCbcDecrypt(titleKey, dataIv, data);

                output.Write(decData, (int)soffset, (int)writeSize);
                size -= (uint)writeSize;

                blockNumber = (blockNumber + 1) & 0xF;
                if (soffset != 0)
                {
                    writeSize = dataSize;
                    soffset = 0;
                }
            }
        }

        private static void CopyPartial(Stream src, Stream dst, int count)
        {
            var buffer = new byte[81920];
            int remaining = count;
            while (remaining > 0)
            {
                int read = src.Read(buffer, 0, Math.Min(buffer.Length, remaining));
                if (read <= 0) break;
                dst.Write(buffer, 0, read);
                remaining -= read;
            }
        }

        private static string FindContentFile(string inputPath, string contentId)
        {
            string upper = contentId.ToUpperInvariant();
            foreach (string candidate in new[]
            {
                Path.Combine(inputPath, upper + ".app"),
                Path.Combine(inputPath, contentId + ".app"),
                Path.Combine(inputPath, upper),
                Path.Combine(inputPath, contentId)
            })
            {
                if (File.Exists(candidate)) return candidate;
            }
            throw new FileNotFoundException("content file not found for " + contentId + ".", upper + ".app");
        }

        private static byte[] AesCbcDecrypt(byte[] key, byte[] iv, byte[] ciphertext)
        {
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;
            return aes.CreateDecryptor().TransformFinalBlock(ciphertext, 0, ciphertext.Length);
        }

        private static uint ReadBeU32(byte[] b, int o) => (uint)(b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]);
        private static ushort ReadBeU16(byte[] b, int o) => (ushort)(b[o] << 8 | b[o + 1]);

        private static string ReadName(byte[] b, int offset)
        {
            int end = offset;
            while (end < b.Length && b[end] != 0) end++;
            return Encoding.ASCII.GetString(b, offset, end - offset);
        }

        private static byte[] HexToBytes(string hex)
        {
            hex = hex.Replace(" ", string.Empty).Trim();
            if (hex.Length % 2 != 0)
                throw new FormatException("Hex string must have an even length.");
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return bytes;
        }

        private sealed class FstFileOut
        {
            public FstFileOut(string path, ushort contentId, uint fileOffset, uint fileLength, ushort flags)
            {
                Path = path;
                ContentId = contentId;
                FileOffset = fileOffset;
                FileLength = fileLength;
                Flags = flags;
            }

            public string Path { get; }
            public ushort ContentId { get; }
            public uint FileOffset { get; }
            public uint FileLength { get; }
            public ushort Flags { get; }
        }
    }
}
