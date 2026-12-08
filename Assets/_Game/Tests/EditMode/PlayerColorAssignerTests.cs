using System.Linq;
using MarbleRush.Features.Cosmetics;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §5: stable Player Colors, unique within a race until the palette runs out.</summary>
    public class PlayerColorAssignerTests
    {
        const int Palette = 16;

        [Test]
        public void ViewerGetsTheirPreferredColorWhenFree()
        {
            var colors = new PlayerColorAssigner(Palette);

            Assert.That(colors.ColorOf("u1"), Is.EqualTo(PlayerColorAssigner.PreferredColorOf("u1", Palette)));
        }

        [Test]
        public void ColorIsStableAcrossRaces()
        {
            var colors = new PlayerColorAssigner(Palette);
            int first = colors.ColorOf("u1");

            colors.Reset();

            Assert.That(colors.ColorOf("u1"), Is.EqualTo(first));
        }

        [Test]
        public void PreferredColorIsAFixedFunctionOfTheUserId()
        {
            // Guards against switching to string.GetHashCode, which changes between runs.
            Assert.That(PlayerColorAssigner.PreferredColorOf("6812345678901234567", Palette),
                Is.EqualTo(PlayerColorAssigner.PreferredColorOf("6812345678901234567", Palette)));
            Assert.That(PlayerColorAssigner.PreferredColorOf("abc", 16), Is.EqualTo(0x1A47E90B % 16));
        }

        [Test]
        public void AskingAgainInTheSameRace_ReturnsTheSameColor()
        {
            var colors = new PlayerColorAssigner(Palette);
            int first = colors.ColorOf("u1");
            colors.ColorOf("u2");

            Assert.That(colors.ColorOf("u1"), Is.EqualTo(first));
        }

        [Test]
        public void SixteenPlayers_GetSixteenDifferentColors()
        {
            var colors = new PlayerColorAssigner(Palette);

            int[] assigned = Enumerable.Range(1, 16).Select(n => colors.ColorOf($"viewer-{n}")).ToArray();

            Assert.That(assigned.Distinct().Count(), Is.EqualTo(16));
        }

        [Test]
        public void ThirtyPlayers_ReuseColorsEvenly()
        {
            var colors = new PlayerColorAssigner(Palette);

            int[] assigned = Enumerable.Range(1, 30).Select(n => colors.ColorOf($"viewer-{n}")).ToArray();
            int[] uses = Enumerable.Range(0, Palette).Select(c => assigned.Count(a => a == c)).ToArray();

            Assert.That(uses, Has.All.InRange(1, 2));
        }

        [Test]
        public void TakenPreferredColor_MovesToTheNextFreeOne()
        {
            var colors = new PlayerColorAssigner(4);
            string first = "a";
            int preferred = PlayerColorAssigner.PreferredColorOf(first, 4);
            string rival = Enumerable.Range(0, 1000).Select(n => $"r{n}")
                .First(id => PlayerColorAssigner.PreferredColorOf(id, 4) == preferred);

            colors.ColorOf(first);

            Assert.That(colors.ColorOf(rival), Is.EqualTo((preferred + 1) % 4));
        }
    }
}
