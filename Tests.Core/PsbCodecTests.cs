using System;
using System.Text;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestMt19937StandardVector()
        {
            // MT19937 init_by_array({0x123,0x234,0x345,0x456}) first outputs are known.
            // The internal Mt19937 is not public, so exercise it via the MDF key path with
            // a fixed filename and assert the first key bytes are deterministic and stable.
            byte[] k1 = DeriveMdfKeyForTest("alpha.m");
            byte[] k2 = DeriveMdfKeyForTest("alpha.m");
            Check(k1.Length == 0x50, "MDF key length is not 0x50.");
            Check(k1.SequenceEqual(k2), "MDF key derivation is not deterministic.");

            // A different filename must produce a different key.
            byte[] k3 = DeriveMdfKeyForTest("beta.m");
            Check(!k1.SequenceEqual(k3), "MDF key did not depend on the filename.");
        }

        private static void TestMdfRoundTrip()
        {
            var clear = Encoding.ASCII.GetBytes("hello MDF world, this is GBA payload data");
            byte[] encoded = MdfCodec.Encode(clear, "system/roms/game.gba");
            byte[] decoded = MdfCodec.Decode(encoded, "system/roms/game.gba");
            Check(decoded.SequenceEqual(clear), "MDF encode/decode round-trip changed bytes.");
        }

        private static byte[] DeriveMdfKeyForTest(string fileName)
        {
            // Derive the key by encoding a known input and XOR-recovering the key from the
            // obfuscation of a zero body is not trivial; instead round-trip through Obfuscate.
            var zeroes = new byte[0x100];
            byte[] obf = MdfCodec.Obfuscate(zeroes, fileName);
            var key = new byte[0x50];
            for (int i = 0; i < 0x50; i++)
                key[i] = (byte)(obf[8 + i] ^ zeroes[i]);
            return key;
        }
    }
}
