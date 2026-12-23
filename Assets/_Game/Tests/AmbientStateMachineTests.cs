using System.Collections.Generic;
using Game.Presentation.Character;
using Game.Presentation.Views;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-pixel-pivot-phase4 §7 AmbientStateMachineTests (tests 8-16).
    public class AmbientStateMachineTests
    {
        private sealed class StubRandom : IAmbientRandom
        {
            public float FloatValue;
            public int IntValue;
            public float NextFloat() => FloatValue;
            public int NextInt(int maxExclusive) => IntValue;
        }

        private static readonly float[] Waypoints = { 72f, 112f, 152f };
        private const float Tol = 0.01f;

        [Test]
        public void SetScreen_TopicSelect_TransitionsToThinkingOnce()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            var events = new List<(AmbientState from, AmbientState to)>();
            machine.StateChanged += (from, to) => events.Add((from, to));

            machine.SetScreen(ScreenKind.TopicSelect);

            Assert.AreEqual(AmbientState.Thinking, machine.Current);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(AmbientState.Idle, events[0].from);
            Assert.AreEqual(AmbientState.Thinking, events[0].to);
        }

        [Test]
        public void SetScreen_Creating_TransitionsToSelfie()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            machine.SetScreen(ScreenKind.Creating);
            Assert.AreEqual(AmbientState.Selfie, machine.Current);
        }

        [Test]
        public void SetScreen_ScorePreview_TransitionsToIdle()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            machine.SetScreen(ScreenKind.ScorePreview);
            Assert.AreEqual(AmbientState.Idle, machine.Current);
        }

        [Test]
        public void SetScreen_HomeAtNight_SleepsThenWakesToIdle()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);

            machine.SetScreen(ScreenKind.Home);
            machine.SetNight(true);
            Assert.AreEqual(AmbientState.Sleeping, machine.Current);

            machine.SetNight(false);
            Assert.AreEqual(AmbientState.Idle, machine.Current);
        }

        [Test]
        public void SetNight_GatedToHome_CreatingStaysSelfie()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);

            machine.SetScreen(ScreenKind.Creating);
            machine.SetNight(true);

            Assert.AreEqual(AmbientState.Selfie, machine.Current);
        }

        [Test]
        public void Home_IdleDwellExpires_TransitionsToWalkWithDifferentWaypoint()
        {
            var rng = new StubRandom { FloatValue = 0f, IntValue = 0 }; // dwell = 6.0s
            var machine = new AmbientStateMachine(rng, Waypoints);

            machine.SetScreen(ScreenKind.Home);
            int startWaypoint = machine.WaypointIndex;

            machine.Tick(5.9f);
            Assert.AreEqual(AmbientState.Idle, machine.Current);

            machine.Tick(0.2f);
            Assert.AreEqual(AmbientState.Walk, machine.Current);

            // Walk to arrival and confirm it lands on a waypoint different from the one it left
            // ("pick T != W" - §3.3). WaypointIndex only updates on arrival (test 14), so drive
            // the walk to completion to observe it.
            for (int i = 0; i < 200 && machine.Current == AmbientState.Walk; i++) machine.Tick(0.1f);

            Assert.AreEqual(AmbientState.Idle, machine.Current);
            Assert.AreNotEqual(startWaypoint, machine.WaypointIndex);
        }

        [Test]
        public void Walk_FromWaypoint1To0_MovesLeftThenArrivesExactly()
        {
            var rng = new StubRandom { FloatValue = 0f, IntValue = 0 }; // dwell 6.0s, target index 0 (cx 72)
            var machine = new AmbientStateMachine(rng, Waypoints);

            machine.SetScreen(ScreenKind.Home); // Idle at waypoint 1, cx 112
            machine.Tick(6.0f); // dwell expires -> BeginWalk (no movement this tick)
            Assert.AreEqual(AmbientState.Walk, machine.Current);

            machine.Tick(0.4f); // 90 px/s * 0.4s = 36px left: 112 - 36 = 76
            Assert.AreEqual(76.0f, machine.CharacterCentreX, Tol);
            Assert.AreEqual(-1, machine.FacingSign);

            machine.Tick(0.1f); // 9px more would overshoot -> snap to target
            Assert.AreEqual(AmbientState.Idle, machine.Current);
            Assert.AreEqual(72.0f, machine.CharacterCentreX, Tol);
            Assert.AreEqual(0, machine.WaypointIndex);
        }

        [Test]
        public void Walk_Rightwards_SetsPositiveFacingSign()
        {
            var rng = new StubRandom { FloatValue = 0f, IntValue = 1 }; // candidates[0,2][1] = 2 (cx 152)
            var machine = new AmbientStateMachine(rng, Waypoints);

            machine.SetScreen(ScreenKind.Home); // Idle at waypoint 1, cx 112
            machine.Tick(6.0f); // dwell expires -> BeginWalk toward waypoint 2 (152 > 112)

            Assert.AreEqual(AmbientState.Walk, machine.Current);
            Assert.AreEqual(1, machine.FacingSign);
        }

        // SPEC-energy.md §9 test 11.
        [Test]
        public void AmbientStateMachine_BeginSleepSequence_WalksThenSleeps()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);
            int reachedBedCount = 0;
            machine.ReachedBed += () => reachedBedCount++;

            machine.BeginSleepSequence();

            Assert.AreEqual(AmbientState.Walk, machine.Current);
            Assert.AreEqual(-1, machine.FacingSign);

            for (int i = 0; i < 200 && machine.Current == AmbientState.Walk; i++) machine.Tick(0.1f);

            Assert.AreEqual(1, reachedBedCount);
            Assert.AreEqual(AmbientState.Sleeping, machine.Current);
            Assert.AreEqual(0, machine.WaypointIndex);

            machine.SetScreen(ScreenKind.Home);

            Assert.AreEqual(AmbientState.Idle, machine.Current);
            Assert.AreEqual(72.0f, machine.CharacterCentreX, Tol);
        }

        [Test]
        public void ForceState_Sitting_ThenSetScreenHome_ReturnsToIdle()
        {
            var machine = new AmbientStateMachine(new StubRandom(), Waypoints);

            machine.ForceState(AmbientState.Sitting);
            Assert.AreEqual(AmbientState.Sitting, machine.Current);

            machine.SetScreen(ScreenKind.Home);
            Assert.AreEqual(AmbientState.Idle, machine.Current);
        }
    }
}
