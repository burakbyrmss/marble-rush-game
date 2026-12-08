using System.Linq;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §7: finishers in crossing order, then DNF by Progress.</summary>
    public class RaceRankingTests
    {
        static RaceEntrant P(string id) => RaceEntrant.ForPlayer(new Viewer(id, id, id));

        [Test]
        public void FinishersComeFirstInCrossingOrder_ThenDnfByProgress()
        {
            var ranking = RaceRanking.Rank(new[]
            {
                new MarbleOutcome(P("slow-dnf"), 0, 0.3f),
                new MarbleOutcome(P("second"), 2, 1f),
                new MarbleOutcome(P("far-dnf"), 0, 0.9f),
                new MarbleOutcome(P("first"), 1, 1f),
            });

            Assert.That(ranking.Select(r => r.Entrant.Viewer.UserId), Is.EqualTo(new[] { "first", "second", "far-dnf", "slow-dnf" }));
            Assert.That(ranking.Select(r => r.Place), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(ranking.Select(r => r.IsDnf), Is.EqualTo(new[] { false, false, true, true }));
        }

        [Test]
        public void EqualProgress_KeepsInputOrder()
        {
            var ranking = RaceRanking.Rank(new[]
            {
                new MarbleOutcome(P("a"), 0, 0.5f),
                new MarbleOutcome(P("b"), 0, 0.5f),
            });

            Assert.That(ranking.Select(r => r.Entrant.Viewer.UserId), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void HouseMarblesAreRankedLikeEveryoneElse()
        {
            var ranking = RaceRanking.Rank(new[]
            {
                new MarbleOutcome(P("player"), 2, 1f),
                new MarbleOutcome(RaceEntrant.ForHouseMarble(1), 1, 1f),
            });

            Assert.That(ranking[0].Entrant.IsHouseMarble, Is.True);
        }

        [Test]
        public void NobodyFinished_AllDnf()
        {
            var ranking = RaceRanking.Rank(new[] { new MarbleOutcome(P("a"), 0, 0.2f) });

            Assert.That(ranking.Single().IsDnf, Is.True);
            Assert.That(ranking.Single().Place, Is.EqualTo(1));
        }
    }
}
