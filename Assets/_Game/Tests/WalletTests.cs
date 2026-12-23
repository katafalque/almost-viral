using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-money-gear.md §9 test 9.
    public class WalletTests
    {
        // Spec test 9: Credit raises CashChanged with the correct delta exactly once;
        // Credit(0) is a silent no-op.
        [Test]
        public void Wallet_Credit_RaisesEventWithDelta_AndZeroIsSilent()
        {
            var state = new GameState { Cash = 60 };
            var wallet = new Wallet(state);

            var events = new List<(long newTotal, long delta)>();
            wallet.CashChanged += (newTotal, delta) => events.Add((newTotal, delta));

            wallet.Credit(18);

            Assert.AreEqual(1, events.Count);
            Assert.AreEqual((78L, 18L), events[0]);
            Assert.AreEqual(78, wallet.Cash);

            wallet.Credit(0);

            Assert.AreEqual(1, events.Count, "Credit(0) must not raise CashChanged.");
        }
    }
}
