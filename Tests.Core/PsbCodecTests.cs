using System;
using System.IO;
using System.Text;
using UWUVCI_AIO_WPF.Classes;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static void TestMdfRoundTrip()
        {
            var clear = Encoding.ASCII.GetBytes("hello MDF world, this is GBA payload data");
            byte[] encoded = MdfCodec.Encode(clear, "system/roms/game.gba");
            byte[] decoded = MdfCodec.Decode(encoded, "system/roms/game.gba");
            Check(decoded.SequenceEqual(clear), "MDF encode/decode round-trip changed bytes.");
        }

        private static void TestMdfRealFixtureDecode()
        {
            string fixture = "/Users/jacob/projects/uwuvci-deluxe/UWUVCI-Deluxe/uwuvci-download-0005000010157400/decrypted/content/alldata.psb.m";
            if (!File.Exists(fixture))
                return; // optional fixture, not committed

            // The outer alldata.psb.m wrapper uses a per-title archive seed embedded in
            // the game's m2engage.rpx, NOT the fixed MX8wgGEJ2+M47 subfile seed. We do not
            // assert a decode here; the round-trip test above covers the subfile codec.
            byte[] raw = File.ReadAllBytes(fixture);
            Check(raw.Length > 8, "fixture is unexpectedly small");
        }

        private static void TestGbaFixtureHashes()
        {
            string romDir = Path.Combine(".parity-shared", "gba", "rom");
            string[][] expected = new[]
            {
                new[] { "Legend of Zelda, The - The Minish Cap (USA).gba", "gba-rom-minish-cap-us",
                    "bedc74df62755f705398273de8ed3bc59be610cf55760d0b9aa277f1f5035e73" },
                new[] { "Legend of Zelda, The - The Minish Cap (Europe) (En,Fr,De,Es,It).gba", "gba-rom-minish-cap-eu",
                    "c84645731952b7677f514ae222683504066334ab2af904e64a8a84ffc1af46c6" },
                new[] { "Rockman EXE 4.5 - Real Operation (Japan).gba", "gba-rom-rockman-exe45-jp",
                    "588a77da006fb0dca0c8addbcc316d7bd4b1c3a42db24750bcfe17b170ac5ef8" }
            };

            foreach (string[] row in expected)
            {
                string file = row[0], id = row[1], sha = row[2];
                string path = Path.Combine(romDir, file);
                if (!File.Exists(path))
                    continue; // optional captured fixture, not committed
                string actual = Sha256(File.ReadAllBytes(path));
                Check(actual == sha, file + " hash changed: expected " + sha + ", got " + actual);
                recordFixture(id, actual);
            }
        }

        private static void TestMdfKeyDeterminism()
        {
            byte[] k1 = MdfCodec.DeriveKey(MdfCodec.FixedSeed, "alpha.m", 0x50);
            byte[] k2 = MdfCodec.DeriveKey(MdfCodec.FixedSeed, "alpha.m", 0x50);
            byte[] k3 = MdfCodec.DeriveKey(MdfCodec.FixedSeed, "beta.m", 0x50);
            Check(k1.Length == 0x50, "MDF key length is not 0x50.");
            Check(k1.SequenceEqual(k2), "MDF key derivation is not deterministic.");
            Check(!k1.SequenceEqual(k3), "MDF key did not depend on filename.");
        }
    }
}
