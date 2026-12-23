using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-events.md §10 tests 9-18 (service & pacing, all four archetypes).
    // SPEC-economy-time.md §11.4: MakeRig lost energyStart/maxEnergy; EventService's
    // ctor lost its EnergyService param. …_AppliesFollowersAndEnergy ->
    // …_AppliesFollowers; …_ClampsFollowersAndEnergy -> …_ClampsFollowers (shrinks from
    // 3 scenarios to 1 -- the surviving W-E7 follower clamp). Subject remains the
    // event service.
    public class EventServiceTests
    {
        private static EventChoiceDef Choice(string label, int followers, int boost, string result = "result") =>
            new EventChoiceDef(label, result, new EventEffects(followers, boost));

        private static EventDef CommentDef(string id = "evt_comment") => new EventDef(
            id, EventKind.Comment, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef>
            {
                Choice("A", 40, 0),
                Choice("B", 0, 0),
                Choice("Skip", 0, 0),
            }, 2);

        private static EventDef CollabDef(string id = "evt_collab") => new EventDef(
            id, EventKind.Collab, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef>
            {
                Choice("Accept", 150, 0),
                Choice("Decline", 0, 0),
            }, 1);

        private static EventDef ViralDef(string id = "evt_viral") => new EventDef(
            id, EventKind.Viral, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef> { Choice("Whoa!", 80, 30) }, 0);

        private static EventDef HaterDef(string id = "evt_hater") => new EventDef(
            id, EventKind.Hater, 1f, EventTriggerMask.Any, 0, 0, "from", "body",
            new List<EventChoiceDef>
            {
                Choice("Snark", 10, -15),
                Choice("Ignore", 0, 0),
            }, 1);

        private static (GameState state, GameClock clock, EventService svc) MakeRig(
            IEnumerable<EventDef> defs, double publishChance = 1.0, double dayChance = 1.0, int cooldown = 24,
            int followers = 200, int seed = 1)
        {
            var state = new GameState { Seed = seed, Followers = followers };
            var clock = new GameClock(5.0, 8);
            var catalog = new EventCatalog(defs);
            var cfg = new EventConfig { PublishTriggerChance = publishChance, DayTriggerChance = dayChance, MinTicksBetweenEvents = cooldown, EventHistoryLength = 6 };
            var svc = new EventService(state, catalog, cfg, clock);
            return (state, clock, svc);
        }

        [Test]
        public void EventService_PublishTrigger_FiresAtMostOncePerPost()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CommentDef() }, cooldown: 0);

            int raisedCount = 0;
            svc.EventRaised += _ => raisedCount++;

            for (int i = 0; i < 5; i++)
            {
                svc.OnPostPublished(i);
                svc.Resolve(0);
            }
            Assert.AreEqual(5, raisedCount);

            raisedCount = 0;
            for (int i = 5; i < 10; i++) svc.OnPostPublished(i); // never resolved -> slot stays occupied after first
            Assert.AreEqual(1, raisedCount);
        }

        [Test]
        public void EventService_NoRollWhilePending()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CommentDef() });

            int raisedCount = 0;
            svc.EventRaised += _ => raisedCount++;

            svc.OnPostPublished(0);
            Assert.AreEqual(1, raisedCount);
            string pendingBefore = state.PendingEventId;

            for (int d = 0; d < 10; d++) clock.AdvanceTicks(8);

            Assert.AreEqual(1, raisedCount);
            Assert.AreEqual(pendingBefore, state.PendingEventId);
        }

        [Test]
        public void EventService_CooldownBlocksNextEvent_AndIsStampedAtResolve()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CommentDef() }, cooldown: 24);

            svc.OnPostPublished(0);
            Assert.AreEqual(GameState.EventTickNever, state.LastEventTick);

            svc.Resolve(0);
            int t = clock.TotalTicks;
            Assert.AreEqual(t, state.LastEventTick);

            clock.AdvanceTicks(8); // T+8
            int raised = 0;
            svc.EventRaised += _ => raised++;
            svc.OnPostPublished(1);
            Assert.AreEqual(0, raised);

            clock.AdvanceTicks(24 - 8); // now at T+24
            svc.OnPostPublished(2);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void EventService_RecentEventIds_ExcludeAndTrim()
        {
            var defs = new List<EventDef>();
            for (int i = 0; i < 8; i++) defs.Add(CommentDef($"evt_{i}"));

            (GameState state, GameClock clock, EventService svc) = MakeRig(defs, cooldown: 0);

            for (int i = 0; i < 8; i++)
            {
                svc.OnPostPublished(i);
                Assert.IsTrue(state.PendingEventId.StartsWith("evt_"));
                foreach (string recent in state.RecentEventIds)
                {
                    Assert.AreNotEqual(state.PendingEventId, recent, "a recent id was re-eligible while still in the ring.");
                }
                svc.Resolve(0);
            }

            Assert.AreEqual(6, state.RecentEventIds.Count);
        }

        [Test]
        public void EventService_CommentReply_AppliesFollowers()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CommentDef() }, followers: 200);

            EventDef raisedDef = null;
            int resolvedIdx = -1;
            EventEffects resolvedEffects = default;
            (int newTotal, int delta) followersEvt = default;
            svc.EventRaised += d => raisedDef = d;
            svc.EventResolved += (d, i, e) => { resolvedIdx = i; resolvedEffects = e; };
            svc.FollowersChanged += (nt, d) => followersEvt = (nt, d);

            svc.OnPostPublished(0);
            Assert.IsNotNull(raisedDef);
            svc.Resolve(0);

            Assert.AreEqual(240, state.Followers);
            Assert.AreEqual((240, 40), followersEvt);
            Assert.AreEqual(0, resolvedIdx);
            Assert.AreEqual(40, resolvedEffects.FollowersDelta);
            Assert.AreEqual(0, resolvedEffects.NextPostReachBonusPercent);
            Assert.AreEqual("", state.PendingEventId);
        }

        [Test]
        public void EventService_Collab_AcceptAppliesCost_DeclineIsSilent()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CollabDef() }, followers: 200, cooldown: 0);

            svc.OnPostPublished(0);
            svc.Resolve(0); // Accept
            Assert.AreEqual(350, state.Followers);

            bool followersFired = false;
            svc.FollowersChanged += (_, __) => followersFired = true;
            EventEffects declineEffects = default;
            bool resolvedFired = false;
            svc.EventResolved += (d, i, e) => { declineEffects = e; resolvedFired = true; };

            svc.OnPostPublished(1);
            svc.Resolve(1); // Decline

            Assert.IsFalse(followersFired);
            Assert.IsTrue(resolvedFired);
            Assert.IsTrue(declineEffects.IsNeutral);
        }

        [Test]
        public void EventService_ViralMoment_SingleChoice_AppliesBoost_AndSkipEqualsResolve()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { ViralDef() }, cooldown: 0);

            double? modifierRaised = null;
            svc.NextPostModifierChanged += m => modifierRaised = m;

            svc.OnPostPublished(0);
            svc.Resolve(0);

            Assert.AreEqual(30, state.NextPostReachBonusPercent);
            Assert.AreEqual(1.30, svc.NextPostReachMultiplier, 1e-9);
            Assert.AreEqual(1.30, modifierRaised.Value, 1e-9);

            // Fresh instance, Skip() on a one-choice event resolves to choice 0 (identical state).
            (GameState state2, GameClock clock2, EventService svc2) = MakeRig(new[] { ViralDef() }, cooldown: 0);
            svc2.OnPostPublished(0);
            svc2.Skip();
            Assert.AreEqual(30, state2.NextPostReachBonusPercent);
            Assert.AreEqual(200 + 80, state2.Followers);
            Assert.AreEqual(state.Followers, state2.Followers);
            Assert.AreEqual(state.NextPostReachBonusPercent, state2.NextPostReachBonusPercent);
        }

        [Test]
        public void EventService_Hater_SnarkAppliesPenalty_IgnoreIsNeutral()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { HaterDef() }, cooldown: 0);

            svc.OnPostPublished(0);
            svc.Resolve(0); // Snark
            Assert.AreEqual(-15, state.NextPostReachBonusPercent);
            Assert.AreEqual(0.85, svc.NextPostReachMultiplier, 1e-9);

            (GameState state2, GameClock clock2, EventService svc2) = MakeRig(new[] { HaterDef() }, cooldown: 0);
            bool modifierFired = false;
            svc2.NextPostModifierChanged += _ => modifierFired = true;
            svc2.OnPostPublished(0);
            svc2.Resolve(1); // Ignore
            Assert.AreEqual(1.0, svc2.NextPostReachMultiplier, 1e-9);
            Assert.IsFalse(modifierFired);
        }

        [Test]
        public void EventService_ClampsFollowers()
        {
            // W-E7: Followers 30, -50 -> Followers=0, FollowersChanged(0, -30).
            var defE7 = new EventDef("evt_e7", EventKind.Comment, 1f, EventTriggerMask.Any, 0, 0, "f", "b",
                new List<EventChoiceDef> { Choice("A", -50, 0), Choice("Skip", 0, 0) }, 1);
            (GameState s7, GameClock c7, EventService v7) = MakeRig(new[] { defE7 }, followers: 30, cooldown: 0);
            (int nt, int d) followersEvt7 = default;
            v7.FollowersChanged += (nt, d) => followersEvt7 = (nt, d);
            EventEffects applied7 = default;
            v7.EventResolved += (d, i, e) => applied7 = e;
            v7.OnPostPublished(0);
            v7.Resolve(0);
            Assert.AreEqual(0, s7.Followers);
            Assert.AreEqual((0, -30), followersEvt7);
            Assert.AreEqual(-30, applied7.FollowersDelta);
        }

        [Test]
        public void EventService_ResolveOutOfRangeIndex_FallsBackToSkipChoice()
        {
            (GameState state, GameClock clock, EventService svc) = MakeRig(new[] { CommentDef() }, cooldown: 0);

            svc.OnPostPublished(0);
            EventEffects appliedA = default;
            int idxA = -99;
            svc.EventResolved += (d, i, e) => { appliedA = e; idxA = i; };
            svc.Resolve(-1);
            Assert.AreEqual(2, idxA); // CommentDef's skip index
            Assert.AreEqual("", state.PendingEventId);

            svc.OnPostPublished(1);
            EventEffects appliedB = default;
            int idxB = -99;
            svc.EventResolved += (d, i, e) => { appliedB = e; idxB = i; };
            svc.Resolve(99);
            Assert.AreEqual(2, idxB);
            Assert.AreEqual("", state.PendingEventId);
        }
    }
}
