using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UWUVCI_AIO_WPF.Classes
{
    // Clean-room TurboGrafx-CD pce.pkg builder: pceconfig.bin + hcd + referenced files.
    public static class BuildTurboCdPcePkg
    {
        private static readonly byte[] PceConfigPrefix =
        {
            0x01, 0x00, 0x00, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
        };

        public static byte[] Build(string directory, IReadOnlyDictionary<string, byte[]> files, string hcdFileName, string hcdText)
        {
            if (string.IsNullOrEmpty(hcdFileName))
                throw new InvalidDataException("No .hcd file present.");

            var output = new List<byte>();

            string hcdPath = Path.Combine(directory, hcdFileName);
            AppendPceConfig(output, hcdPath);
            AppendFileSection(output, hcdPath, files[hcdFileName], "*.hcd");

            foreach (string row in hcdText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] columns = row.Split(',');
                if (columns.Length < 3)
                    continue;
                string fileName = columns[2];
                string path = Path.Combine(directory, fileName);
                if (files.TryGetValue(fileName, out byte[] data))
                    AppendFileSection(output, path, data, fileName);
            }

            byte[] rest = output.ToArray();
            var result = new byte[rest.Length + 4];
            WriteLeU32(result, 0, (uint)rest.Length);
            Buffer.BlockCopy(rest, 0, result, 4, rest.Length);
            return result;
        }

        private static void AppendPceConfig(List<byte> output, string path)
        {
            byte[] name = Encoding.ASCII.GetBytes(path);
            byte[] pceconfigName = Encoding.ASCII.GetBytes("pceconfig.bin");

            WriteLeU32To(output, 160);
            output.AddRange(pceconfigName);
            output.Add(0);
            output.AddRange(PceConfigPrefix);
            output.AddRange(name);
            PadTo(output, 64 - name.Length);
            output.AddRange(name);
            PadTo(output, 64 - name.Length);
        }

        private static void AppendFileSection(List<byte> output, string path, byte[] data, string searchPattern)
        {
            byte[] name = Encoding.ASCII.GetBytes(path);
            WriteLeU32To(output, (uint)data.Length);
            output.AddRange(name);
            output.Add(0);
            output.AddRange(data);
        }

        private static void WriteLeU32To(List<byte> output, uint v)
        {
            output.Add((byte)v);
            output.Add((byte)(v >> 8));
            output.Add((byte)(v >> 16));
            output.Add((byte)(v >> 24));
        }

        private static void WriteLeU32(byte[] b, int o, uint v)
        {
            b[o] = (byte)v;
            b[o + 1] = (byte)(v >> 8);
            b[o + 2] = (byte)(v >> 16);
            b[o + 3] = (byte)(v >> 24);
        }

        private static void PadTo(List<byte> output, int count)
        {
            for (int i = 0; i < count; i++)
                output.Add(0);
        }
    }
}
