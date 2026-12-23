using Game.Presentation.Flow;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-title-screen.md §9 TitleMenuModelTests (T1-T9).
    public class TitleMenuModelTests
    {
        [Test]
        public void NoSave_ContinueDisabled_NoDialog()
        {
            var model = new TitleMenuModel(false);
            Assert.IsFalse(model.ContinueEnabled);
            Assert.IsFalse(model.ConfirmDialogVisible);
        }

        [Test]
        public void HasSave_ContinueEnabled()
        {
            var model = new TitleMenuModel(true);
            Assert.IsTrue(model.ContinueEnabled);
        }

        [Test]
        public void NoSave_TapNewGame_StartsImmediately()
        {
            var model = new TitleMenuModel(false);
            int newGameCount = 0;
            model.NewGameRequested += () => newGameCount++;

            model.TapNewGame();

            Assert.AreEqual(1, newGameCount);
            Assert.IsFalse(model.ConfirmDialogVisible);
        }

        [Test]
        public void HasSave_TapNewGame_OpensConfirmOnly()
        {
            var model = new TitleMenuModel(true);
            int newGameCount = 0;
            int visibilityChangedCount = 0;
            model.NewGameRequested += () => newGameCount++;
            model.ConfirmDialogVisibilityChanged += visible =>
            {
                if (visible) visibilityChangedCount++;
            };

            model.TapNewGame();

            Assert.AreEqual(0, newGameCount);
            Assert.IsTrue(model.ConfirmDialogVisible);
            Assert.AreEqual(1, visibilityChangedCount);
        }

        [Test]
        public void HasSave_Confirm_StartsNewGameOnce()
        {
            var model = new TitleMenuModel(true);
            int newGameCount = 0;
            model.NewGameRequested += () => newGameCount++;

            model.TapNewGame();
            model.ConfirmNewGame();

            Assert.AreEqual(1, newGameCount);
            Assert.IsFalse(model.ConfirmDialogVisible);
        }

        [Test]
        public void HasSave_Cancel_DoesNotStart()
        {
            var model = new TitleMenuModel(true);
            int newGameCount = 0;
            model.NewGameRequested += () => newGameCount++;

            model.TapNewGame();
            model.CancelNewGame();

            Assert.AreEqual(0, newGameCount);
            Assert.IsFalse(model.ConfirmDialogVisible);
        }

        [Test]
        public void NoSave_TapContinue_IsNoOp()
        {
            var model = new TitleMenuModel(false);
            int continueCount = 0;
            model.ContinueRequested += () => continueCount++;

            model.TapContinue();

            Assert.AreEqual(0, continueCount);
        }

        [Test]
        public void HasSave_TapContinue_RequestsOnce_NoDialog()
        {
            var model = new TitleMenuModel(true);
            int continueCount = 0;
            model.ContinueRequested += () => continueCount++;

            model.TapContinue();

            Assert.AreEqual(1, continueCount);
            Assert.IsFalse(model.ConfirmDialogVisible);
        }

        [Test]
        public void SetHasSave_EnablesContinue()
        {
            var model = new TitleMenuModel(false);
            model.SetHasSave(true);
            Assert.IsTrue(model.ContinueEnabled);
        }
    }
}
