using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Mersenne Twister MT19937 (init_by_array + genrand_int32), used by the MArchive
    // format to derive the per-file XOR key. Clean-room from the public MT19937 spec.
    internal sealed class Mt19937
    {
        private const int N = 624;
        private const int M = 397;
        private const uint MatrixA = 0x9908B0DF;
        private const uint UpperMask = 0x80000000;
        private const uint LowerMask = 0x7FFFFFFF;

        private readonly uint[] _mt = new uint[N];
        private int _mti = N + 1;

        public Mt19937() { }

        public void InitByArray(uint[] initKey)
        {
            for (int i = 0; i < N; i++)
                _mt[i] = 0;

            _mt[0] = 19650218;
            int k = 1;
            int keyLength = initKey.Length;
            for (int i = N > keyLength ? N : keyLength, ki = 0; i > 0; i--, ki = (ki + 1) % keyLength)
            {
                _mt[k] = (_mt[k] ^ ((_mt[k - 1] ^ (_mt[k - 1] >> 30)) * 1664525)) + initKey[ki] + (uint)k;
                k++;
                if (k >= N) { _mt[0] = _mt[N - 1]; k = 1; }
            }
            for (int i = N - 1, ki = 0; i > 0; i--, ki = (ki + 1) % keyLength)
            {
                _mt[k] = (_mt[k] ^ ((_mt[k - 1] ^ (_mt[k - 1] >> 30)) * 1566083941)) - (uint)k;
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

    // MDF (.m) container codec: deflate + XOR obfuscation keyed by MD5(seed+filename).
    public static class MdfCodec
    {
        public const string FixedSeed = "MX8wgGEJ2+M47";
        public const int KeyLength = 0x50;

        public static byte[] Decrypt(byte[] data)
        {
            if (data == null || data.Length < 8)
                throw new InvalidDataException("MDF is too small.");

            if (data[0] != (byte)'m' || data[1] != (byte)'d' || data[2] != (byte)'f' || data[3] != 0)
                return data; // not obfuscated

            byte[] key = DeriveKey("");
            var output = new byte[data.Length - 8];
            for (int i = 0; i < output.Length; i++)
                output[i] = (byte)(data[i + 8] ^ key[i % key.Length]);
            return output;
        }

        public static byte[] Decompress(byte[] data)
        {
            if (data.Length >= 8 && data[0] == (byte)'m' && data[1] == (byte)'d' && data[2] == (byte)'f' && data[3] == 0)
            {
                int bodyLen = data.Length - 8;
                using var input = new System.IO.MemoryStream(data, 8, bodyLen);
                using var zlib = new System.IO.Compression.ZLibStream(input, System.IO.Compression.CompressionMode.Decompress);
                using var output = new System.IO.MemoryStream();
                zlib.CopyTo(output);
                return output.ToArray();
            }
            return data;
        }

        // Full decode path for a .m file: XOR-deobfuscate (keyed by filename), then zlib.
        public static byte[] Decode(byte[] data, string fileName)
        {
            byte[] deobf = Deobfuscate(data, fileName);
            return Decompress(deobf);
        }

        public static byte[] Deobfuscate(byte[] data, string fileName)
        {
            if (data == null || data.Length < 8)
                return data;
            if (!(data[0] == (byte)'m' && data[1] == (byte)'d' && data[2] == (byte)'f' && data[3] == 0))
                return data;

            byte[] key = DeriveKey(fileName);
            var output = new byte[data.Length];
            Buffer.BlockCopy(data, 0, output, 0, 8);
            for (int i = 8; i < data.Length; i++)
                output[i] = (byte)(data[i] ^ key[(i - 8) % key.Length]);
            return output;
        }

        public static byte[] Obfuscate(byte[] body, string fileName)
        {
            byte[] key = DeriveKey(fileName);
            var output = new byte[8 + body.Length];
            output[0] = (byte)'m'; output[1] = (byte)'d'; output[2] = (byte)'f'; output[3] = 0;
            for (int i = 0; i < body.Length; i++)
                output[8 + i] = (byte)(body[i] ^ key[i % key.Length]);
            return output;
        }

        public static byte[] Encode(byte[] clearData, string fileName)
        {
            // Compress (zlib), then prepend the mdf header, then obfuscate.
            byte[] body;
            using (var mem = new System.IO.MemoryStream())
            using (var zlib = new System.IO.Compression.ZLibStream(mem, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
            {
                zlib.Write(clearData, 0, clearData.Length);
                zlib.Flush();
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

            return Obfuscate(body, fileName);
        }

        private static byte[] DeriveKey(string fileName)
        {
            string seedStr = FixedSeed + System.IO.Path.GetFileName(fileName).ToLowerInvariant();
            byte[] seedBytes = Encoding.Latin1.GetBytes(seedStr);
            byte[] md5 = MD5.HashData(seedBytes);

            var seeds = new uint[4];
            for (int i = 0; i < 4; i++)
                seeds[i] = BitConverter.ToUInt32(md5, i * 4);

            var mt = new Mt19937();
            mt.InitByArray(seeds);

            var key = new byte[KeyLength];
            int produced = 0;
            while (produced < KeyLength)
            {
                uint v = mt.NextUInt32();
                byte[] b = BitConverter.GetBytes(v);
                int copy = Math.Min(4, KeyLength - produced);
                Buffer.BlockCopy(b, 0, key, produced, copy);
                produced += copy;
            }
            return key;
        }
    }
}
