using System.Collections.Generic;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Authored per-animation frame list + timings (SPEC-pixel-pivot-phase4 §4.2/§4.3). Consumed
    /// by <c>Game.Presentation.Character.Flipbook</c> at runtime (frame durations, loop mode) and
    /// by <c>RoomDioramaView</c> for FX triggers.
    /// </summary>
    [CreateAssetMenu(menuName = "Influence/Character Anim", fileName = "Anim")]
    public sealed class CharacterAnimSO : ScriptableObject
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private int[] _frameDurationsMs;
        [SerializeField] private LoopMode _loopMode;
        [SerializeField] private int _loopDelayMs;
        [SerializeField] private int _fxTriggerFrame = -1;
        [SerializeField] private FxKind _fxKind = FxKind.None;

        private float[] _cachedFrameDurationsSeconds;

        public IReadOnlyList<Sprite> Frames => _frames;
        public IReadOnlyList<int> FrameDurationsMs => _frameDurationsMs;
        public LoopMode LoopMode => _loopMode;
        public int LoopDelayMs => _loopDelayMs;
        public int FxTriggerFrame => _fxTriggerFrame;
        public FxKind FxKind => _fxKind;

        /// <summary>Derived, cached: FrameDurationsMs converted to seconds for Flipbook.</summary>
        public float[] FrameDurationsSeconds
        {
            get
            {
                if (_cachedFrameDurationsSeconds == null ||
                    _frameDurationsMs == null ||
                    _cachedFrameDurationsSeconds.Length != _frameDurationsMs.Length)
                {
                    int count = _frameDurationsMs?.Length ?? 0;
                    _cachedFrameDurationsSeconds = new float[count];
                    for (int i = 0; i < count; i++)
                    {
                        _cachedFrameDurationsSeconds[i] = _frameDurationsMs[i] / 1000f;
                    }
                }
                return _cachedFrameDurationsSeconds;
            }
        }
    }
}
