using System;
using Game.Presentation.Flow;
using Game.Presentation.Pooling;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Title screen view (SPEC-title-screen.md §3, §4, §7). Owns the
    /// <see cref="TitleMenuModel"/> (Continue/New-Game/confirm-dialog logic), the
    /// settings overlay stub (sound PlayerPrefs toggle + version label), and all three
    /// ambient motion effects (§4 M1-M3), ticked by <see cref="UIRootController"/> only
    /// while the flow machine is on <see cref="ScreenKind.Title"/>. All UQuery calls
    /// happen once, here, in the constructor.
    /// </summary>
    public sealed class TitleScreenView
    {
        private const string SoundPrefKey = "av.settings.sound_on";
        private const int SoundOnDefault = 1;

        /// <summary>SPEC §4 M2: index into the shared heart-burst flipbook frames for the
        /// single frame that reads as a complete heart at rest (visually verified against
        /// fx_heart_burst_01/02/03 — index 1 == _02).</summary>
        private const int RestingHeartFrameIndex = 1;

        private readonly VisualElement _root;
        private readonly VisualElement _titleKeyart;
        private readonly VisualElement _titleWordmark;
        private readonly VisualElement _titleFxLayer;

        private readonly Button _continueButton;
        private readonly Button _newGameButton;
        private readonly Button _settingsButton;

        private readonly VisualElement _confirmOverlay;
        private readonly VisualElement _confirmScrim;
        private readonly Button _confirmCancel;
        private readonly Button _confirmAccept;

        private readonly VisualElement _settingsOverlay;
        private readonly VisualElement _settingsScrim;
        private readonly Button _soundButton;
        private readonly Label _soundLabel;
        private readonly Label _versionLabel;
        private readonly Button _settingsClose;

        private readonly TitleMenuModel _model;
        private readonly FxSpritePool _fxPool;
        private readonly Sprite _restingHeartSprite;

        private bool _soundOn;
        private float _elapsed;
        private float _heartSpawnTimer;
        private int _heartSpawnCount;
        private int _lastWordmarkOffset = int.MinValue;
        private byte _lastTintG = byte.MaxValue;
        private byte _lastTintB = byte.MaxValue;

        public event Action ContinueRequested;
        public event Action NewGameRequested;

        public TitleScreenView(VisualElement root, bool hasSave, Sprite[] heartBurstFrames)
        {
            _root = root;

            _titleKeyart = root.Q<VisualElement>("title-keyart");
            _titleWordmark = root.Q<VisualElement>("title-wordmark");
            _titleFxLayer = root.Q<VisualElement>("title-fx-layer");

            _continueButton = root.Q<Button>("continue-button");
            _newGameButton = root.Q<Button>("new-game-button");
            _settingsButton = root.Q<Button>("settings-button");

            _confirmOverlay = root.Q<VisualElement>("confirm-overlay");
            _confirmScrim = root.Q<VisualElement>("confirm-scrim");
            _confirmCancel = root.Q<Button>("confirm-cancel");
            _confirmAccept = root.Q<Button>("confirm-accept");

            _settingsOverlay = root.Q<VisualElement>("settings-overlay");
            _settingsScrim = root.Q<VisualElement>("settings-scrim");
            _soundButton = root.Q<Button>("sound-button");
            _soundLabel = root.Q<Label>("sound-label");
            _versionLabel = root.Q<Label>("version-label");
            _settingsClose = root.Q<Button>("settings-close");

            // SPEC §4 M2: deliberate reuse of a numeric coincidence — RoomAnchors.RoomW/RoomH
            // (258x559) happen to equal the key art's native dimensions (258x559), so
            // FxSpritePool's percent-of-parent placement math maps 1:1 onto #title-fx-layer
            // with zero changes. Do NOT modify RoomAnchors for this to keep working (SPEC §13
            // flag 5) — if RoomAnchors' room grid size ever changes, title FX will silently
            // mis-place.
            _fxPool = new FxSpritePool(_titleFxLayer);
            _restingHeartSprite = heartBurstFrames != null && heartBurstFrames.Length > RestingHeartFrameIndex
                ? heartBurstFrames[RestingHeartFrameIndex]
                : null;

            _model = new TitleMenuModel(hasSave);
            _model.ContinueRequested += () => ContinueRequested?.Invoke();
            _model.NewGameRequested += () => NewGameRequested?.Invoke();
            _model.ConfirmDialogVisibilityChanged += OnConfirmDialogVisibilityChanged;

            ApplyContinueVisibility();

            _continueButton.clicked += _model.TapContinue;
            _newGameButton.clicked += _model.TapNewGame;
            _settingsButton.clicked += OpenSettings;

            _confirmCancel.clicked += _model.CancelNewGame;
            _confirmAccept.clicked += _model.ConfirmNewGame;
            _confirmScrim.RegisterCallback<PointerDownEvent>(_ => _model.CancelNewGame());

            _soundOn = PlayerPrefs.GetInt(SoundPrefKey, SoundOnDefault) != 0;
            UpdateSoundLabel();
            _soundButton.clicked += ToggleSound;
            _settingsClose.clicked += CloseSettings;
            _settingsScrim.RegisterCallback<PointerDownEvent>(_ => CloseSettings());

            _versionLabel.text = "v" + Application.version;
        }

        private void ApplyContinueVisibility()
        {
            // B3: hidden (not disabled) when no save exists — the footer's flex column
            // reflows the remaining buttons up for free.
            _continueButton.style.display = _model.ContinueEnabled ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnConfirmDialogVisibilityChanged(bool visible)
        {
            _confirmOverlay.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OpenSettings()
        {
            _settingsOverlay.style.display = DisplayStyle.Flex;
        }

        private void CloseSettings()
        {
            _settingsOverlay.style.display = DisplayStyle.None;
        }

        private void ToggleSound()
        {
            _soundOn = !_soundOn;
            PlayerPrefs.SetInt(SoundPrefKey, _soundOn ? 1 : 0);
            PlayerPrefs.Save();
            UpdateSoundLabel();
        }

        private void UpdateSoundLabel()
        {
            _soundLabel.text = _soundOn ? "Sound: On" : "Sound: Off";
        }

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Driven by <see cref="UIRootController.Update"/> only while the flow
        /// machine is on <see cref="ScreenKind.Title"/> (SPEC §1.3, §4 motion budget:
        /// zero allocations, struct-only style values).</summary>
        public void Tick(float deltaSeconds)
        {
            _elapsed += deltaSeconds;

            TickWordmarkBob();
            TickKeyartBreath();
            TickHeartSpawns(deltaSeconds);
            _fxPool.Tick(deltaSeconds);
        }

        private void TickWordmarkBob()
        {
            int offset = TitleMotion.WordmarkBobOffsetUiPx(_elapsed);
            if (offset == _lastWordmarkOffset) return;
            _lastWordmarkOffset = offset;
            _titleWordmark.style.translate = new StyleTranslate(new Translate(0, (float)offset, 0));
        }

        private void TickKeyartBreath()
        {
            TitleMotion.KeyartTintBytes(_elapsed, out byte g, out byte b);
            if (g == _lastTintG && b == _lastTintB) return;
            _lastTintG = g;
            _lastTintB = b;
            _titleKeyart.style.unityBackgroundImageTintColor = new StyleColor(new Color32(255, g, b, 255));
        }

        private void TickHeartSpawns(float deltaSeconds)
        {
            if (_restingHeartSprite == null) return;

            _heartSpawnTimer += deltaSeconds;
            while (_heartSpawnTimer >= TitleMotion.HeartSpawnIntervalSeconds)
            {
                _heartSpawnTimer -= TitleMotion.HeartSpawnIntervalSeconds;
                SpawnHeart();
            }
        }

        private void SpawnHeart()
        {
            TitleMotion.HeartSpawnPoint(_heartSpawnCount++, out float nativeX, out float nativeY);
            _fxPool.Spawn(_restingHeartSprite, nativeX, nativeY,
                lifetimeSeconds: 3.2f, driftRoomPx: new Vector2(0f, -70f),
                scaleInSeconds: 0.35f, fadeOutSeconds: 1.2f,
                scaleInStartScale: 0.4f, useBackEaseScaleIn: false);
        }

#if UNITY_EDITOR
        /// <summary>SPEC-content-identity.md §6 gate-evidence hooks (Phase 4 dispatch 2):
        /// same DebugForce* precedent as every other modal button in this project —
        /// Button.clickable gates on live Input System device state, which synthetic
        /// pointer events dispatched from editor tooling cannot satisfy. Not present
        /// before this dispatch because nothing needed to drive the title flow
        /// automatically past S1.4b's original real-click proof.</summary>
        public void DebugForceNewGame() => _model.TapNewGame();
        public void DebugForceContinue() => _model.TapContinue();
        public void DebugForceConfirmAccept() => _model.ConfirmNewGame();
        public void DebugForceConfirmCancel() => _model.CancelNewGame();

        /// <summary>Gate-screenshot aid (SPEC-title-screen.md §3.3 verification gate): forces
        /// the motion accumulator back to t=0 and reapplies the identity frame, so an automated
        /// capture can be pixel-diffed against the approved mock with motion guaranteed frozen.
        /// Compiled out of every non-editor build.</summary>
        public void DebugResetElapsed()
        {
            _elapsed = 0f;
            _lastWordmarkOffset = int.MinValue;
            _lastTintG = byte.MaxValue;
            _lastTintB = byte.MaxValue;
            TickWordmarkBob();
            TickKeyartBreath();
        }
#endif
    }
}
