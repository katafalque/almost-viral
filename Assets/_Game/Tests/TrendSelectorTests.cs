using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class TrendSelectorTests
    {
        private static TrendConfig Cfg() => TrendConfig.Default();

        private static TrendConfig CfgWithOverride(string topicId, double weight)
        {
            var cfg = TrendConfig.Default();
            cfg.Weights = new[] { new TrendWeightOverride(topicId, weight) };
            return cfg;
        }

        // Spec test 1: PickForCycle(12345, c, ids, cfg, null) twice for c in 0..49 -> identical;
        // and TrendForCycle(12345, 49, ...) equals the last element of an independently-run walk.
        [Test]
        public void TrendSelector_SameSeedAndCycle_ReturnsSameTopic()
        {
            var ids = new List<string> { "gaming", "fitness", "cooking" };
            TrendConfig cfg = Cfg();

            for (int c = 0; c <= 49; c++)
            {
                string a = TrendSelector.PickForCycle(12345, c, ids, cfg, null);
                string b = TrendSelector.PickForCycle(12345, c, ids, cfg, null);
                Assert.AreEqual(a, b, $"cycle {c} diverged across repeated calls.");
            }

            string viaTrendForCycle = TrendSelector.TrendForCycle(12345, 49, ids, cfg);

            string current = null;
            for (int c = 0; c <= 49; c++)
            {
                current = TrendSelector.PickForCycle(12345, c, ids, cfg, current);
            }

            Assert.AreEqual(current, viaTrendForCycle);
        }

        // Spec test 2: seeds 12345 vs 999 over 50 cycles produce non-identical sequences.
        [Test]
        public void TrendSelector_DifferentSeeds_ProduceDifferentSequences()
        {
            var ids = new List<string> { "gaming", "fitness", "cooking" };
            TrendConfig cfg = Cfg();

            var seqA = new List<string>();
            var seqB = new List<string>();
            string curA = null, curB = null;
            for (int c = 0; c <= 49; c++)
            {
                curA = TrendSelector.PickForCycle(12345, c, ids, cfg, curA);
                curB = TrendSelector.PickForCycle(999, c, ids, cfg, curB);
                seqA.Add(curA);
                seqB.Add(curB);
            }

            CollectionAssert.AreNotEqual(seqA, seqB);
        }

        // Spec test 3: walk cycles 0..499 with 3 uniform topics: seq[i] != seq[i-1] for all i,
        // and all three ids appear at least once.
        [Test]
        public void TrendSelector_NeverRepeatsImmediately_ThreeTopics()
        {
            var ids = new List<string> { "gaming", "fitness", "cooking" };
            TrendConfig cfg = Cfg();

            var seq = new List<string>();
            string current = null;
            for (int c = 0; c <= 499; c++)
            {
                current = TrendSelector.PickForCycle(12345, c, ids, cfg, current);
                seq.Add(current);
            }

            for (int i = 1; i < seq.Count; i++)
            {
                Assert.AreNotEqual(seq[i - 1], seq[i], $"cycle {i} repeated the previous trend.");
            }

            CollectionAssert.Contains(seq, "gaming");
            CollectionAssert.Contains(seq, "fitness");
            CollectionAssert.Contains(seq, "cooking");
        }

        // Spec test 4: 2 topics, cycles 0..99: seq[i] != seq[i-1] AND seq[i] == seq[i-2].
        // Exact, RNG-independent.
        [Test]
        public void TrendSelector_TwoTopics_StrictlyAlternates()
        {
            var ids = new List<string> { "gaming", "fitness" };
            TrendConfig cfg = Cfg();

            var seq = new List<string>();
            string current = null;
            for (int c = 0; c <= 99; c++)
            {
                current = TrendSelector.PickForCycle(12345, c, ids, cfg, current);
                seq.Add(current);
            }

            for (int i = 1; i < seq.Count; i++)
            {
                Assert.AreNotEqual(seq[i - 1], seq[i], $"cycle {i} failed to alternate.");
            }
            for (int i = 2; i < seq.Count; i++)
            {
                Assert.AreEqual(seq[i - 2], seq[i], $"cycle {i} did not match cycle {i - 2}.");
            }
        }

        // Spec test 5: 1 topic, cycles 0..99 all "gaming", no exception (the §1.7
        // exclusion-dropped rule). Exact.
        [Test]
        public void TrendSelector_SingleTopic_AlwaysThatTopic()
        {
            var ids = new List<string> { "gaming" };
            TrendConfig cfg = Cfg();

            string current = null;
            for (int c = 0; c <= 99; c++)
            {
                current = TrendSelector.PickForCycle(12345, c, ids, cfg, current);
                Assert.AreEqual("gaming", current);
            }
        }

        // Spec test 6: empty catalog -> TrendForCycle null; TrendService.CurrentTopicId null;
        // IsTrending("gaming") == false; MultiplierFor("gaming") == 1.0; no throw.
        [Test]
        public void TrendSelector_EmptyCatalog_ReturnsNullAndIsInert()
        {
            var ids = new List<string>();
            TrendConfig cfg = Cfg();

            Assert.IsNull(TrendSelector.TrendForCycle(12345, 0, ids, cfg));
            Assert.IsNull(TrendSelector.PickForCycle(12345, 0, ids, cfg, null));

            var clock = new GameClock(5.0, 8);
            var service = new TrendService(12345, clock, ids, cfg);

            Assert.IsNull(service.CurrentTopicId);
            Assert.IsFalse(service.IsTrending("gaming"));
            Assert.AreEqual(1.0, service.MultiplierFor("gaming"));

            Assert.DoesNotThrow(() => clock.Advance(200.0));
        }

        // Spec test 7: override gaming=100.0, default 1.0, cycles 0..399: gaming count in
        // [170, 200] (theoretical stationary ~199, capped at 200 by the no-repeat rule),
        // gaming never appears twice consecutively, both fitness and cooking appear >= 1.
        [Test]
        public void TrendSelector_WeightsBiasSelection()
        {
            var ids = new List<string> { "gaming", "fitness", "cooking" };
            TrendConfig cfg = CfgWithOverride("gaming", 100.0);

            var seq = new List<string>();
            string current = null;
            for (int c = 0; c <= 399; c++)
            {
                current = TrendSelector.PickForCycle(12345, c, ids, cfg, current);
                seq.Add(current);
            }

            int gamingCount = seq.FindAll(id => id == "gaming").Count;
            Assert.GreaterOrEqual(gamingCount, 170);
            Assert.LessOrEqual(gamingCount, 200);

            for (int i = 1; i < seq.Count; i++)
            {
                if (seq[i] == "gaming") Assert.AreNotEqual("gaming", seq[i - 1], $"gaming repeated at cycle {i}.");
            }

            CollectionAssert.Contains(seq, "fitness");
            CollectionAssert.Contains(seq, "cooking");
        }
    }
}
