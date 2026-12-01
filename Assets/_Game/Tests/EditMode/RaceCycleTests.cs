using System.Collections.Generic;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §1: the automatic Race Cycle.</summary>
    public class RaceCycleTests
    {
        const float Lobby = 60f, Countdown = 5f, RaceLimit = 90f, Results = 12f;

        Roster _roster;
        RaceCycle _cycle;
        List<RacePhase> _phases;

        [SetUp]
        public void SetUp()
        {
            _roster = new Roster(new FieldRules(30, 8));
            _cycle = new RaceCycle(new RaceCycleTimings(Lobby, Countdown, RaceLimit, Results), _roster);
            _phases = new List<RacePhase>();
            _cycle.PhaseChanged += _phases.Add;
        }

        void Join(int n) => _roster.RequestJoin(new Viewer($"u{n}", $"user{n}", $"Viewer {n}"));

        [Test]
        public void Start_OpensTheFirstLobby()
        {
            _cycle.Start();

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(Lobby));
            Assert.That(_cycle.RaceNumber, Is.EqualTo(1));
            Assert.That(_roster.IsLobbyOpen, Is.True);
        }

        [Test]
        public void RunsThePhasesInOrderAndLoops()
        {
            _cycle.Start();
            Join(1);

            _cycle.Tick(Lobby);
            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Countdown));
            _cycle.Tick(Countdown);
            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Race));
            _cycle.Tick(RaceLimit);
            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Results));
            _cycle.Tick(Results);
            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));

            Assert.That(_phases, Is.EqualTo(new[]
            {
                RacePhase.Lobby, RacePhase.Countdown, RacePhase.Race, RacePhase.Results, RacePhase.Lobby,
            }));
            Assert.That(_cycle.RaceNumber, Is.EqualTo(2));
        }

        [Test]
        public void PhaseHoldsUntilItsTimeRunsOut()
        {
            _cycle.Start();
            Join(1);

            _cycle.Tick(Lobby - 0.01f);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(0.01f).Within(1e-4f));
        }

        [Test]
        public void EmptyLobby_StartsOverInsteadOfRacing()
        {
            int restarts = 0;
            _cycle.LobbyRestarted += () => restarts++;
            _cycle.Start();

            _cycle.Tick(Lobby);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(Lobby));
            Assert.That(_cycle.RaceNumber, Is.EqualTo(1));
            Assert.That(restarts, Is.EqualTo(1));
            Assert.That(_phases, Is.EqualTo(new[] { RacePhase.Lobby }));
        }

        [Test]
        public void JoinAfterAnEmptyLobbyRestart_RacesWhenTheNewLobbyEnds()
        {
            _cycle.Start();
            _cycle.Tick(Lobby);
            Join(1);

            _cycle.Tick(Lobby);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Countdown));
        }

        [Test]
        public void Countdown_ClosesTheLobbyAndFixesTheEntrants()
        {
            _cycle.Start();
            Join(1);

            _cycle.Tick(Lobby);

            Assert.That(_roster.IsLobbyOpen, Is.False);
            Assert.That(_roster.Entrants.Count, Is.EqualTo(8), "1 Player + 7 House Marbles");
        }

        [Test]
        public void FinishRace_EndsTheRaceEarly()
        {
            _cycle.Start();
            Join(1);
            _cycle.Tick(Lobby + Countdown + 10f);

            _cycle.FinishRace();

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Results));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(Results));
        }

        [TestCase(RacePhase.Lobby)]
        [TestCase(RacePhase.Countdown)]
        [TestCase(RacePhase.Results)]
        public void FinishRace_OutsideTheRace_IsIgnored(RacePhase phase)
        {
            _cycle.Start();
            Join(1);
            float elapsed = phase switch
            {
                RacePhase.Countdown => Lobby,
                RacePhase.Results => Lobby + Countdown + RaceLimit,
                _ => 0f,
            };
            _cycle.Tick(elapsed + 0.5f);
            Assert.That(_cycle.Phase, Is.EqualTo(phase), "test setup");

            _cycle.FinishRace();

            Assert.That(_cycle.Phase, Is.EqualTo(phase));
        }

        [Test]
        public void LongFrame_CarriesOvershootIntoTheNextPhase()
        {
            _cycle.Start();
            Join(1);

            _cycle.Tick(Lobby + Countdown + 2f);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Race));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(RaceLimit - 2f).Within(1e-3f));
        }

        [Test]
        public void TickBeforeStart_DoesNothing()
        {
            _cycle.Tick(1000f);

            Assert.That(_phases, Is.Empty);
            Assert.That(_cycle.RaceNumber, Is.EqualTo(0));
        }

        [Test]
        public void PendingJoinsFromTheRace_AreSeatedInTheNextLobby()
        {
            _cycle.Start();
            Join(1);
            _cycle.Tick(Lobby + Countdown);
            Join(2); // During the race.

            _cycle.Tick(RaceLimit + Results);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_roster.Seated.Count, Is.EqualTo(1));
            Assert.That(_roster.Seated[0].UserId, Is.EqualTo("u2"));
        }
    }
}
