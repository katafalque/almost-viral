using System.IO;
using Game.Core;
using Game.Core.Saves;
using UnityEngine;

namespace Game.Presentation.Saves
{
    /// <summary>
    /// Owns autosave triggers T1–T4 (SPEC-save-load.md §8). Sits on the same
    /// GameObject as GameBootstrap and reads its already-constructed SaveService,
    /// Facade and Config — subscribing in Start() (not Awake/OnEnable) because
    /// GameBootstrap.Facade only exists after GameBootstrap.Awake has run, and
    /// component Awake/OnEnable ordering between siblings on one GameObject isn't
    /// guaranteed; Start() is. This mirrors UIRootController's own Start()-time
    /// facade binding.
    ///
    /// SPEC-title-screen.md §6.2: session construction is now deferred to the title
    /// screen's Continue/New-Game taps (GameBootstrap.SessionStarted), so this no
    /// longer binds a Facade eagerly in Start() — it subscribes to SessionStarted and
    /// binds only once the session actually begins. Every trigger (and
    /// OnApplicationPause/Quit) explicitly no-ops while _facade is null, which is what
    /// makes "sit on title, background the app, save is untouched" (B11) true by
    /// construction rather than by DoSave's incidental null check.
    ///
    /// There is no event bus in this project (SPEC §2/§8) — triggers hang off the
    /// existing plain-C# SimulationFacade events, which is this project's in-pattern
    /// pub/sub. Every subscription made here has a matching unsubscribe in
    /// OnDestroy.
    /// </summary>
    public sealed class SaveController : MonoBehaviour
    {
        [SerializeField] private GameBootstrap _bootstrap;

        [Tooltip("SPEC-energy.md hard constraint: OnApplicationPause(true) must force-" +
                 "exit sleep BEFORE this controller writes, so no \"asleep\" state is ever " +
                 "implied by a save. Optional — sleep force-exit is skipped if unassigned.")]
        [SerializeField] private UIRootController _uiRoot;

        [Tooltip("T2: autosave every N game days. A game day is RealSecondsPerGameDay " +
                 "real seconds (5s by default), so N=7 ~= every 35s of play.")]
        [SerializeField] private int _autosaveEveryNDays = 7;

        [Tooltip("Throttle for T1/T2 so a publish landing on a day boundary doesn't " +
                 "double-write. T3/T4 always bypass this — they are the last chance to persist.")]
        [SerializeField] private float _minSecondsBetweenAutosaves = 2f;

        private SimulationFacade _facade;
        private SaveService _saveService;
        private BalanceConfig _config;
        private float _lastAutosaveUnscaledTime = float.NegativeInfinity;
        private bool _subscribed;

        private void Start()
        {
            if (_bootstrap == null)
            {
                Debug.LogWarning("[Save] SaveController has no GameBootstrap reference; autosave disabled.");
                return;
            }

            _saveService = _bootstrap.SaveService;
            _config = _bootstrap.Config;

            if (_saveService == null)
            {
                Debug.LogWarning("[Save] GameBootstrap did not produce a SaveService; autosave disabled.");
                return;
            }

            _bootstrap.SessionStarted += OnSessionStarted;
            if (_bootstrap.IsSessionActive) OnSessionStarted(); // defensive, ordering-proof
        }

        private void OnSessionStarted()
        {
            _facade = _bootstrap.Facade;
            _facade.PostPublished += OnPostPublished;   // T1
            _facade.DayAdvanced += OnDayAdvanced;         // T2
            _facade.MilestoneClaimed += OnMilestoneClaimed; // T5
            // SPEC-content-identity.md §6 / SPEC-content-mastery.md §5 (T6/T7): a
            // successful rename or Pivot Announcement is exactly the class of change a
            // player expects to survive a crash — same unthrottled-write precedent as
            // T5's milestone claim.
            _facade.UsernameChanged += OnUsernameChanged; // T6
            _facade.PivotAnnounced += OnPivotAnnounced;     // T7
            _subscribed = true;
        }

        private void OnDestroy()
        {
            if (_bootstrap != null) _bootstrap.SessionStarted -= OnSessionStarted;
            if (!_subscribed || _facade == null) return;
            _facade.PostPublished -= OnPostPublished;
            _facade.DayAdvanced -= OnDayAdvanced;
            _facade.MilestoneClaimed -= OnMilestoneClaimed;
            _facade.UsernameChanged -= OnUsernameChanged;
            _facade.PivotAnnounced -= OnPivotAnnounced;
            _subscribed = false;
        }

        private void OnPostPublished(ContentPiece piece) => ThrottledSave();

        private void OnDayAdvanced(int absoluteDay)
        {
            if (_autosaveEveryNDays > 0 && absoluteDay % _autosaveEveryNDays == 0)
            {
                ThrottledSave();
            }
        }

        /// <summary>T5 (SPEC-milestones.md §6.7): a claim is money + a permanent
        /// entitlement — the one non-quit event worth an unthrottled write. At most
        /// ~4 times per playthrough (one per shipped milestone). Cold-boot catch-up
        /// claims happen before SessionStarted, so no write occurs then — harmless,
        /// the state is already in memory and the next autosave persists it.</summary>
        private void OnMilestoneClaimed(Game.Core.MilestoneDef def, long cashCredited) => ForceSave();

        private void OnUsernameChanged(string newHandle) => ForceSave();

        private void OnPivotAnnounced() => ForceSave();

        /// <summary>T3: app backgrounded — always writes, bypassing the throttle. SPEC
        /// §6.2/B11: explicit guard before ForceSave — while on title (_facade == null)
        /// this must not touch _lastAutosaveUnscaledTime for a write that never happens.</summary>
        private void OnApplicationPause(bool pauseStatus)
        {
            if (_facade == null) return;
            if (!pauseStatus) return;

            // SPEC-energy.md hard constraint: force-exit sleep BEFORE writing — explicit
            // sequential order in this one method, not implicit cross-component message
            // ordering (Unity does not guarantee OnApplicationPause order across
            // siblings). No "asleep" flag is ever persisted either way.
            _uiRoot?.ForceExitSleepOnPause();
            // SPEC-content-pacing.md §5/§FLAGS F8: mid-creation force-cancel, same
            // ordering rationale as the sleep force-exit above — explicit sequential
            // order in this one method, before the write.
            _uiRoot?.ForceCancelCreateOnPause();
            ForceSave();
        }

        /// <summary>T4: app quit / play-mode stop — always writes, bypassing the throttle.
        /// Same B11 guard as OnApplicationPause.</summary>
        private void OnApplicationQuit()
        {
            if (_facade == null) return;
            ForceSave();
        }

        private void ThrottledSave()
        {
            float now = Time.unscaledTime;
            if (now - _lastAutosaveUnscaledTime < _minSecondsBetweenAutosaves) return;
            _lastAutosaveUnscaledTime = now;
            DoSave();
        }

        private void ForceSave()
        {
            _lastAutosaveUnscaledTime = Time.unscaledTime;
            DoSave();
        }

        private void DoSave()
        {
            if (_saveService == null || _facade == null) return;

            try
            {
                _saveService.Save(_facade.State, _config);
            }
            catch (IOException ex)
            {
                Debug.LogWarning($"[Save] save failed: {ex.Message}");
            }
        }
    }
}
