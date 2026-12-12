using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Mersenne Twister MT19937, clean-room from the public spec, matching the
    // GMWare.M2 MArchive key derivation (MD5(seed+filename) -> 4 LE u32 seeds ->
    // init_by_array -> little-endian u32 stream).
    internal sealed class Mt19937
    {
        private const int N = 624;
        private const int M = 397;
        private const uint MatrixA = 0x9908B0DF;
        private const uint UpperMask = 0x80000000;
        private const uint LowerMask = 0x7FFFFFFF;

        private readonly uint[] _mt = new uint[N];
        private int _mti = N + 1;

        public void InitByArray(uint[] initKey)
        {
            _mt[0] = 19650218;
            for (int i = 1; i < N; i++)
            {
                uint x = _mt[i - 1];
                _mt[i] = (uint)((1812433253UL * (x ^ (x >> 30)) + (uint)i) & 0xFFFFFFFF);
            }

            int k = 1, keyLength = initKey.Length;
            for (int i = N > keyLength ? N : keyLength, ki = 0; i > 0; i--, ki = (ki + 1) % keyLength)
            {
                _mt[k] = (uint)((_mt[k] ^ ((_mt[k - 1] ^ (_mt[k - 1] >> 30)) * 1664525)) + initKey[ki] + (uint)ki);
                k++;
                if (k >= N) { _mt[0] = _mt[N - 1]; k = 1; }
            }
            for (int i = N - 1; i > 0; i--)
            {
                _mt[k] = (uint)((_mt[k] ^ ((_mt[k - 1] ^ (_mt[k - 1] >> 30)) * 1566083941)) - (uint)k);
                k++;
                if (k >= N) { _mt[0] = _mt[N - 1]; k = 1; }
            }
            _mt[0] = UpperMask;
            _mti = N;
        }

        public uint NextUInt32()
        {
            if (_mti >= N)
            {
                int i;
                for (i = 0; i < N - M; i++)
                {
                    uint y = (_mt[i] & UpperMask) | (_mt[i + 1] & LowerMask);
                    _mt[i] = _mt[i + M] ^ (y >> 1) ^ ((y & 1) * MatrixA);
                }
                for (; i < N - 1; i++)
                {
                    uint y = (_mt[i] & UpperMask) | (_mt[i + 1] & LowerMask);
                    _mt[i] = _mt[i + (M - N)] ^ (y >> 1) ^ ((y & 1) * MatrixA);
                }
                uint yLast = (_mt[N - 1] & UpperMask) | (_mt[0] & LowerMask);
                _mt[N - 1] = _mt[M - 1] ^ (yLast >> 1) ^ ((yLast & 1) * MatrixA);
                _mti = 0;
            }

            uint z = _mt[_mti++];
            z ^= z >> 11;
            z ^= (z << 7) & 0x9D2C5680;
            z ^= (z << 15) & 0xEFC60000;
            z ^= z >> 18;
            return z;
        }
    }

    // MArchive (.m) container: 8-byte header (codec sig + LE length) then a codec
    // payload, XOR-obfuscated from byte 8 onward with a per-file key. Matches the
    // GMWare.M2 MArchiveCryptoStream semantics (seed + lowercase basename).
    public static class MdfCodec
    {
        public const string FixedSeed = "MX8wgGEJ2+M47";
        public const int DefaultKeyLength = 0x50;

        public static byte[] DeriveKey(string seed, string fileName, int keyLength)
        {
            string hashSeed = seed + Path.GetFileName(fileName).ToLower();
            byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes(hashSeed));
            var twisterSeed = new uint[4];
            for (int i = 0; i < 4; i++)
                twisterSeed[i] = BitConverter.ToUInt32(hash, i * 4);

            var twister = new Mt19937();
            twister.InitByArray(twisterSeed);

            var key = new byte[keyLength];
            int produced = 0;
            while (produced < keyLength)
            {
                byte[] word = BitConverter.GetBytes(twister.NextUInt32());
                int copy = Math.Min(4, keyLength - produced);
                Buffer.BlockCopy(word, 0, key, produced, copy);
                produced += copy;
            }
            return key;
        }

        public static byte[] Unwrap(byte[] data, string fileName, string seed = FixedSeed, int keyLength = DefaultKeyLength)
        {
            if (data == null || data.Length < 8)
                throw new InvalidDataException("MArchive is too small.");

            byte[] key = DeriveKey(seed, fileName, keyLength);
            var output = new byte[data.Length];
            Buffer.BlockCopy(data, 0, output, 0, 8);
            for (int i = 8; i < data.Length; i++)
                output[i] = (byte)(data[i] ^ key[(i - 8) % keyLength]);
            return output;
        }

        // Decodes a .m file: XOR-deobfuscate the body, then decompress with zlib.
        // Returns the clear payload (for mdf/zlib; mzs/mfl unsupported, throws).
        public static byte[] Decode(byte[] data, string fileName, string seed = FixedSeed, int keyLength = DefaultKeyLength)
        {
            byte[] deobf = Unwrap(data, fileName, seed, keyLength);
            string sig = Encoding.ASCII.GetString(deobf, 0, 3);
            if (sig == "mdf")
            {
                int bodyLen = deobf.Length - 8;
                using var input = new MemoryStream(deobf, 8, bodyLen);
                using var zlib = new System.IO.Compression.ZLibStream(input, System.IO.Compression.CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                return output.ToArray();
            }
            throw new NotSupportedException($"Unsupported MArchive codec '{sig}' (only mdf/zlib supported).");
        }

        public static byte[] Encode(byte[] clearData, string fileName, string seed = FixedSeed, int keyLength = DefaultKeyLength)
        {
            byte[] body;
            using (var mem = new MemoryStream())
            using (var zlib = new System.IO.Compression.ZLibStream(mem, System.IO.Compression.CompressionLevel.SmallestSize, leaveOpen: true))
            {
                zlib.Write(clearData, 0, clearData.Length);
                zlib.Close();
                body = mem.ToArray();
            }

            var withHeader = new byte[8 + body.Length];
            withHeader[0] = (byte)'m'; withHeader[1] = (byte)'d'; withHeader[2] = (byte)'f'; withHeader[3] = 0;
            int len = clearData.Length;
            withHeader[4] = (byte)(len & 0xFF);
            withHeader[5] = (byte)((len >> 8) & 0xFF);
            withHeader[6] = (byte)((len >> 16) & 0xFF);
            withHeader[7] = (byte)((len >> 24) & 0xFF);
            Buffer.BlockCopy(body, 0, withHeader, 8, body.Length);

            byte[] key = DeriveKey(seed, fileName, keyLength);
            for (int i = 8; i < withHeader.Length; i++)
                withHeader[i] = (byte)(withHeader[i] ^ key[(i - 8) % keyLength]);
            return withHeader;
        }
    }
}
