using System.Collections.Generic;
using System.Linq;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §1–§3: seats, Player Cap, Pending Joins and House Marbles.</summary>
    public class RosterTests
    {
        static Viewer V(int n) => new Viewer($"u{n}", $"user{n}", $"Viewer {n}");

        static Roster OpenRoster(int cap = 3, int minimumField = 0)
        {
            var roster = new Roster(new FieldRules(cap, minimumField));
            roster.OpenLobby();
            return roster;
        }

        static IEnumerable<string> Ids(IEnumerable<Viewer> viewers) => viewers.Select(v => v.UserId);

        [Test]
        public void SeatsInJoinOrderUpToTheCap()
        {
            Roster roster = OpenRoster(cap: 2);

            Assert.That(roster.RequestJoin(V(1)), Is.EqualTo(JoinOutcome.Seated));
            Assert.That(roster.RequestJoin(V(2)), Is.EqualTo(JoinOutcome.Seated));
            Assert.That(roster.RequestJoin(V(3)), Is.EqualTo(JoinOutcome.Pending));

            Assert.That(Ids(roster.Seated), Is.EqualTo(new[] { "u1", "u2" }));
            Assert.That(Ids(roster.Pending), Is.EqualTo(new[] { "u3" }));
        }

        [Test]
        public void RepeatJoinInTheLobby_IsIgnored()
        {
            Roster roster = OpenRoster();
            roster.RequestJoin(V(1));

            Assert.That(roster.RequestJoin(V(1)), Is.EqualTo(JoinOutcome.Ignored));
            Assert.That(roster.Seated.Count, Is.EqualTo(1));
        }

        [Test]
        public void IdentityIsTheUserId_NotTheName()
        {
            Roster roster = OpenRoster();
            roster.RequestJoin(new Viewer("u1", "old_handle", "Old Name"));

            Assert.That(roster.RequestJoin(new Viewer("u1", "new_handle", "New Name")), Is.EqualTo(JoinOutcome.Ignored));
            Assert.That(roster.RequestJoin(new Viewer("u2", "old_handle", "Old Name")), Is.EqualTo(JoinOutcome.Seated));
        }

        [Test]
        public void RepeatJoinWhilePending_IsIgnored()
        {
            Roster roster = OpenRoster(cap: 1);
            roster.RequestJoin(V(1));
            roster.RequestJoin(V(2));

            Assert.That(roster.RequestJoin(V(2)), Is.EqualTo(JoinOutcome.Ignored));
            Assert.That(roster.Pending.Count, Is.EqualTo(1));
        }

        [Test]
        public void JoinOutsideTheLobby_BecomesPending()
        {
            var roster = new Roster(new FieldRules(3, 0));

            Assert.That(roster.RequestJoin(V(1)), Is.EqualTo(JoinOutcome.Pending));
            Assert.That(roster.Seated, Is.Empty);
        }

        [Test]
        public void CurrentRacerJoiningDuringTheRace_BecomesPendingForTheNextRace()
        {
            Roster roster = OpenRoster();
            roster.RequestJoin(V(1));
            roster.CloseLobby();

            Assert.That(roster.RequestJoin(V(1)), Is.EqualTo(JoinOutcome.Pending));
            Assert.That(roster.RequestJoin(V(1)), Is.EqualTo(JoinOutcome.Ignored));
        }

        [Test]
        public void NextLobby_SeatsPendingJoinsFirstInArrivalOrder_AndKeepsTheRestPending()
        {
            Roster roster = OpenRoster(cap: 2);
            for (int n = 1; n <= 5; n++)
                roster.RequestJoin(V(n)); // u1, u2 seated; u3, u4, u5 pending.
            roster.CloseLobby();
            roster.RequestJoin(V(6)); // Joined during the race.

            roster.OpenLobby();

            Assert.That(Ids(roster.Seated), Is.EqualTo(new[] { "u3", "u4" }));
            Assert.That(Ids(roster.Pending), Is.EqualTo(new[] { "u5", "u6" }));
            Assert.That(roster.RequestJoin(V(7)), Is.EqualTo(JoinOutcome.Pending), "New joins queue behind earlier Pending Joins.");
        }

        [Test]
        public void SeatsDoNotCarryOverToTheNextRace()
        {
            Roster roster = OpenRoster();
            roster.RequestJoin(V(1));
            roster.CloseLobby();

            roster.OpenLobby();

            Assert.That(roster.Seated, Is.Empty);
            Assert.That(roster.HasPlayers, Is.False);
        }

        [Test]
        public void CloseLobby_FillsWithNumberedHouseMarblesUpToTheMinimumField()
        {
            Roster roster = OpenRoster(cap: 30, minimumField: 8);
            roster.RequestJoin(V(1));
            roster.RequestJoin(V(2));

            IReadOnlyList<RaceEntrant> entrants = roster.CloseLobby();

            Assert.That(entrants.Count, Is.EqualTo(8));
            Assert.That(entrants.Take(2).Select(e => e.Viewer.UserId), Is.EqualTo(new[] { "u1", "u2" }));
            Assert.That(entrants.Skip(2).All(e => e.IsHouseMarble), Is.True);
            Assert.That(entrants.Skip(2).Select(e => e.HouseNumber), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
        }

        [Test]
        public void CloseLobby_AddsNoHouseMarblesWhenThereAreEnoughPlayers()
        {
            Roster roster = OpenRoster(cap: 30, minimumField: 2);
            for (int n = 1; n <= 3; n++)
                roster.RequestJoin(V(n));

            Assert.That(roster.CloseLobby().Any(e => e.IsHouseMarble), Is.False);
        }

        [Test]
        public void JoinHandled_ReportsEveryOutcome()
        {
            Roster roster = OpenRoster(cap: 1);
            var outcomes = new List<JoinOutcome>();
            roster.JoinHandled += (_, outcome) => outcomes.Add(outcome);

            roster.RequestJoin(V(1));
            roster.RequestJoin(V(1));
            roster.RequestJoin(V(2));

            Assert.That(outcomes, Is.EqualTo(new[] { JoinOutcome.Seated, JoinOutcome.Ignored, JoinOutcome.Pending }));
        }
    }
}
