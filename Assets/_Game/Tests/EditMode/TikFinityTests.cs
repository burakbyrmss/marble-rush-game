using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;
using MarbleRush.Integrations;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    public class MiniJsonTests
    {
        [Test]
        public void ParsesObjectsArraysAndScalars()
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(
                "{\"a\": [1, -2.5e1, true, false, null], \"b\": {\"c\": \"x\"}, \"d\": \"\"}");

            var list = (List<object>)root["a"];
            Assert.That(((MiniJson.JsonNumber)list[0]).Value, Is.EqualTo(1));
            Assert.That(((MiniJson.JsonNumber)list[1]).Value, Is.EqualTo(-25));
            Assert.That(list[2], Is.EqualTo(true));
            Assert.That(list[3], Is.EqualTo(false));
            Assert.That(list[4], Is.Null);
            Assert.That(((Dictionary<string, object>)root["b"])["c"], Is.EqualTo("x"));
            Assert.That(root["d"], Is.EqualTo(string.Empty));
        }

        [Test]
        public void DecodesEscapes_IncludingTurkishAndEmojiSurrogates()
        {
            object value = MiniJson.Parse("\"Ka\\u0131l \\\"q\\\" \\ud83d\\ude80 \\n\"");

            Assert.That(value, Is.EqualTo("Kaıl \"q\" 🚀 \n"));
        }

        [Test]
        public void KeepsBigNumbersExact()
        {
            var number = (MiniJson.JsonNumber)MiniJson.Parse("7012345678901234567");

            Assert.That(number.Text, Is.EqualTo("7012345678901234567"), "A double would round this id.");
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("{\"a\":}")]
        [TestCase("[1,]")]
        [TestCase("\"open")]
        [TestCase("{} extra")]
        [TestCase("tru")]
        public void RejectsInvalidJson(string json)
        {
            Assert.That(MiniJson.TryParse(json, out _), Is.False);
        }

        [Test]
        public void RejectsVeryDeepNesting()
        {
            Assert.That(MiniJson.TryParse(new string('[', 200) + new string(']', 200), out _), Is.False);
        }
    }

    /// <summary>Requirements §8: TikFinity messages become the game's Live Events.</summary>
    public class TikFinityMessageTests
    {
        [Test]
        public void Chat_BecomesChatReceived()
        {
            const string raw = "{\"event\":\"chat\",\"data\":{\"userId\":\"7012345678901234567\",\"uniqueId\":\"ayse_tr\",\"nickname\":\"Ayşe 🌙\",\"comment\":\"katıl\"}}";

            TikFinityMessage.Kind kind = TikFinityMessage.Parse(raw, out ChatReceived chat, out _);

            Assert.That(kind, Is.EqualTo(TikFinityMessage.Kind.Chat));
            Assert.That(chat.Viewer.UserId, Is.EqualTo("7012345678901234567"));
            Assert.That(chat.Viewer.Username, Is.EqualTo("ayse_tr"));
            Assert.That(chat.Viewer.Nickname, Is.EqualTo("Ayşe 🌙"));
            Assert.That(chat.Text, Is.EqualTo("katıl"));
        }

        [Test]
        public void NumericUserId_IsKeptExactly()
        {
            const string raw = "{\"event\":\"chat\",\"data\":{\"userId\":7012345678901234567,\"uniqueId\":\"a\",\"comment\":\"x\"}}";

            TikFinityMessage.Parse(raw, out ChatReceived chat, out _);

            Assert.That(chat.Viewer.UserId, Is.EqualTo("7012345678901234567"));
        }

        [Test]
        public void MissingUserId_FallsBackToTheUsername_AndMissingNicknameToo()
        {
            const string raw = "{\"event\":\"chat\",\"data\":{\"uniqueId\":\"can\",\"comment\":\"katıl\"}}";

            TikFinityMessage.Parse(raw, out ChatReceived chat, out _);

            Assert.That(chat.Viewer.UserId, Is.EqualTo("u:can"));
            Assert.That(chat.Viewer.Nickname, Is.EqualTo("can"));
        }

        [Test]
        public void ChatWithNoSender_IsInvalid()
        {
            Assert.That(TikFinityMessage.Parse("{\"event\":\"chat\",\"data\":{\"comment\":\"katıl\"}}", out _, out _),
                Is.EqualTo(TikFinityMessage.Kind.Invalid));
        }

        [Test]
        public void StreakableGift_InProgress_AndEnded()
        {
            const string running = "{\"event\":\"gift\",\"data\":{\"userId\":\"1\",\"uniqueId\":\"a\",\"giftId\":5655,\"giftName\":\"Rose\",\"diamondCount\":1,\"repeatCount\":7,\"repeatEnd\":false,\"giftType\":1}}";
            const string ended = "{\"event\":\"gift\",\"data\":{\"userId\":\"1\",\"uniqueId\":\"a\",\"giftId\":5655,\"giftName\":\"Rose\",\"diamondCount\":1,\"repeatCount\":9,\"repeatEnd\":true,\"giftType\":1}}";

            Assert.That(TikFinityMessage.Parse(running, out _, out GiftReceived first), Is.EqualTo(TikFinityMessage.Kind.Gift));
            TikFinityMessage.Parse(ended, out _, out GiftReceived last);

            Assert.That(first.GiftId, Is.EqualTo("5655"));
            Assert.That(first.GiftName, Is.EqualTo("Rose"));
            Assert.That(first.CoinsEach, Is.EqualTo(1));
            Assert.That(first.RepeatCount, Is.EqualTo(7));
            Assert.That(first.StreakEnded, Is.False);
            Assert.That(last.RepeatCount, Is.EqualTo(9));
            Assert.That(last.StreakEnded, Is.True);
        }

        [Test]
        public void GiftThatCannotStreak_IsAlwaysEnded()
        {
            const string raw = "{\"event\":\"gift\",\"data\":{\"userId\":\"1\",\"uniqueId\":\"a\",\"giftId\":\"lion\",\"giftName\":\"Lion\",\"diamondCount\":\"29999\",\"repeatCount\":1,\"repeatEnd\":0,\"giftType\":2}}";

            TikFinityMessage.Parse(raw, out _, out GiftReceived gift);

            Assert.That(gift.StreakEnded, Is.True);
            Assert.That(gift.CoinsEach, Is.EqualTo(29999), "Numbers sent as strings are accepted.");
        }

        [TestCase("{\"event\":\"like\",\"data\":{\"userId\":\"1\"}}")]
        [TestCase("{\"event\":\"roomUser\",\"data\":{\"viewerCount\":12}}")]
        [TestCase("{\"event\":\"chat\"}")]
        [TestCase("{\"hello\":1}")]
        public void OtherMessages_AreIgnored(string raw)
        {
            Assert.That(TikFinityMessage.Parse(raw, out _, out _), Is.EqualTo(TikFinityMessage.Kind.Ignored));
        }

        [TestCase("not json")]
        [TestCase("[1,2]")]
        public void Garbage_IsInvalid(string raw)
        {
            Assert.That(TikFinityMessage.Parse(raw, out _, out _), Is.EqualTo(TikFinityMessage.Kind.Invalid));
        }
    }

    /// <summary>Requirements §8: only the active Event Source reaches game logic.</summary>
    public class LiveEventSwitchTests
    {
        static readonly Viewer Ayse = new Viewer("u1", "ayse", "Ayşe");

        [Test]
        public void ForwardsOnlyTheActiveSource()
        {
            var simulator = new Simulator(seed: 1);
            var other = new Simulator(seed: 2);
            using var events = new LiveEventSwitch(simulator, other);
            var heard = new List<string>();
            events.ChatReceived += c => heard.Add(c.Text);
            events.GiftReceived += g => heard.Add("gift " + g.GiftName);

            simulator.SendChat(Ayse, "before");
            events.Activate(simulator);
            simulator.SendChat(Ayse, "one");
            other.SendChat(Ayse, "ignored");
            simulator.SendSingleGift(Ayse, SimulatedGift.Rose);
            events.Activate(other);
            simulator.SendChat(Ayse, "ignored too");
            other.SendChat(Ayse, "two");

            Assert.That(heard, Is.EqualTo(new[] { "one", "gift Gül", "two" }));
        }

        [Test]
        public void OnlyItsOwnSourcesCanBeActivated()
        {
            using var events = new LiveEventSwitch(new Simulator(seed: 1));

            Assert.Throws<ArgumentException>(() => events.Activate(new Simulator(seed: 2)));
        }

        [Test]
        public void Dispose_Unsubscribes()
        {
            var simulator = new Simulator(seed: 1);
            var events = new LiveEventSwitch(simulator);
            events.Activate(simulator);
            int heard = 0;
            events.ChatReceived += _ => heard++;

            events.Dispose();
            simulator.SendChat(Ayse, "katıl");

            Assert.That(heard, Is.Zero);
        }
    }
}
