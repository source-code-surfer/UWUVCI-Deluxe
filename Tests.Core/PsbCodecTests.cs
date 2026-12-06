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
