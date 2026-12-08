using System;
using System.IO;
using System.Linq;
using MarbleRush.Presentation;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §12a (string table) and §12b (sound).</summary>
    public class PresentationRulesTests
    {
        const string TurkishTablePath = "Assets/_Game/Presentation/UI/Resources/Strings/tr.txt";

        static string FindProjectFile(string relativePath)
        {
            // Unity runs tests from the project root; other runners may start deeper in the tree.
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(candidate))
                    return candidate;
            }
            Assert.Fail($"Cannot find {relativePath}");
            return null;
        }

        [Test]
        public void TurkishTable_HasEveryKeyTheGameUses()
        {
            StringTable table = StringTable.Parse(File.ReadAllText(FindProjectFile(TurkishTablePath)));

            string[] missing = TextKeys.All.Where(key => !table.Contains(key)).ToArray();

            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void Parse_ReadsKeysValuesAndSkipsComments()
        {
            StringTable table = StringTable.Parse("# comment\r\n\r\ngreeting = Merhaba {0}!\r\nmath = a = b\n");

            Assert.That(table.Get("greeting"), Is.EqualTo("Merhaba {0}!"));
            Assert.That(table.Get("math"), Is.EqualTo("a = b"));
            Assert.That(table.Keys.Count, Is.EqualTo(2));
        }

        [Test]
        public void Format_FillsPlaceholders()
        {
            StringTable table = StringTable.Parse("players = {0}/{1} yarışçı");

            Assert.That(table.Format("players", 12, 30), Is.EqualTo("12/30 yarışçı"));
        }

        [Test]
        public void MissingKey_IsVisibleOnScreen()
        {
            Assert.That(StringTable.Parse("").Get("lobby.prompt"), Is.EqualTo("[lobby.prompt]"));
        }

        [Test]
        public void DuplicateKey_IsAnError()
        {
            Assert.Throws<FormatException>(() => StringTable.Parse("a = 1\na = 2"));
        }

        [Test]
        public void LineWithoutKey_IsAnError()
        {
            Assert.Throws<FormatException>(() => StringTable.Parse("just text"));
        }

        [Test]
        public void SoundThrottle_AllowsAtMostNPerWindow()
        {
            var throttle = new SoundThrottle(maxPlays: 3, windowSeconds: 0.05f);

            int played = Enumerable.Range(0, 30).Count(_ => throttle.TryPlay(1f));

            Assert.That(played, Is.EqualTo(3));
            Assert.That(throttle.TryPlay(1.06f), Is.True, "A new window opens after 0.05 s.");
        }

        [Test]
        public void SynthesizedSounds_AreNonEmptyAndNeverClip()
        {
            float[][] sounds = { SfxSynth.Beep(), SfxSynth.Go(), SfxSynth.Chime(), SfxSynth.Click(), SfxSynth.Fanfare() };

            foreach (float[] samples in sounds)
            {
                Assert.That(samples.Length, Is.GreaterThan(SfxSynth.SampleRate / 100));
                Assert.That(samples.Max(Math.Abs), Is.LessThanOrEqualTo(1f));
                Assert.That(samples.Max(Math.Abs), Is.GreaterThan(0.05f), "Audible");
                Assert.That(Math.Abs(samples[samples.Length - 1]), Is.LessThan(0.001f), "Ends silent (no click)");
            }
        }
    }
}
