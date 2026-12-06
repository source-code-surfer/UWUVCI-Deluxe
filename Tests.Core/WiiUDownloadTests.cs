using System;
using System.IO;
using System.Linq;
using UWUVCI.Application.Managed;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestWiiUTmdParse()
        {
            var data = new byte[0x1000];

            byte[] tid = { 0x00, 0x05, 0x00, 0x01, 0x01, 0x53, 0x00, 0x00 };
            Buffer.BlockCopy(tid, 0, data, 0x18C, 8);

            data[0x1DE] = 0x00;
            data[0x1DF] = 0x02;

            WriteHexAt(data, 0xB04, "abcd0000");
            data[0xB04 + 8] = 0x00; data[0xB04 + 9] = 0x01;
            data[0xB04 + 10] = 0x00; data[0xB04 + 11] = 0x00;

            WriteHexAt(data, 0xB34, "ef010000");
            data[0xB34 + 8] = 0x00; data[0xB34 + 9] = 0x02;
            data[0xB34 + 10] = 0x00; data[0xB34 + 11] = 0x02;

            var tmd = WiiUTmd.Parse(data);

            Check(tmd.TitleId == "0005000101530000", "TMD title ID is wrong: " + tmd.TitleId);
            Check(tmd.ContentCount == 2, "TMD content count is wrong.");
            Check(tmd.GetContent(0).Id == "abcd0000", "First content ID is wrong: " + tmd.GetContent(0).Id);
            Check(tmd.GetContent(0).Index == 1, "First content index is wrong.");
            Check(!tmd.GetContent(0).HasHashTree, "First content should not have a hash tree.");
            Check(tmd.GetContent(1).Id == "ef010000", "Second content ID is wrong: " + tmd.GetContent(1).Id);
            Check(tmd.GetContent(1).Index == 2, "Second content index is wrong.");
            Check(tmd.GetContent(1).HasHashTree, "Second content should have a hash tree.");
        }

        private static void WriteHexAt(byte[] data, int offset, string hex)
        {
            for (int i = 0; i < hex.Length; i += 2)
                data[offset + i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
        }
    }
}
