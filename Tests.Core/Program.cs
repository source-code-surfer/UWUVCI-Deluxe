using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UWUVCI_AIO_WPF.Classes;
using UWUVCI_AIO_WPF.Models;

namespace UWUVCI.RegressionTests
{
    internal static partial class Program
    {
        private static int passed;
        private static int failed;
        private static readonly List<KeyValuePair<string, string>> fixtures = new List<KeyValuePair<string, string>>();
        private const int LayoutOffset = 0xA0;
        private const int FirstSection = LayoutOffset + 0x14;
        private const int FrameOffset = FirstSection + 0x1C + 0x60;
        private const int MaskOffset = FrameOffset + 0x80;

        private static int Main(string[] args)
        {
            foreach (bool wide in new[] { false, true })
                foreach (bool dark in new[] { false, true })
                    Run($"N64 widescreen={wide}, remove dark filter={dark}", () => TestN64(wide, dark));
            Run("N64 malformed layouts fail without partial patches", TestMalformedLayouts);
            Run("Quiz selects every topic and shuffles questions and answers", TestQuizRandomization);
            Run("Incomplete quiz cannot pass", TestIncompleteQuiz);
            Run("Incorrect quiz returns to page one and clears the attempt", TestQuizFailure);
            Run("Failed retries reselect and reshuffle questions and answers", TestQuizRetryRandomization);
            Run("Correct quiz passes", TestQuizPass);
            Run("Back navigation preserves an unfinished attempt", TestQuizBack);
            Run("QuizScreen replaces legacy flags and completion round-trips", TestQuizSettings);
            Run("DOL header parses documented sections", TestDolHeaderParsing);
            Run("GCT binary parses codes and ignores terminator", TestGctBinaryParse);
            Run("GCT text parses and writes round-trip", TestGctTextRoundTrip);
            Run("DOL address maps and patches big-endian value", TestDolPatch);
            Run("RetroInject injects ROM at WUP magic", TestRetroInject);
            Run("Rpx deflate round-trips inflated section", TestRpxRoundTrip);
            Run("Rpx ELF shell decompress/compress round-trips", TestRpxElfShellRoundTrip);
            Run("Rpx decompress matches reference on real SNES fixture", TestRpxDecompressRealFixture);
            Run("ChangeAspectRatio applies wide constants", TestChangeAspectRatio);
            Run("ChangeAspectRatio picks NES vs SNES constants", TestChangeAspectRatioNesSnes);
            Run("BuildPcePkg builds documented pce.pkg structure", TestBuildPcePkg);
            Run("BuildPcePkg matches reference pce.pkg on real TG16 fixture", TestBuildPcePkgRealFixture);
            Run("BuildTurboCdPcePkg builds pce.pkg with referenced files", TestBuildTurboCd);
            Run("WiiU TMD parses content records", TestWiiUTmdParse);
            Run("TGA encode/decode round-trips pixels", TestTgaRoundTrip);
            Run("TGA validate rejects malformed input", TestTgaValidateRejects);
            Run("png2tga resizes and writes 32-bit TGA", TestPngToTga);
            Run("tga2png writes a valid PNG", TestTgaToPng);
            Run("boot sound converts to 16-bit stereo 48k 6s WAV", TestBootSoundWavConversion);
            Run("N64 z64 normalize is identity", TestN64NormalizeZ64Identity);
            Run("N64 n64 normalize to z64", TestN64NormalizeN64);
            Run("N64 v64 normalize to z64", TestN64NormalizeV64);
            Run("N64 unknown byte order rejected", TestN64RejectsUnknown);
            Run("MDF key derivation deterministic and filename-dependent", TestMdfKeyDeterminism);
            Run("MDF encode/decode round-trips", TestMdfRoundTrip);
            Run("MDF decodes real alldata.psb.m fixture", TestMdfRealFixtureDecode);
            Run("captured GBA fixture hashes match the parity catalog", TestGbaFixtureHashes);
            Run("verified WUP install hashes match the parity catalog", TestGbaWupFixtureHashes);
            Run("nfs2iso2nfs args built from Wii config", TestBuildNfs2Iso2NfsArgs);
            Run("Application CopyDirectory runs against an in-memory IFileSystem fake", TestCopyDirectoryThroughFileSystemFake);
            Run("GC disc system files extract from raw disc", GcDiscSystemFilesTests.Run);
            Run("wii-vmc SMART video mode patch flips NTSC<->PAL", WiiVideoModePatcherTests.Run);
            Run("nincfg.bin generator matches NintendontConfig layout", NintendontConfigGeneratorTests.Run);
            Run("GBA alldata PSB injector matches inject_gba reference", GbaPsbInjectorTests.Run);
            Run("GetExtTypePatcher patches GetExtType function in main.dol", GetExtTypePatcherTests.Run);

            Console.WriteLine($"{passed} passed; {failed} failed.");
            if (args.Length > 0)
                WriteFixtureManifest(args[0]);
            return failed == 0 ? 0 : 1;
        }

        private static void recordFixture(string id, string hash)
        {
            fixtures.Add(new KeyValuePair<string, string>(id, hash));
        }

        private static void WriteFixtureManifest(string path)
        {
            var obj = new JObject();
            var arr = new JArray();
            foreach (var f in fixtures)
                arr.Add(new JObject { ["id"] = f.Key, ["sha256"] = f.Value });
            obj["fixtures"] = arr;
            File.WriteAllText(path, obj.ToString());
            Console.WriteLine($"Wrote fixture manifest to {path}");
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL " + name + Environment.NewLine + ex);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void TestN64(bool wide, bool dark)
        {
            byte[] original = MakeFrameLayout();
            byte[] actual = (byte[])original.Clone();
            N64FrameLayoutPatcher.Apply(actual, wide, dark);
            if (!wide && !dark)
            {
                Check(actual.SequenceEqual(original), "Default settings must not modify the archive.");
                return;
            }

            Check(Hex(actual, FrameOffset + 0x2C) == "00-00-00-00", "Translation must be cleared.");
            Check(Hex(actual, FrameOffset + 0x30) == "00-00-00-00", "X translation must be cleared.");
            Check(Hex(actual, FrameOffset + 0x44) == "3F-80-00-00", "X scale must be a big-endian float 1.");
            Check(Hex(actual, FrameOffset + 0x48) == "3F-80-00-00", "Y scale must be a big-endian float 1.");
            Check(Hex(actual, FrameOffset + 0x4C) == (wide ? "44-F0-00-00" : "44-B4-00-00"),
                "The requested aspect ratio was not written.");
            Check(actual[MaskOffset + 8] == (dark ? 0 : 1), "Dark-filter visibility is wrong.");

            var changedRanges = new HashSet<int>();
            foreach (int offset in new[] { 0x2C, 0x30, 0x44, 0x48, 0x4C })
                foreach (int index in Enumerable.Range(FrameOffset + offset, 4))
                    changedRanges.Add(index);
            changedRanges.Add(MaskOffset + 8);
            Check(Enumerable.Range(0, actual.Length).All(i => changedRanges.Contains(i) || actual[i] == original[i]),
                "The patch modified bytes outside the frame and filter fields.");
        }

        private static void TestMalformedLayouts()
        {
            var damaged = new List<byte[]> { MakeFrameLayout().Take(32).ToArray() };
            foreach (Action<byte[]> corrupt in new Action<byte[]>[]
            {
                bytes => bytes[0] = 0,
                bytes => Put32(bytes, 0x0C, 0x7FFFFFFF),
                bytes => Put16(bytes, LayoutOffset + 6, 4),
                bytes => Put32(bytes, LayoutOffset + 0x0C, 0x7FFFFFFF),
                bytes => Put32(bytes, FirstSection + 4, 0),
                bytes => Put32(bytes, FirstSection + 4, 0x7FFFFFFF),
                bytes => WriteName(bytes, MaskOffset, "missing_mask"),
                bytes => WriteTag(bytes, FrameOffset, "pan1")
            })
            {
                byte[] bytes = MakeFrameLayout();
                corrupt(bytes);
                damaged.Add(bytes);
            }

            foreach (byte[] bytes in damaged)
            {
                byte[] before = (byte[])bytes.Clone();
                bool rejected = false;
                try { N64FrameLayoutPatcher.Apply(bytes, true, true); }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected, "An invalid archive was accepted.");
                Check(bytes.SequenceEqual(before), "A failed patch changed the input.");
            }
        }

        private static TutorialSession EnterQuiz(TutorialSession session)
        {
            while (!session.IsQuiz)
                session.Next();
            return session;
        }

        private static void AnswerCorrectly(TutorialSession session)
        {
            foreach (var question in session.Questions)
                question.Answers.Single(a => a.IsCorrect).IsSelected = true;
        }

        private static void TestQuizRandomization()
        {
            var prompts = new HashSet<string>();
            var firstTopics = new HashSet<string>();
            var correctPositions = new HashSet<int>();
            for (int seed = 0; seed < 128; seed++)
            {
                var session = EnterQuiz(new TutorialSession(new Random(seed)));
                Check(session.Questions.Count == TutorialContent.Pages.Count, "A topic was omitted.");
                Check(session.Questions.Select(q => q.Topic).Distinct().Count() == TutorialContent.Pages.Count,
                    "A topic was repeated.");
                firstTopics.Add(session.Questions[0].Topic);
                foreach (var question in session.Questions)
                {
                    var page = TutorialContent.Pages.Single(p => p.Title == question.Topic);
                    Check(page.Questions.Any(q => q.Prompt == question.Prompt), "Question is not taught by its page.");
                    Check(question.Answers.Count == 4 && question.Answers.Count(a => a.IsCorrect) == 1,
                        "Each question needs four answers with one correct answer.");
                    Check(question.Answers.Select(a => a.Text).Distinct().Count() == 4, "An answer was repeated.");
                    Check(question.Answers.All(a => !a.IsSelected), "A new question has a preselected answer.");
                    prompts.Add(question.Prompt);
                    correctPositions.Add(question.Answers.ToList().FindIndex(a => a.IsCorrect));
                }
            }
            Check(prompts.Count == TutorialContent.Pages.Sum(p => p.Questions.Count), "Question selection did not vary.");
            Check(firstTopics.Count == TutorialContent.Pages.Count, "Question order did not vary across topics.");
            Check(correctPositions.Count == 4, "Correct answers did not appear in every answer position.");
        }

        private static void TestIncompleteQuiz()
        {
            var session = new TutorialSession(new Random(1));
            Check(session.Submit() == QuizResult.Incomplete, "A quiz passed before reading any pages.");
            session.Back();
            Check(session.PageIndex == 0, "Back navigation went before the first page.");
            EnterQuiz(session);
            Check(session.Submit() == QuizResult.Incomplete && session.IsQuiz, "An empty quiz was accepted.");
            session.Questions[0].Answers.Single(a => a.IsCorrect).IsSelected = true;
            Check(session.Submit() == QuizResult.Incomplete && session.IsQuiz, "A partially answered quiz was accepted.");
        }

        private static void TestQuizFailure()
        {
            var session = EnterQuiz(new TutorialSession(new Random(2)));
            var oldQuestions = session.Questions;
            AnswerCorrectly(session);
            oldQuestions[0].Answers.Single(a => a.IsCorrect).IsSelected = false;
            oldQuestions[0].Answers.First(a => !a.IsCorrect).IsSelected = true;
            Check(session.Submit() == QuizResult.Failed, "An incorrect answer was accepted.");
            Check(session.PageIndex == 0 && session.Questions == null, "Failure did not reset the tutorial.");
            EnterQuiz(session);
            Check(!ReferenceEquals(oldQuestions, session.Questions), "Retry reused the old question objects.");
            Check(session.Questions.All(q => q.Answers.All(a => !a.IsSelected)), "Retry kept old selections.");
        }

        private static void TestQuizPass()
        {
            var session = EnterQuiz(new TutorialSession(new Random(3)));
            AnswerCorrectly(session);
            Check(session.Submit() == QuizResult.Passed, "A fully correct attempt did not pass.");
        }

        private static void TestQuizRetryRandomization()
        {
            var session = new TutorialSession(new Random(5));
            var questionSets = new HashSet<string>();
            var topicOrders = new HashSet<string>();
            var answerPositions = new HashSet<string>();
            IReadOnlyList<QuizQuestion> previousQuestions = null;
            string previousFingerprint = null;
            for (int attempt = 0; attempt <= 128; attempt++)
            {
                EnterQuiz(session);
                Check(!ReferenceEquals(previousQuestions, session.Questions), "Retry reused the old attempt.");
                Check(session.Questions.All(q => q.Answers.All(a => !a.IsSelected)), "Retry kept old selections.");
                var byTopic = session.Questions.OrderBy(q => q.Topic).ToList();
                questionSets.Add(string.Join("|", byTopic.Select(q => q.Prompt)));
                topicOrders.Add(string.Join("|", session.Questions.Select(q => q.Topic)));
                answerPositions.Add(string.Join("|", byTopic.Select(q => q.Answers.ToList().FindIndex(a => a.IsCorrect))));
                string fingerprint = string.Join("\n", session.Questions.Select(q =>
                    q.Prompt + "\n" + string.Join("\n", q.Answers.Select(a => a.Text))));
                Check(fingerprint != previousFingerprint, "Retry repeated the exact same quiz and answer order.");
                if (previousQuestions != null)
                {
                    var oldGroups = new HashSet<string>(previousQuestions.Select(q => q.Answers[0].GroupName));
                    Check(session.Questions.All(q => !oldGroups.Contains(q.Answers[0].GroupName)),
                        "Retry reused a previous radio-button group.");
                }
                previousQuestions = session.Questions;
                previousFingerprint = fingerprint;
                AnswerCorrectly(session);
                session.Questions[0].Answers.Single(a => a.IsCorrect).IsSelected = false;
                session.Questions[0].Answers.First(a => !a.IsCorrect).IsSelected = true;
                Check(session.Submit() == QuizResult.Failed && session.PageIndex == 0 && session.Questions == null,
                    "A failed retry did not return to the first page and discard its questions.");
            }
            Check(questionSets.Count > 1, "Retries did not select new questions.");
            Check(topicOrders.Count > 1, "Retries did not shuffle question order.");
            Check(answerPositions.Count > 1, "Retries did not shuffle correct answer positions.");
        }

        private static void TestQuizBack()
        {
            var session = EnterQuiz(new TutorialSession(new Random(4)));
            var questions = session.Questions;
            questions[0].Answers[0].IsSelected = true;
            session.Back();
            Check(!session.IsQuiz, "Back did not leave the quiz.");
            session.Next();
            Check(ReferenceEquals(questions, session.Questions) && questions[0].Answers[0].IsSelected,
                "Reviewing a page unexpectedly replaced the current attempt.");
        }

        private static void TestQuizSettings()
        {
            Check(new JsonAppSettings().QuizScreen == 0, "New settings must require the quiz.");
            var settings = JsonConvert.DeserializeObject<JsonAppSettings>(
                "{\"IsFirstLaunch\":false,\"CompletedTutorialVersion\":1,\"ShowZestyFork\":false,\"BasePath\":\"original-base\"}");
            Check(settings.QuizScreen == 0,
                "An old tutorial-completed setting bypasses the new quiz.");
            settings.QuizScreen = 1;
            var saved = JObject.FromObject(settings);
            Check(saved["QuizScreen"].Type == JTokenType.Integer && (int)saved["QuizScreen"] == 1,
                "Quiz completion was not saved as numeric QuizScreen=1.");
            Check(saved["IsFirstLaunch"] == null && saved["CompletedTutorialVersion"] == null &&
                saved["ShowZestyFork"] == null, "Saving settings retained obsolete tutorial or promotion flags.");
            var restored = saved.ToObject<JsonAppSettings>();
            Check(restored.QuizScreen == 1 && restored.BasePath == "original-base",
                "Saving quiz completion changed unrelated settings.");
            restored.QuizScreen = 0;
            var reset = JsonConvert.DeserializeObject<JsonAppSettings>(JsonConvert.SerializeObject(restored));
            Check(reset.QuizScreen == 0 && reset.BasePath == "original-base",
                "Resetting QuizScreen did not persist or changed unrelated settings.");
        }

        private static byte[] MakeFrameLayout()
        {
            byte[] bytes = Enumerable.Repeat((byte)0xCC, 0x500).ToArray();
            WriteTag(bytes, 0, "SARC");
            Put16(bytes, 4, 0x14);
            Put16(bytes, 6, 0xFEFF);
            Put32(bytes, 8, bytes.Length);
            Put32(bytes, 0x0C, 0x80);
            WriteTag(bytes, 0x14, "SFAT");
            Put16(bytes, 0x18, 0x0C);
            Put16(bytes, 0x1A, 2);
            Put32(bytes, 0x28, 0);
            Put32(bytes, 0x2C, 0x10);
            Put32(bytes, 0x38, 0x20);
            Put32(bytes, 0x3C, 0x230);
            WriteTag(bytes, LayoutOffset, "FLYT");
            Put16(bytes, LayoutOffset + 4, 0xFEFF);
            Put16(bytes, LayoutOffset + 6, 0x14);
            Put32(bytes, LayoutOffset + 0x0C, 0x210);
            Put16(bytes, LayoutOffset + 0x10, 5);
            WriteTag(bytes, FirstSection, "lyt1");
            Put32(bytes, FirstSection + 4, 0x1C);
            WriteTag(bytes, FirstSection + 0x1C, "pan1");
            Put32(bytes, FirstSection + 0x20, 0x60);
            WriteName(bytes, FirstSection + 0x1C, "frame");
            foreach (var pane in new[]
            {
                new { Offset = FrameOffset, Name = "frame" },
                new { Offset = MaskOffset, Name = "frame_mask" },
                new { Offset = MaskOffset + 0x80, Name = "power_save_bg" }
            })
            {
                WriteTag(bytes, pane.Offset, "pic1");
                Put32(bytes, pane.Offset + 4, 0x80);
                bytes[pane.Offset + 8] = 1;
                WriteName(bytes, pane.Offset, pane.Name);
            }
            return bytes;
        }

        private static void TestRetroInject()
        {
            var elf = MakeRetroInjectElf();
            var rom = MakeRetroInjectRom();
            byte[] output = RetroInject.Inject((byte[])elf.Clone(), (byte[])rom.Clone());

            const int vcInject = 0x50 + 16;
            int expectedLength = elf.Length;
            Check(output.Length == expectedLength, "RetroInject output length is wrong.");
            Check(HexEq(output, 0, elf, 0, vcInject), "RetroInject did not preserve the ELF prefix.");
            Check(HexEq(output, vcInject, rom, 0, rom.Length), "RetroInject did not write the ROM at the VC offset.");
            Check(HexEq(output, vcInject + rom.Length, elf, vcInject + rom.Length, elf.Length - vcInject - rom.Length),
                "RetroInject did not preserve the ELF suffix.");
        }

        private static bool HexEq(byte[] a, int a0, byte[] b, int b0, int len)
        {
            for (int i = 0; i < len; i++)
                if (a[a0 + i] != b[b0 + i]) return false;
            return true;
        }

        private static byte[] MakeRetroInjectElf()
        {
            var elf = Enumerable.Repeat((byte)0xCC, 0x200).ToArray();
            int wup = 0x50; // arbitrary WUP index below the inject offset
            elf[wup] = 0x57; elf[wup + 1] = 0x55; elf[wup + 2] = 0x50; elf[wup + 3] = 0x2D; // "WUP-"
            elf[wup - 14] = 0x01; // NES vc_size_key -> 0x10000
            elf[wup + 16] = 0x4E; elf[wup + 17] = 0x45; elf[wup + 18] = 0x53; elf[wup + 19] = 0x1A; // NES magic
            return elf;
        }

        private static byte[] MakeRetroInjectRom()
        {
            return new byte[] { 0x4E, 0x45, 0x53, 0x1A, 0x10, 0x20, 0x30, 0x40 };
        }

        private static void TestRpxRoundTrip()
        {
            var original = Enumerable.Range(0, 1024).Select(i => (byte)(i * 31 % 251)).ToArray();
            byte[] deflated = RpxCompression.DeflateSection(original);
            byte[] roundtrip = RpxCompression.InflateSection(deflated);
            Check(roundtrip.SequenceEqual(original), "RPX deflate/inflate round-trip changed bytes.");
        }

        private static void TestRpxElfShellRoundTrip()
        {
            var text = Enumerable.Range(0, 5000).Select(i => (byte)(i * 7 % 253)).ToArray();
            byte[] compressed = RpxCompression.Compress(BuildMinimalRpx(text));
            byte[] recovered = RpxCompression.Decompress(compressed);
            byte[] textAfter = ReadSectionContent(recovered, 1);
            Check(textAfter.SequenceEqual(text), "RPX ELF shell did not preserve .text content across a compress/decompress round-trip.");
        }

        private static void TestRpxDecompressRealFixture()
        {
            string path = Path.Combine("uwuvci-download-0005000010109500", "decrypted", "code", "WUP-JACE.rpx");
            if (!File.Exists(path))
                return; // optional base fixture, not committed

            byte[] decompressed = RpxCompression.Decompress(File.ReadAllBytes(path));
            string actual = Sha256(decompressed);
            const string reference = "fc95f323e46b091f57d1da2c68a2772d82d0d912666d8493c8d1420328a23410";
            Check(actual == reference,
                "RPX decompress diverged from wiiurpxtool -d: expected " + reference + ", got " + actual);
            recordFixture("snes-base-dkc-us-rpx-decompressed", actual);
        }

        private static byte[] BuildMinimalRpx(byte[] text)
        {
            const int shnum = 3;
            const int shoff = 64;
            const int shentsize = 40;
            int textOffset = shoff + shnum * shentsize;
            int crcsOffset = AlignUp(textOffset + text.Length, 0x40);
            int fileSize = crcsOffset + shnum * 4;

            var rpx = new byte[fileSize];
            rpx[0] = 0x7F; rpx[1] = 0x45; rpx[2] = 0x4C; rpx[3] = 0x46;
            rpx[4] = 1; rpx[5] = 2;
            rpx[16] = 0xFE; rpx[17] = 0x01;
            rpx[18] = 0x00; rpx[19] = 0x14;
            WriteBe32(rpx, 32, shoff);
            WriteBe16(rpx, 40, 52);
            WriteBe16(rpx, 46, shentsize);
            WriteBe16(rpx, 48, shnum);
            WriteBe16(rpx, 50, 0);

            WriteSectionHeader(rpx, shoff + shentsize, 1, 0x6u, textOffset, text.Length);
            WriteSectionHeader(rpx, shoff + 2 * shentsize, 0x80000003u, 0, crcsOffset, shnum * 4);

            Array.Copy(text, 0, rpx, textOffset, text.Length);
            return rpx;
        }

        private static byte[] ReadSectionContent(byte[] rpx, int index)
        {
            int shoff = (rpx[32] << 24) | (rpx[33] << 16) | (rpx[34] << 8) | rpx[35];
            int o = shoff + index * 40;
            int offset = (rpx[o + 16] << 24) | (rpx[o + 17] << 16) | (rpx[o + 18] << 8) | rpx[o + 19];
            int size = (rpx[o + 20] << 24) | (rpx[o + 21] << 16) | (rpx[o + 22] << 8) | rpx[o + 23];
            var content = new byte[size];
            Array.Copy(rpx, offset, content, 0, size);
            return content;
        }

        private static void WriteSectionHeader(byte[] rpx, int o, uint type, uint flags, int offset, int size)
        {
            WriteBe32(rpx, o + 4, type);
            WriteBe32(rpx, o + 8, flags);
            WriteBe32(rpx, o + 16, (uint)offset);
            WriteBe32(rpx, o + 20, (uint)size);
            WriteBe32(rpx, o + 32, 0x40);
        }

        private static int AlignUp(int value, int alignment) => (value + alignment - 1) / alignment * alignment;

        private static void WriteBe16(byte[] b, int o, int v)
        {
            b[o] = (byte)(v >> 8);
            b[o + 1] = (byte)v;
        }

        private static void WriteBe32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        private static void TestChangeAspectRatio()
        {
            var data = MakeAspectData();

            ChangeAspectRatio.Apply(data, "/w");

            Check(data[0x100] == 0x04 && data[0x104] == 0x05 && data[0x105] == 0xA0, "TV_WIDE was not written at the TV position.");
            Check(data[0x200] == 0x39 && data[0x202] == 0x02 && data[0x203] == 0x80, "PAD_WIDE was not written at the PAD position.");
        }

        private static void TestChangeAspectRatioNesSnes()
        {
            var nes = MakeAspectData();
            nes[0x710] = (byte)'N'; nes[0x711] = (byte)'E'; nes[0x712] = (byte)'S';
            ChangeAspectRatio.Apply(nes, "");
            Check(nes[0x100] == 0x04 && nes[0x104] == 0x09 && nes[0x105] == 0x5F, "NES_TV was not written at the TV position.");
            Check(nes[0x200] == 0x39 && nes[0x202] == 0x04 && nes[0x203] == 0x29, "NES_PAD was not written at the PAD position.");

            var snes = MakeAspectData();
            ChangeAspectRatio.Apply(snes, "");
            Check(snes[0x100] == 0x04 && snes[0x104] == 0x08 && snes[0x105] == 0xC0, "SNES_TV was not written at the TV position.");
            Check(snes[0x200] == 0x39 && snes[0x202] == 0x03 && snes[0x203] == 0xE4, "SNES_PAD was not written at the PAD position.");
        }

        private static byte[] MakeAspectData()
        {
            var data = new byte[0x800];
            Buffer.BlockCopy(new byte[] { 0x04, 0x38, 0x38, 0xE0, 0x07, 0x80, 0x90 }, 0, data, 0x100, 7); // TV
            Buffer.BlockCopy(new byte[] { 0x39, 0x20, 0x03, 0x56, 0x38, 0x60 }, 0, data, 0x200, 6); // PAD
            return data;
        }

        private static void TestBuildPcePkg()
        {
            var rom = Enumerable.Range(0, 256).Select(i => (byte)(i % 251)).ToArray();
            string name = "game.pce";
            byte[] pkg = BuildPcePkg.Build(rom, name);

            int totalLength = 4 + 4 + 14 + 32 + 64 + 64 + (4 + 1 + name.Length + rom.Length) * 2;
            Check(pkg.Length == totalLength, "pce.pkg total length is wrong.");
            Check(pkg[0] == (byte)((totalLength - 4) & 0xFF), "pce.pkg total size (LE) is wrong.");
            Check(pkg[4] == 160 && pkg[5] == 0 && pkg[6] == 0 && pkg[7] == 0, "pce.pkg config-size field (0xA0) is wrong.");
        }

        private static void TestBuildPcePkgRealFixture()
        {
            string romPath = Path.Combine(".parity-shared", "tg16", "rom", "R-Type I (Japan) (En).pce");
            if (!File.Exists(romPath))
                return; // optional base fixture, not committed

            byte[] pkg = BuildPcePkg.Build(File.ReadAllBytes(romPath), "R-Type I (Japan) (En).pce");
            string actual = Sha256(pkg);
            const string reference = "2400230b68d3c0e55b6bcd37c1d9864787a306d2957b1593d51a7b6ab97073cc";
            Check(actual == reference,
                "BuildPcePkg diverged from the reference pce.pkg: expected " + reference + ", got " + actual);
            recordFixture("tg16-rtype-jp-pcepkg", actual);
        }

        private static void TestBuildTurboCd()
        {
            var files = new Dictionary<string, byte[]>
            {
                ["game.hcd"] = new byte[] { 0x01, 0x02, 0x03 },
                ["track01.bin"] = new byte[] { 0x10, 0x20 }
            };
            string hcdText = "0,0,game.hcd\n0,1,track01.bin\n";
            byte[] pkg = BuildTurboCdPcePkg.Build("dir", files, "game.hcd", hcdText);

            Check(pkg.Length > 4, "pce.pkg is empty.");
            Check(pkg[0] == (byte)((pkg.Length - 4) & 0xFF), "pce.pkg total size (LE) is wrong.");
        }

        private static string Hex(byte[] bytes, int offset) => BitConverter.ToString(bytes, offset, 4);

        private static void TestDolHeaderParsing()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "sample.dol");
            var bytes = new byte[0x200];
            // Header: 7 text sections then 11 data sections, each an (offset, addr, size)
            // little-endian triple as BinaryReader.ReadUInt32 parses.
            uint[] off = { 0x100, 0x120 };
            uint[] addr = { 0x80003100, 0x80004100 };
            uint[] size = { 0x20, 0x10 };
            int idx = 0;
            for (int i = 0; i < 7; i++)
            {
                if (i < 2) { Put32LE(bytes, i * 12, off[idx]); Put32LE(bytes, i * 12 + 4, addr[idx]); Put32LE(bytes, i * 12 + 8, size[idx]); idx++; }
            }
            File.WriteAllBytes(path, bytes);

            var sections = DolSection.ReadDolHeader(path);
            Check(sections.Count == 2, "Expected two non-empty DOL sections.");
            Check(sections[0].MemoryAddress == 0x80003100 && sections[0].FileOffset == 0x100 && sections[0].Size == 0x20,
                "First DOL section was misparsed.");
            Check(sections[1].MemoryAddress == 0x80004100 && sections[1].FileOffset == 0x120 && sections[1].Size == 0x10,
                "Second DOL section was misparsed.");

            string hash = Sha256(File.ReadAllBytes(path));
            recordFixture("dol-header-sample", hash);
            Directory.Delete(dir, true);
        }

        private static void TestGctBinaryParse()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "sample.gct");
            var bytes = new byte[24];
            Put32BE(bytes, 0, 0x04000000); Put32BE(bytes, 4, 0x00000011);
            Put32BE(bytes, 8, 0x04000004); Put32BE(bytes, 12, 0x00000022);
            Put32BE(bytes, 16, 0xF0000000); Put32BE(bytes, 20, 0x00000000);
            File.WriteAllBytes(path, bytes);

            var codes = GctCode.ParseGctFile(path);
            Check(codes.Count == 2, "GCT parser did not read exactly two codes before terminator.");
            Check(codes[0].Address == 0x04000000 && codes[0].Value == 0x00000011, "First GCT code misread.");
            Check(codes[1].Address == 0x04000004 && codes[1].Value == 0x00000022, "Second GCT code misread.");

            string hash = Sha256(File.ReadAllBytes(path));
            recordFixture("gct-binary-sample", hash);
            Directory.Delete(dir, true);
        }

        private static void TestGctTextRoundTrip()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string txt = Path.Combine(dir, "sample.txt");
            File.WriteAllText(txt, "[GGG01]\n$Invincibility\n04000000 00000011\n04000004 00000022\n");
            var (codes, gameId) = GctCode.ParseOcarinaOrDolphinTxtFile(txt);
            Check(gameId == "GGG01", "Game ID not parsed: " + gameId);
            Check(codes.Count == 2, "TXT parser did not read two codes.");
            string outGct = Path.Combine(dir, "out.gct");
            GctCode.WriteGctFile(outGct, codes);
            var roundtrip = GctCode.ParseGctFile(outGct);
            Check(roundtrip.Count == 2, "Written GCT did not round-trip to two codes.");
            Check(roundtrip[0].Address == 0x04000000 && roundtrip[0].Value == 0x00000011 &&
                  roundtrip[1].Address == 0x04000004 && roundtrip[1].Value == 0x00000022,
                "GCT round-trip changed codes.");
            Directory.Delete(dir, true);
        }

        private static void TestDolPatch()
        {
            string dir = Path.Combine(Path.GetTempPath(), "uwuvci-fixtures-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "sample.dol");
            var bytes = new byte[0x200];
            uint off = 0x100; uint addr = 0x80003100; uint size = 0x20;
            Put32LE(bytes, 0, off); Put32LE(bytes, 4, addr); Put32LE(bytes, 8, size);
            File.WriteAllBytes(path, bytes);

            var dol = new Dol();
            var sections = DolSection.ReadDolHeader(path);
            int mapped = dol.MemoryToDolOffset(0x80003104u, sections);
            Check(mapped == 0x104, "Memory-to-offset mapping is wrong: " + mapped);

            var codes = new List<GctCode> { new GctCode(addr, 0xDEADBEEF) };
            dol.PatchDolFile(path, codes);
            string patched = Path.Combine(dir, "patched_dol.dol");
            Check(File.Exists(patched), "Patched DOL was not written.");
            byte[] data = File.ReadAllBytes(patched);
            Check(data[0x100] == 0xDE && data[0x101] == 0xAD && data[0x102] == 0xBE && data[0x103] == 0xEF,
                "Patch value was not written big-endian.");

            string hash = Sha256(data);
            recordFixture("dol-patched-sample", hash);
            Directory.Delete(dir, true);
        }

        private static void Put32LE(byte[] bytes, int offset, uint value)
        {
            bytes[offset] = (byte)(value & 0xFF);
            bytes[offset + 1] = (byte)((value >> 8) & 0xFF);
            bytes[offset + 2] = (byte)((value >> 16) & 0xFF);
            bytes[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static void Put32BE(byte[] bytes, int offset, uint value)
        {
            bytes[offset] = (byte)((value >> 24) & 0xFF);
            bytes[offset + 1] = (byte)((value >> 16) & 0xFF);
            bytes[offset + 2] = (byte)((value >> 8) & 0xFF);
            bytes[offset + 3] = (byte)(value & 0xFF);
        }

        private static string Sha256(byte[] data)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private static void WriteTag(byte[] bytes, int offset, string tag) =>
            Encoding.ASCII.GetBytes(tag).CopyTo(bytes, offset);

        private static void WriteName(byte[] bytes, int paneOffset, string name)
        {
            Array.Clear(bytes, paneOffset + 0x0C, 0x18);
            WriteTag(bytes, paneOffset + 0x0C, name);
        }

        private static void Put16(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value >> 8);
            bytes[offset + 1] = (byte)value;
        }

        private static void Put32(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value >> 24);
            bytes[offset + 1] = (byte)(value >> 16);
            bytes[offset + 2] = (byte)(value >> 8);
            bytes[offset + 3] = (byte)value;
        }
    }
}
