using MarbleRush.Features.Players;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §4: Name Label rules.</summary>
    public class NameLabelFormatterTests
    {
        /// <summary>Stands in for the label font: Latin + Turkish letters, digits and common symbols; no emoji.</summary>
        static bool LatinFont(int codePoint) => codePoint < 0x2000;

        static string Format(string nickname, string username = "user_1") =>
            NameLabelFormatter.Format(nickname, username, LatinFont);

        [Test]
        public void PlainNickname_IsKept()
        {
            Assert.That(Format("Ayşe"), Is.EqualTo("Ayşe"));
        }

        [Test]
        public void TurkishLetters_AreKept()
        {
            Assert.That(Format("ÇağlaİĞÜŞÖı"), Is.EqualTo("ÇağlaİĞÜŞÖı"));
        }

        [Test]
        public void Emoji_AreRemoved()
        {
            Assert.That(Format("🔥Ayşe🔥"), Is.EqualTo("Ayşe"));
        }

        [Test]
        public void EmojiSequencesWithJoinersAndSkinTones_AreRemovedCompletely()
        {
            Assert.That(Format("Can 👨‍👩‍👧 👍🏽 ❤️"), Is.EqualTo("Can"));
        }

        [Test]
        public void Whitespace_IsCollapsedAndTrimmed()
        {
            Assert.That(Format("  Ali \t  Veli  "), Is.EqualTo("Ali Veli"));
        }

        [Test]
        public void SpaceLeftByARemovedEmoji_IsCollapsed()
        {
            Assert.That(Format("Ali 🔥 Veli"), Is.EqualTo("Ali Veli"));
        }

        [Test]
        public void FourteenCharacters_AreNotCut()
        {
            Assert.That(Format("Abcdefghijklmn"), Is.EqualTo("Abcdefghijklmn"));
        }

        [Test]
        public void LongNickname_IsCutTo14WithEllipsis()
        {
            string label = Format("Abcdefghijklmnopq");

            Assert.That(label, Is.EqualTo("Abcdefghijklm…"));
            Assert.That(label.Length, Is.EqualTo(14));
        }

        [Test]
        public void CutNeverLeavesASpaceBeforeTheEllipsis()
        {
            Assert.That(Format("Abcdefghijkl mnop"), Is.EqualTo("Abcdefghijkl…"));
        }

        [Test]
        public void OnlyEmoji_FallsBackToUsername()
        {
            Assert.That(Format("🔥🔥🔥", "fire_fan"), Is.EqualTo("@fire_fan"));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void EmptyNickname_FallsBackToUsername(string nickname)
        {
            Assert.That(Format(nickname, "someone"), Is.EqualTo("@someone"));
        }

        [Test]
        public void NothingUsable_ShowsAQuestionMark()
        {
            Assert.That(Format("🔥", ""), Is.EqualTo("?"));
        }

        [Test]
        public void ControlCharacters_AreRemoved()
        {
            Assert.That(Format("A\u0000l\u0007i​"), Is.EqualTo("Ali"));
        }

        [Test]
        public void LoneSurrogates_AreRemovedInsteadOfCrashing()
        {
            int asked = 0;
            string label = NameLabelFormatter.Format("A\uD800li\uDC00", "u", codePoint =>
            {
                asked++;
                return char.ConvertFromUtf32(codePoint).Length > 0; // Throws for a surrogate.
            });

            Assert.That(label, Is.EqualTo("Ali"));
            Assert.That(asked, Is.EqualTo(3), "The font is only asked about valid code points.");
        }
    }
}
