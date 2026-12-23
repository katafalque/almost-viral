using Game.Presentation.Room;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-room-v2.md §9.1 RoomWaypointTests (tests 28-29) — over RoomLayoutSO's
    // authored waypoint array, mirrored here as test constants (§6 table).
    public class RoomWaypointTests
    {
        /// <summary>Mirror of RoomLayout.asset's _waypointsNativeX — bed, mid_left,
        /// stage, desk. Index 0 is load-bearing (AmbientStateMachine.BeginSleepSequence
        /// walks to index 0 = bed).</summary>
        private static readonly float[] Waypoints = { 118f, 210f, 285f, 470f };

        /// <summary>Character half-width: 74 px body span / 2 = 37.</summary>
        private const float CharHalfWidth = 37f;

        [Test]
        public void Waypoints_AreAscendingAndInsideCanvas()
        {
            for (int i = 0; i < Waypoints.Length; i++)
            {
                Assert.GreaterOrEqual(Waypoints[i], 37f, $"waypoint {i} below canvas-min 37");
                Assert.LessOrEqual(Waypoints[i], 608f, $"waypoint {i} above canvas-max 608");
                if (i > 0) Assert.Greater(Waypoints[i], Waypoints[i - 1], $"waypoint {i} not strictly ascending");
            }
        }

        [Test]
        public void EveryWaypoint_FramesCharacterFully()
        {
            foreach (float wp in Waypoints)
            {
                float cam = RoomCameraMath.Snap(wp);
                float viewLeft = cam;
                float viewRight = cam + RoomV2Metrics.ViewportW;
                Assert.GreaterOrEqual(wp - CharHalfWidth, viewLeft,
                    $"waypoint {wp}: left body edge clipped (view {viewLeft}..{viewRight})");
                Assert.LessOrEqual(wp + CharHalfWidth, viewRight,
                    $"waypoint {wp}: right body edge clipped (view {viewLeft}..{viewRight})");
            }
        }
    }
}
