using MarbleRush.Features.Players;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §2: the Join Command matching table.</summary>
    public class JoinCommandTests
    {
        [TestCase("katıl")]
        [TestCase("Katıl")]
        [TestCase("KATIL")]
        [TestCase("katil")]
        [TestCase("KATİL")]
        [TestCase("!katıl")]
        [TestCase("!Katıl")] // Named in the MVP acceptance criteria.
        [TestCase("!KATIL")]
        [TestCase("  katıl  ")]
        [TestCase("\tkatıl\n")]
        [TestCase("KATİL")] // "İ" typed as "I" + combining dot above.
        public void Joins(string message)
        {
            Assert.That(JoinCommand.Matches(message), Is.True);
        }

        [TestCase("katıl hadi")]
        [TestCase("katil kim?")]
        [TestCase("katıll")]
        [TestCase("kat ıl")]
        [TestCase("! katıl")]
        [TestCase("!!katıl")]
        [TestCase("katıl!")]
        [TestCase("join")]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void DoesNotJoin(string message)
        {
            Assert.That(JoinCommand.Matches(message), Is.False);
        }
    }
}
