using System;
using Game.Presentation.Util;

namespace Game.Presentation.ViewModels
{
    /// <summary>Bound by the persistent HudBar, visible on every screen.</summary>
    public sealed class HudViewModel
    {
        public int Followers { get; private set; }
        public string FollowersFormatted => NumberFormatter.FormatCount(Followers);
        public int LastDelta { get; private set; }
        public int ActivePostCount { get; private set; }

        public long Cash { get; private set; }
        public string CashFormatted => NumberFormatter.FormatCount(Cash);
        public long LastCashDelta { get; private set; }

        /// <summary>SPEC-milestones.md §7.1/§7.6: "" == no claimed milestone yet.</summary>
        public string Title { get; private set; } = "";

        /// <summary>SPEC-content-identity.md §6: the player-chosen handle (raw, not
        /// "@"-prefixed — HudBarView applies UsernameRules.Display). Defaults to
        /// GameState.DefaultUsername's shape ("creator") until the real facade value
        /// is pushed once at EnterGameplay.</summary>
        public string Handle { get; private set; } = "creator";

        public event Action<int, int> FollowersChanged; // newTotal, delta
        public event Action<int> ActivePostCountChanged;
        public event Action<long, long> CashChanged; // newTotal, delta

        /// <summary>Fired on every SetHandle call (EnterGameplay's initial sync and every
        /// successful Identity.TryRename). HudBarView.Bind consumes the initial value via
        /// Handle directly (no pop); every event after that pops with the existing
        /// CelebrationMotion.TitlePopScale, mirroring TitleChanged.</summary>
        public event Action<string> HandleChanged;

        /// <summary>SPEC-milestones.md §7.1: fired whenever the title text changes (set
        /// immediately with no pop on EnterGameplay; set after the celebration card is
        /// dismissed, with a pop, during play).</summary>
        public event Action<string> TitleChanged;

        public void SetHandle(string handle)
        {
            handle ??= "creator";
            if (Handle == handle) return;
            Handle = handle;
            HandleChanged?.Invoke(handle);
        }

        public void SetTitle(string title)
        {
            title ??= "";
            if (Title == title) return;
            Title = title;
            TitleChanged?.Invoke(title);
        }

        public void SetFollowers(int newTotal, int delta)
        {
            Followers = newTotal;
            LastDelta = delta;
            FollowersChanged?.Invoke(newTotal, delta);
        }

        public void SetActivePostCount(int count)
        {
            if (ActivePostCount == count) return;
            ActivePostCount = count;
            ActivePostCountChanged?.Invoke(count);
        }

        public void SetCash(long newTotal, long delta)
        {
            Cash = newTotal;
            LastCashDelta = delta;
            CashChanged?.Invoke(newTotal, delta);
        }

    }
}
