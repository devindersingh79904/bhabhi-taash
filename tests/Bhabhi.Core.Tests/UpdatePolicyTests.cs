using Bhabhi.Core.Updates;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    public sealed class UpdatePolicyTests
    {
        private const int Today = 20000;

        private sealed class Store : IStoreUpdate
        {
            public StoreState State { get; set; }
            public int Priority { get; set; }
            public int Version { get; set; } = 120;
            public void Check() { }
            public void Start(bool required) { }
            public void Install() { }
        }

        [TestCase(0, UpdatePrompt.None)]
        [TestCase(1, UpdatePrompt.None)]
        [TestCase(2, UpdatePrompt.Offer)]
        [TestCase(3, UpdatePrompt.Offer)]
        [TestCase(4, UpdatePrompt.Require)]
        [TestCase(5, UpdatePrompt.Require)]
        public void PriorityDecidesHowAnUpdateIsAsked(int priority, UpdatePrompt expected) =>
            Assert.That(UpdatePolicy.Decide(new Store { State = StoreState.Available, Priority = priority }, 0, 0, Today), Is.EqualTo(expected));

        [TestCase(StoreState.None, UpdatePrompt.None)]
        [TestCase(StoreState.Downloading, UpdatePrompt.None)]
        [TestCase(StoreState.Declined, UpdatePrompt.None)]
        [TestCase(StoreState.Ready, UpdatePrompt.Restart)]
        [TestCase(StoreState.Interrupted, UpdatePrompt.Require)]
        public void EveryOtherStateHasOneAnswer(StoreState state, UpdatePrompt expected) =>
            Assert.That(UpdatePolicy.Decide(new Store { State = state, Priority = 5 }, 0, 0, Today), Is.EqualTo(expected));

        [TestCase(120, 0, UpdatePrompt.None)]
        [TestCase(120, 6, UpdatePrompt.None)]
        [TestCase(120, 7, UpdatePrompt.Offer)]
        [TestCase(120, -1, UpdatePrompt.Offer)]
        [TestCase(119, 0, UpdatePrompt.Offer)]
        public void LaterIsRespectedForAWeekPerVersion(int postponed, int daysAgo, UpdatePrompt expected) =>
            Assert.That(UpdatePolicy.Decide(new Store { State = StoreState.Available, Priority = 3 }, postponed, Today - daysAgo, Today), Is.EqualTo(expected));

        [Test]
        public void ARequiredUpdateCannotBePostponed() =>
            Assert.That(UpdatePolicy.Decide(new Store { State = StoreState.Available, Priority = 4 }, 120, Today, Today), Is.EqualTo(UpdatePrompt.Require));
    }
}
