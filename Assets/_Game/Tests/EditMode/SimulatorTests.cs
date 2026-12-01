using System.Collections.Generic;
using System.Linq;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Integrations;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    public class SimulatorTests
    {
        const float Frame = 1f / 60f;

        Simulator _simulator;
        List<ChatReceived> _chat;

        [SetUp]
        public void SetUp()
        {
            _simulator = new Simulator(seed: 42);
            _chat = new List<ChatReceived>();
            _simulator.ChatReceived += _chat.Add;
        }

        [Test]
        public void JoinNewViewers_SendsAValidJoinCommandFromEachNewViewer()
        {
            _simulator.JoinNewViewers(25);

            Assert.That(_chat.Count, Is.EqualTo(25));
            Assert.That(_chat.Select(c => c.Viewer.UserId).Distinct().Count(), Is.EqualTo(25));
            Assert.That(_chat.All(c => JoinCommand.Matches(c.Text)), Is.True);
        }

        [Test]
        public void NoiseChat_NeverMatchesTheJoinCommand()
        {
            for (int i = 0; i < 100; i++)
                _simulator.SendNoiseChat();

            Assert.That(_chat.Any(c => JoinCommand.Matches(c.Text)), Is.False);
        }

        [Test]
        public void RepeatJoin_ComesFromAnExistingViewer()
        {
            _simulator.JoinNewViewers(3);
            _chat.Clear();

            _simulator.RepeatJoinFromExistingViewer();

            Assert.That(_chat.Count, Is.EqualTo(1));
            Assert.That(_simulator.Viewers, Does.Contain(_chat[0].Viewer));
        }

        [Test]
        public void JoinBurst_SpreadsEveryJoinOverItsDuration()
        {
            _simulator.StartJoinBurst(200, 1f);

            for (int frame = 0; frame < 30; frame++)
                _simulator.Tick(Frame);
            int afterHalfASecond = _chat.Count;

            for (int frame = 0; frame < 40; frame++)
                _simulator.Tick(Frame);

            Assert.That(afterHalfASecond, Is.InRange(90, 110));
            Assert.That(_chat.Count, Is.EqualTo(200));
            Assert.That(_simulator.BurstJoinsRemaining, Is.EqualTo(0));
        }

        /// <summary>MVP acceptance criterion "Join burst": 200 joins in 1 s, 30 seated, the rest pending, none lost.</summary>
        [Test]
        public void JoinBurstOf200_Seats30AndQueuesTheRest_WithNoneLost()
        {
            var roster = new Roster(new FieldRules(30, 8));
            roster.OpenLobby();
            using var joins = new JoinCommandHandler(_simulator, roster);

            _simulator.StartJoinBurst(200, 1f);
            for (int frame = 0; frame < 70; frame++)
                _simulator.Tick(Frame);

            Assert.That(roster.Seated.Count, Is.EqualTo(30));
            Assert.That(roster.Pending.Count, Is.EqualTo(170));
            Assert.That(roster.Seated.Concat(roster.Pending).Select(v => v.UserId).Distinct().Count(), Is.EqualTo(200));
        }
    }
}
