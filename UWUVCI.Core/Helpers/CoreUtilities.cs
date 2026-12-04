using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace UWUVCI_AIO_WPF.Helpers
{
    public static class CoreUtilities
    {
        public static int GetDeterministicHashCode(string str)
        {
            unchecked
            {
                int hash1 = (5381 << 16) + 5381;
                int hash2 = hash1;

                for (int i = 0; i < str.Length; i += 2)
                {
                    hash1 = ((hash1 << 5) + hash1) ^ str[i];
                    if (i == str.Length - 1)
                        break;
                    hash2 = ((hash2 << 5) + hash2) ^ str[i + 1];
                }

                return hash1 + (hash2 * 1566083941);
            }
        }

        public static string GetMd5Hash(MD5 md5Hash, byte[] input)
        {
            byte[] hashData = md5Hash.ComputeHash(input);
            return ConvertByteArrayToHexString(hashData);
        }

        public static string GetMd5Hash(MD5 md5Hash, string input)
        {
            byte[] hashData = md5Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
            return ConvertByteArrayToHexString(hashData);
        }

        public static string ConvertByteArrayToHexString(byte[] data)
        {
            StringBuilder hexString = new StringBuilder(data.Length * 2);
            foreach (byte b in data)
                hexString.Append(b.ToString("x2"));
            return hexString.ToString();
        }

        public static string GetCodeOfNumbers(int number)
        {
            string ts = number.ToString();
            int n1 = Convert.ToInt32(ts[0] + ts[1]);
            int n2 = Convert.ToInt32(ts[2] + ts[3]);
            int n3 = Convert.ToInt32(ts[4] + ts[5]);
            int n4;
            try
            {
                n4 = Convert.ToInt32(ts[6] + ts[7]);
            }
            catch (Exception)
            {
                n4 = Convert.ToInt32(ts[6]);
            }

            char[] letters = new char[] { 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h', 'i', 'j', 'k', 'l', 'm', 'n', 'o', 'p', 'q', 'r', 's', 't', 'u', 'v', 'w', 'x', 'y', 'z' };
            while (n1 > 23) n1 -= 23;
            while (n2 > 23) n2 -= 23;
            while (n3 > 23) n3 -= 23;
            while (n4 > 23) n4 -= 23;
            var toret = new char[] { letters[n1], letters[n2], letters[n3], letters[n4] };
            return new string(toret).ToUpper();
        }

        public static string ByteArrayToString(byte[] arr)
        {
            return new ASCIIEncoding().GetString(arr);
        }

        public static string ToHex(this string input)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in input)
                sb.AppendFormat("{0:X2}", (int)c);
            return sb.ToString().Trim();
        }

        public static string FormatBytes(long bytes)
        {
            string[] Suffix = { "B", "KB", "MB", "GB", "TB" };
            int i;
            double dblSByte = bytes;
            for (i = 0; i < Suffix.Length && bytes >= 1024; i++, bytes /= 1024)
            {
                dblSByte = bytes / 1024.0;
            }

            return string.Format("{0:0.##} {1}", dblSByte, Suffix[i]);
        }

        public static List<int> Find(byte[] buffer, byte[] pattern, int startIndex)
        {
            List<int> positions = new List<int>();
            int i = Array.IndexOf(buffer, pattern[0], startIndex);
            while (i >= 0 && i <= buffer.Length - pattern.Length)
            {
                byte[] segment = new byte[pattern.Length];
                Buffer.BlockCopy(buffer, i, segment, 0, pattern.Length);
                if (segment.SequenceEqual(pattern))
                    positions.Add(i);
                i = Array.IndexOf(buffer, pattern[0], i + 1);
            }
            return positions;
        }
    }
}
