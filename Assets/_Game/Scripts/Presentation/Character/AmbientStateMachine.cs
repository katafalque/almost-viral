using System;
using System.Collections.Generic;
using Game.Presentation.Views;

namespace Game.Presentation.Character
{
    /// <summary>
    /// Single ambient-pose machine for the creator character (SPEC-pixel-pivot-phase4 §3): enum
    /// + explicit transition table per <c>state-machine-architect</c>, not a per-state class —
    /// five mutually-exclusive ambient poses don't earn the class-explosion pattern.
    /// NO UnityEngine references (spec requirement): <see cref="RoomDioramaView"/> (UI Toolkit)
    /// subscribes to <see cref="StateChanged"/> and reads <see cref="CharacterCentreX"/> /
    /// <see cref="FacingSign"/> each frame to drive the actual visuals.
    ///
    /// §3.2 priority table (re-evaluated on every SetScreen/SetNight):
    ///   1. Home &amp;&amp; IsNight        -&gt; Sleeping
    ///   2. TopicSelect             -&gt; Thinking
    ///   3. Creating                -&gt; Selfie
    ///   4. ScorePreview            -&gt; Idle
    ///   5. Home (not night)        -&gt; Idle, with scheduled Walk excursions (§3.3)
    /// Sitting is reachable only via <see cref="ForceState"/>.
    /// </summary>
    public sealed class AmbientStateMachine
    {
        private const float IdleDwellMinSeconds = 6.0f;
        private const float IdleDwellMaxSeconds = 12.0f;
        private const float WalkSpeedRoomPxPerSecond = 90f;
        private const float ArrivalToleranceRoomPx = 0.5f;

        private readonly IAmbientRandom _rng;
        private readonly IReadOnlyList<float> _waypoints;

        private AmbientState _current = AmbientState.Idle;
        private ScreenKind _screen = ScreenKind.Home;
        private bool _isNight;
        private bool _isHomeContext;

        private int _waypointIndex;
        private int _walkTargetIndex;
        private float _characterCentreX;
        private int _facingSign = -1;
        private float _dwellRemainingSeconds;
        private bool _sleepRequested;

        public AmbientStateMachine(IAmbientRandom rng, IReadOnlyList<float> waypointCentreX)
        {
            _rng = rng;
            _waypoints = waypointCentreX;

            _waypointIndex = _waypoints.Count > 1 ? 1 : 0;
            _characterCentreX = _waypoints.Count > 0 ? _waypoints[_waypointIndex] : 0f;
        }

        public AmbientState Current => _current;
        public int WaypointIndex => _waypointIndex;

        /// <summary>Room-grid px, live during Walk.</summary>
        public float CharacterCentreX => _characterCentreX;

        /// <summary>-1 left (default), +1 right.</summary>
        public int FacingSign => _facingSign;

        public event Action<AmbientState, AmbientState> StateChanged;

        /// <summary>SPEC-energy.md §4.3: fired once, from <see cref="Arrive"/>, when a
        /// sleep-requested walk reaches the bed waypoint (index 0).</summary>
        public event Action ReachedBed;

        /// <summary>
        /// SPEC-energy.md §4.3: routes the character to the bed waypoint (index 0, x =
        /// 72f, the leftmost) and begins walking. Sets <c>_isHomeContext</c> so the
        /// existing <see cref="Tick"/> continues to drive <see cref="AdvanceWalk"/>
        /// exactly like an ambient walk — <see cref="Arrive"/> is the only place that
        /// branches on <c>_sleepRequested</c> to sleep instead of re-entering idle.
        /// </summary>
        public void BeginSleepSequence()
        {
            _sleepRequested = true;
            _walkTargetIndex = 0;
            _facingSign = _waypoints[0] > _characterCentreX ? 1 : -1;
            _isHomeContext = true;
            SetCurrent(AmbientState.Walk);
        }

        public void SetScreen(ScreenKind screen)
        {
            if (_screen == screen)
            {
                ReevaluateContext();
                return;
            }
            _screen = screen;
            ReevaluateContext();
        }

        public void SetNight(bool isNight)
        {
            if (_isNight == isNight) return;
            _isNight = isNight;
            ReevaluateContext();
        }

        public void Tick(float deltaSeconds)
        {
            if (!_isHomeContext) return;

            if (_current == AmbientState.Idle)
            {
                _dwellRemainingSeconds -= deltaSeconds;
                if (_dwellRemainingSeconds <= 0f)
                {
                    BeginWalk();
                }
            }
            else if (_current == AmbientState.Walk)
            {
                AdvanceWalk(deltaSeconds);
            }
        }

        /// <summary>Debug / reserved for a future "work at desk" beat. Bypasses the transition
        /// table entirely; the next SetScreen call re-derives the normal state.</summary>
        public void ForceState(AmbientState state)
        {
            _isHomeContext = false;
            SetCurrent(state);
        }

        private void ReevaluateContext()
        {
            bool wasHomeContext = _isHomeContext;

            if (_screen == ScreenKind.Home && _isNight)
            {
                _isHomeContext = false;
                SetCurrent(AmbientState.Sleeping);
            }
            else if (_screen == ScreenKind.TopicSelect || _screen == ScreenKind.Concept)
            {
                // SPEC-content-creation.md §10: Concept replaces TopicSelect as the
                // Create entry -- same THINKING pose (picking topic+format is a
                // decision, not an action).
                _isHomeContext = false;
                SetCurrent(AmbientState.Thinking);
            }
            else if (_screen == ScreenKind.Creating || _screen == ScreenKind.Production || _screen == ScreenKind.Polish)
            {
                // SPEC-content-creation.md §10: Production ("the character plays the
                // creating animations") and Polish (still finishing the post) both
                // reuse the SELFIE pose Creating already established.
                _isHomeContext = false;
                SetCurrent(AmbientState.Selfie);
            }
            else if (_screen == ScreenKind.ScorePreview)
            {
                _isHomeContext = false;
                SetCurrent(AmbientState.Idle);
            }
            else // Home, not night
            {
                _isHomeContext = true;
                if (!wasHomeContext)
                {
                    EnterHomeIdle();
                }
            }
        }

        private void EnterHomeIdle()
        {
            SetCurrent(AmbientState.Idle);
            _characterCentreX = _waypoints[_waypointIndex];
            _dwellRemainingSeconds = IdleDwellMinSeconds + (IdleDwellMaxSeconds - IdleDwellMinSeconds) * _rng.NextFloat();
        }

        private void BeginWalk()
        {
            var candidates = new List<int>(_waypoints.Count - 1);
            for (int i = 0; i < _waypoints.Count; i++)
            {
                if (i != _waypointIndex) candidates.Add(i);
            }

            _walkTargetIndex = candidates[_rng.NextInt(candidates.Count)];
            _facingSign = _waypoints[_walkTargetIndex] > _characterCentreX ? 1 : -1;
            SetCurrent(AmbientState.Walk);
        }

        private void AdvanceWalk(float deltaSeconds)
        {
            float targetX = _waypoints[_walkTargetIndex];
            float distance = WalkSpeedRoomPxPerSecond * deltaSeconds;

            if (_facingSign > 0)
            {
                float next = _characterCentreX + distance;
                if (next >= targetX - ArrivalToleranceRoomPx)
                {
                    Arrive();
                    return;
                }
                _characterCentreX = next;
            }
            else
            {
                float next = _characterCentreX - distance;
                if (next <= targetX + ArrivalToleranceRoomPx)
                {
                    Arrive();
                    return;
                }
                _characterCentreX = next;
            }
        }

        private void Arrive()
        {
            _waypointIndex = _walkTargetIndex;

            if (_sleepRequested)
            {
                _sleepRequested = false;
                _isHomeContext = false;
                SetCurrent(AmbientState.Sleeping);
                ReachedBed?.Invoke();
            }
            else
            {
                EnterHomeIdle();
            }
        }

        private void SetCurrent(AmbientState next)
        {
            if (_current == next) return;
            AmbientState prev = _current;
            _current = next;
            StateChanged?.Invoke(prev, next);
        }
    }
}
