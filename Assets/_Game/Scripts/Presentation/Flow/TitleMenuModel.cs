using System;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// Pure, engine-free title-screen menu logic (SPEC-title-screen.md §2, §8). Owns the
    /// Continue/New-Game/confirm-dialog state machine; <see cref="Views.TitleScreenView"/>
    /// binds to its events and reflects them into UI Toolkit elements. No UnityEngine
    /// reference so this is directly EditMode-testable (T1-T9).
    /// </summary>
    public sealed class TitleMenuModel
    {
        public bool HasSave { get; private set; }
        public bool ContinueEnabled => HasSave;
        public bool ConfirmDialogVisible { get; private set; }

        public event Action ContinueRequested;
        public event Action NewGameRequested;
        public event Action<bool> ConfirmDialogVisibilityChanged;

        public TitleMenuModel(bool hasSave)
        {
            HasSave = hasSave;
        }

        public void SetHasSave(bool hasSave)
        {
            HasSave = hasSave;
        }

        public void TapContinue()
        {
            if (!HasSave) return;
            ContinueRequested?.Invoke();
        }

        public void TapNewGame()
        {
            if (HasSave)
            {
                SetConfirmVisible(true);
            }
            else
            {
                NewGameRequested?.Invoke();
            }
        }

        public void ConfirmNewGame()
        {
            if (!ConfirmDialogVisible) return;
            SetConfirmVisible(false);
            NewGameRequested?.Invoke();
        }

        public void CancelNewGame()
        {
            if (!ConfirmDialogVisible) return;
            SetConfirmVisible(false);
        }

        private void SetConfirmVisible(bool visible)
        {
            if (ConfirmDialogVisible == visible) return;
            ConfirmDialogVisible = visible;
            ConfirmDialogVisibilityChanged?.Invoke(visible);
        }
    }
}
