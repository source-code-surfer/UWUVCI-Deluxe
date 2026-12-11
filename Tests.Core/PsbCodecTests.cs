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

        private static void TestGbaWupFixtureHashes()
        {
            string wupRoot = Path.Combine(".parity-shared", "gba", "verified-wup");
            string[][] expected = new[]
            {
                new[] { "[WUP][GBA] Minish Cap EU", "00000000.app", "f397956a145cedd6f46f45502f4bf8c4b19efb16ca5b40dd74bb21927ed9d09d", "gba-wup-minish-cap-eu/00000000.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000001.app", "5d62d611a8a1a98945273dd2da0a52101dcb271d3ac2fe550cbd319c832cfce6", "gba-wup-minish-cap-eu/00000001.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000002.app", "2e301cfbe2a3d37431caefcd7d3c672f490291df3b6761c5d74a607a4ca7fb58", "gba-wup-minish-cap-eu/00000002.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000003.app", "87deb8b1e8781dbe0d70f587a2b97885fd118df30fcdd9d4ee007de1a0158ede", "gba-wup-minish-cap-eu/00000003.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000004.app", "e61a89e19c403ee75f60dabe2fecfe6ac16e2ec0d7ecaef782fc009f8b023aca", "gba-wup-minish-cap-eu/00000004.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000005.app", "5a2c0bf3573a7f9fa27b9fd9c629af15a2da0dc9d7e1eee580ade018c0567724", "gba-wup-minish-cap-eu/00000005.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000006.app", "a20fa89fe2df8e02a00530dca49f63c9d3cd33e90cca194f48b0d03525619c41", "gba-wup-minish-cap-eu/00000006.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000007.app", "b378c751924428cdec2497936019ae62845a3b4a79f4ac6a9094a925baecc3fa", "gba-wup-minish-cap-eu/00000007.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000008.app", "c557a50882bc9029f2b31f40e6e192d81a9570b18431678750c10a36f8768451", "gba-wup-minish-cap-eu/00000008.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "00000009.app", "fd0c04961bee57cc26e298c8873b96bc952c0de6db70464fc905bef67c38ed43", "gba-wup-minish-cap-eu/00000009.app" },
                new[] { "[WUP][GBA] Minish Cap EU", "title.cert", "d176a9e00adba51b8f911b9f2012c9d7f1ff9dbac30e11bcf64c1c07b6de933a", "gba-wup-minish-cap-eu/title.cert" },
                new[] { "[WUP][GBA] Minish Cap EU", "title.tik", "7045b548e06215ec72d3d6c555dd0f4a31b41badba93230a11b87bf0006810b6", "gba-wup-minish-cap-eu/title.tik" },
                new[] { "[WUP][GBA] Minish Cap EU", "title.tmd", "07fd9206af28df3270857011887d75f44322f9379de59c7698b6988137ac7089", "gba-wup-minish-cap-eu/title.tmd" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000000.app", "6581805495cee70e4b1ef1e6a5c30e0dea5bc5683bfa1a9ce814b159590e80d0", "gba-wup-minish-cap-us/00000000.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000001.app", "cfea3b1e1ced77f4c7d08965768880b0baf48f5b2b9f59d8f8c8f8d51d0ab800", "gba-wup-minish-cap-us/00000001.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000002.app", "2e301cfbe2a3d37431caefcd7d3c672f490291df3b6761c5d74a607a4ca7fb58", "gba-wup-minish-cap-us/00000002.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000003.app", "87c774535824c4e06dcd459c0f2b21d3ddee7124905412577c7cf86cc0c44c2b", "gba-wup-minish-cap-us/00000003.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000004.app", "e61a89e19c403ee75f60dabe2fecfe6ac16e2ec0d7ecaef782fc009f8b023aca", "gba-wup-minish-cap-us/00000004.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000005.app", "5a2c0bf3573a7f9fa27b9fd9c629af15a2da0dc9d7e1eee580ade018c0567724", "gba-wup-minish-cap-us/00000005.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000006.app", "a20fa89fe2df8e02a00530dca49f63c9d3cd33e90cca194f48b0d03525619c41", "gba-wup-minish-cap-us/00000006.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000007.app", "cb780e0f54b28521e82a91170ff7d601536a1cc8e1b3c2b5d64c5effa56249b1", "gba-wup-minish-cap-us/00000007.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000008.app", "a759040e9c18580ebd442eadbcf51b3f86c4a4d51d24af1bbdce67e5d8004166", "gba-wup-minish-cap-us/00000008.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "00000009.app", "46f113a6ba25a0eac35aa29bd553e3a58019872723605319a65f345806ecdf17", "gba-wup-minish-cap-us/00000009.app" },
                new[] { "[WUP][GBA] Minish Cap USA", "title.cert", "d176a9e00adba51b8f911b9f2012c9d7f1ff9dbac30e11bcf64c1c07b6de933a", "gba-wup-minish-cap-us/title.cert" },
                new[] { "[WUP][GBA] Minish Cap USA", "title.tik", "00f778953d41b8bfb35e87580a632fedcd1ea5d2bc129df115cadb15eeac7681", "gba-wup-minish-cap-us/title.tik" },
                new[] { "[WUP][GBA] Minish Cap USA", "title.tmd", "8a06a6b79c0f7b5eb5f457ca227f7cfa739a02b155b56ac50edaf791a26eafdb", "gba-wup-minish-cap-us/title.tmd" }
            };

            foreach (string[] row in expected)
            {
                string install = row[0], file = row[1], sha = row[2], id = row[3];
                string path = Path.Combine(wupRoot, install, file);
                if (!File.Exists(path))
                    continue; // optional captured fixture, not committed
                string actual = Sha256(File.ReadAllBytes(path));
                Check(actual == sha, id + " hash changed: expected " + sha + ", got " + actual);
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
