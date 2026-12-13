using System;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    public class JoinCommandHandlerTests
    {
        sealed class FakeSource : ILiveEventSource
        {
            public event Action<ChatReceived> ChatReceived;
#pragma warning disable CS0067 // Join Commands come only from chat.
            public event Action<GiftReceived> GiftReceived;
#pragma warning restore CS0067
            public void Say(Viewer viewer, string text) => ChatReceived?.Invoke(new ChatReceived(viewer, text));
            public bool HasListeners => ChatReceived != null;
        }

        static readonly Viewer Ayse = new Viewer("u1", "ayse", "Ayşe");

        [Test]
        public void JoinCommand_RequestsAJoin()
        {
            var source = new FakeSource();
            var roster = new Roster(new FieldRules(30, 0));
            roster.OpenLobby();
            using var handler = new JoinCommandHandler(source, roster);

            source.Say(Ayse, "KATIL");

            Assert.That(roster.Seated, Is.EqualTo(new[] { Ayse }));
        }

        [Test]
        public void OtherChat_IsIgnored()
        {
            var source = new FakeSource();
            var roster = new Roster(new FieldRules(30, 0));
            roster.OpenLobby();
            using var handler = new JoinCommandHandler(source, roster);

            source.Say(Ayse, "katil kim?");

            Assert.That(roster.Seated, Is.Empty);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var source = new FakeSource();
            var handler = new JoinCommandHandler(source, new Roster(new FieldRules(30, 0)));

            handler.Dispose();

            Assert.That(source.HasListeners, Is.False);
        }
    }
}
