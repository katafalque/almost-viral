using System;
using Game.Core.Identity;
using UnityEngine.UIElements;

namespace Game.Presentation.Views
{
    /// <summary>
    /// SPEC-content-identity.md §6: the first-run handle screen AND (reused verbatim,
    /// same UXML/view instance) the Profile rename modal.
    ///
    /// First-run: <see cref="EnterFirstRunMode"/>, shown full-screen by
    /// <see cref="Flow.UsernameFlowState"/> via <c>UIRootController.ShowScreen</c> —
    /// a solid backdrop supplies the background since ShellMode.Title hides the room/
    /// HUD/nav (nothing else would be visible behind it).
    ///
    /// Profile edit: <see cref="EnterEditMode"/>, shown as an overlay directly by
    /// <c>UIRootController.OpenUsernameEditModal</c> — deliberately NOT routed through
    /// ShowScreen (Profile stays live underneath), mirroring the SummaryCard/
    /// MilestoneCard/EventCard scrim+sheet overlay pattern already shipped for exactly
    /// this "float above whatever screen is active" need.
    ///
    /// Live validation runs UsernameRules.Validate on every keystroke (Confirm's
    /// SetEnabled tracks the structural result); the error line only appears after the
    /// first blur or a failed confirm tap — "no yelling at someone mid-type".
    /// </summary>
    public sealed class UsernameScreenView
    {
        private readonly VisualElement _root;
        private readonly VisualElement _scrim;
        private readonly VisualElement _backdrop;
        private readonly VisualElement _sheet;
        private readonly Label _preview;
        private readonly TextField _field;
        private readonly Label _error;
        private readonly Button _skipButton;
        private readonly Label _skipLabel;
        private readonly Button _confirmButton;

        private IdentityConfig _cfg;
        private bool _hasBlurredOrFailed;

        public event Action<string> Confirmed;     // raw (untrimmed) field text
        public event Action SkippedOrCancelled;    // first-run Skip OR modal Cancel/scrim-tap

        public UsernameScreenView(VisualElement root)
        {
            _root = root;
            _scrim = root.Q<VisualElement>("username-scrim");
            _backdrop = root.Q<VisualElement>("username-backdrop");
            _sheet = root.Q<VisualElement>("username-sheet");
            _preview = root.Q<Label>("handle-preview");
            _field = root.Q<TextField>("handle-field");
            _error = root.Q<Label>("handle-error");
            _skipButton = root.Q<Button>("skip-button");
            _skipLabel = root.Q<Label>("skip-label");
            _confirmButton = root.Q<Button>("confirm-button");

            _field.RegisterValueChangedCallback(_ => RefreshPreviewAndValidity());
            _field.RegisterCallback<FocusOutEvent>(_ =>
            {
                _hasBlurredOrFailed = true;
                RefreshError(null);
            });

            _confirmButton.clicked += OnConfirmClicked;
            _skipButton.clicked += OnSkipOrCancelClicked;
            _scrim.RegisterCallback<ClickEvent>(_ => OnSkipOrCancelClicked());
        }

        /// <summary>Called once — the config object never changes for the life of the
        /// process (GameBootstrap.Awake resolves it before any UI shows).</summary>
        public void Configure(IdentityConfig cfg)
        {
            _cfg = cfg;
        }

        public void EnterFirstRunMode()
        {
            _scrim.style.display = DisplayStyle.None;
            _backdrop.style.display = DisplayStyle.Flex;
            _sheet.EnableInClassList("username-screen__sheet--modal", false);
            _skipButton.style.display = DisplayStyle.Flex;
            _skipLabel.text = "Skip for now";

            _hasBlurredOrFailed = false;
            _field.SetValueWithoutNotify("");
            RefreshPreviewAndValidity();
        }

        public void EnterEditMode(string currentUsername)
        {
            _scrim.style.display = DisplayStyle.Flex;
            _backdrop.style.display = DisplayStyle.None;
            _sheet.EnableInClassList("username-screen__sheet--modal", true);
            _skipButton.style.display = DisplayStyle.Flex;
            _skipLabel.text = "Cancel";

            _hasBlurredOrFailed = false;
            _field.SetValueWithoutNotify(currentUsername ?? "");
            RefreshPreviewAndValidity();
        }

        /// <summary>Called by the caller after a Core-side TryRename returns a non-None
        /// result the client-side structural Validate above cannot see on its own (a
        /// cooldown crossing mid-type, or an Unchanged no-op) — shows the copy inline
        /// instead of the modal silently doing nothing.</summary>
        public void ShowRejection(UsernameRejection rejection, int daysRemaining)
        {
            _hasBlurredOrFailed = true;
            _error.text = UsernameCopy.For(rejection, daysRemaining);
        }

        private void RefreshPreviewAndValidity()
        {
            string text = _field.value ?? "";
            _preview.text = UsernameRules.Display(text);

            UsernameRejection rejection = UsernameRules.Validate(text, _cfg);
            bool valid = rejection == UsernameRejection.None;
            _confirmButton.SetEnabled(valid);
            _confirmButton.style.opacity = valid ? 1f : 0.55f;

            RefreshError(rejection);
        }

        private void RefreshError(UsernameRejection? rejection)
        {
            if (!_hasBlurredOrFailed)
            {
                _error.text = "";
                return;
            }
            UsernameRejection r = rejection ?? UsernameRules.Validate(_field.value ?? "", _cfg);
            _error.text = UsernameCopy.For(r, 0);
        }

        private void OnConfirmClicked()
        {
            string text = _field.value ?? "";
            UsernameRejection rejection = UsernameRules.Validate(text, _cfg);
            if (rejection != UsernameRejection.None)
            {
                _hasBlurredOrFailed = true;
                RefreshError(rejection);
                return;
            }
            Confirmed?.Invoke(text);
        }

        private void OnSkipOrCancelClicked() => SkippedOrCancelled?.Invoke();

        public void SetVisible(bool visible)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Tick(float deltaTime)
        {
        }

#if UNITY_EDITOR
        // Same DebugForce* precedent as every other modal button in this project —
        // Button.clickable gates on live Input System device state, which synthetic
        // pointer events dispatched from editor tooling cannot satisfy.
        public void DebugForceConfirm() => OnConfirmClicked();
        public void DebugForceSkip() => OnSkipOrCancelClicked();

        /// <summary>TextField.value's setter is plain C# (no Input System gate) —
        /// exposed here only so gate evidence doesn't need a raw VisualElement query.
        /// Fires the real ChangeEvent, exercising the exact same path a keystroke does.</summary>
        public void DebugSetFieldText(string text) => _field.value = text;

        public string DebugErrorText => _error.text;
        public string DebugPreviewText => _preview.text;
        public bool DebugConfirmEnabled => _confirmButton.enabledSelf;
#endif
    }
}
