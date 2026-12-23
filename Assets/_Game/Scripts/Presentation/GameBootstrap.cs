using System;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Core.Saves;
using Game.Data;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>
    /// Constructs the simulation from ScriptableObject data via ToCore() mappers.
    /// Presentation reads sim state; sim never references UI. The clock never pauses
    /// during the create/preview flow — that lives entirely on UIRootController's flow
    /// state machine and does not touch GameClock.IsPaused.
    ///
    /// SPEC-title-screen.md §1.2/§6.1: session construction is now DEFERRED. Awake()
    /// no longer loads or simulates anything — it only builds the save/topic plumbing
    /// and snapshots whether a save exists. The clock does not exist (Facade == null)
    /// until ContinueGame()/StartNewGame() is called from the title screen, which is
    /// also what makes autosave a no-op while on title (SaveController's null-Facade
    /// guard, §6.2) — the title screen is a genuinely simulation-free state, not a
    /// screen with a paused clock.
    ///
    /// Save/load integration (SPEC-save-load.md §9.1/§9.2): constructs the
    /// FileSaveFileStore + SaveService here (persistentDataPath is the only Unity API
    /// in the save path).
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private TopicCatalogSO _topicCatalog;
        [SerializeField] private CreatorProfileSO _creatorProfile;
        [SerializeField] private BalanceConfigSO _balanceConfig;
        [SerializeField] private GearCatalogSO _gearCatalog;
        [SerializeField] private EconomyConfigSO _economyConfig;
        [SerializeField] private TrendConfigSO _trendConfig;
        [SerializeField] private EventCatalogSO _eventCatalog;
        [SerializeField] private EventConfigSO _eventConfig;
        [SerializeField] private MilestoneCatalogSO _milestoneCatalog;
        [SerializeField] private IdentityConfigSO _identityConfig;
        [SerializeField] private DayCycleConfigSO _dayCycleConfig;
        [SerializeField] private FormatCatalogSO _formatCatalog;
        [SerializeField] private OpportunityCardCatalogSO _cardCatalog;
        [SerializeField] private ScoringConfigSO _scoringConfig;
        [SerializeField] private MasteryConfigSO _masteryConfig;
        [SerializeField] private BudgetTierCatalogSO _budgetTierCatalog;
        [SerializeField] private HustleCatalogSO _hustleCatalog;
        [SerializeField] private BillConfigSO _billConfig;
        [SerializeField] private int _seed = 12345;

        public SimulationFacade Facade { get; private set; }
        public CreatorProfile Profile { get; private set; }
        public BalanceConfig Config { get; private set; }
        public TopicCatalogSO TopicCatalog => _topicCatalog;
        public GearCatalogSO GearCatalogAsset => _gearCatalog;
        public EventCatalogSO EventCatalogAsset => _eventCatalog;
        public MilestoneCatalogSO MilestoneCatalogAsset => _milestoneCatalog;

        /// <summary>SPEC-content-creation.md §11 (Phase 4 dispatch 1): the Concept
        /// screen's format-chip icons are sourced from these SOs, mirroring the
        /// TopicCatalog/GearCatalogAsset precedent above.</summary>
        public FormatCatalogSO FormatCatalogAsset => _formatCatalog;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 6 (the Bills view): the shipped
        /// tier→id mapping, same accessor precedent as FormatCatalogAsset/GearCatalogAsset
        /// above — BillService's own events carry amounts, not ids, so Presentation
        /// resolves the flavor-copy id by matching CurrentTierAmount against this asset.</summary>
        public BillConfigSO BillConfigAsset => _billConfig;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 2: the Production stage's
        /// budget-tier selector needs the full 3-tier list (CreationSession only
        /// exposes the currently-selected BudgetTierDef); same accessor precedent as
        /// FormatCatalogAsset/BillConfigAsset above.</summary>
        public BudgetTierCatalogSO BudgetTierCatalogAsset => _budgetTierCatalog;

        /// <summary>PLAN-economy-pacing-v2 Phase 4 item 3: the hustle picker needs the
        /// full hustle list (DisplayName/Ticks/flavor lines) that HustleService itself
        /// doesn't carry (Core stores ids/numbers, not copy); same accessor precedent.</summary>
        public HustleCatalogSO HustleCatalogAsset => _hustleCatalog;

        /// <summary>SPEC-content-identity.md §6 (Phase 4 dispatch 2): the first-run
        /// Username screen needs live structural validation (UsernameRules.Validate)
        /// before any Facade/IdentityService exists — exposed the same way
        /// FormatCatalogAsset is, since Awake() already resolved it.</summary>
        public Game.Core.Identity.IdentityConfig IdentityConfigCore => _identityConfigCore;

        /// <summary>True once a save existed at boot time — a one-time snapshot (SPEC
        /// §2 table header), never re-probed from a per-frame path.</summary>
        public bool HasSaveAtBoot { get; private set; }

        /// <summary>True once <see cref="ContinueGame"/>/<see cref="StartNewGame"/> has
        /// constructed a Facade and the clock has started (or is about to, on the next
        /// GameBootstrap.Update).</summary>
        public bool IsSessionActive { get; private set; }

        /// <summary>Fired exactly once, after Facade becomes valid (SPEC §6.1).</summary>
        public event Action SessionStarted;

        /// <summary>
        /// Concrete type (not ISaveService) so SaveController can call the
        /// Save(GameState, BalanceConfig) overload — SPEC §15 addendum item 1: the
        /// interface's single-arg Save(GameState) cannot fill the envelope's
        /// ticksPerGameDay field.
        /// </summary>
        public SaveService SaveService { get; private set; }

        /// <summary>SPEC-energy.md §5.4/§5.5: set by the most recent cold-boot Continue or
        /// pause-resume catch-up. Null when the last session start/resume produced no
        /// content (new game, no save, or 0 ticks advanced) — the summary card only
        /// shows when this is non-null and HasContent.</summary>
        public CatchUpSummary? LastCatchUp { get; private set; }

        /// <summary>SPEC-economy-migration.md §5: set by the most recent ContinueGame's
        /// LoadResult.Warnings — carries the (Core-formatted, already-tested)
        /// energy-converted-to-cash notice so Presentation can surface the gift toast
        /// after SessionStarted without re-reading a save file. Null on a fresh game
        /// (StartNewGame never touches this).</summary>
        public IReadOnlyList<string> LastLoadWarnings { get; private set; }

        private List<TopicDef> _topicDefs;
        private List<string> _knownTopicIds;
        private List<string> _knownGearIds;
        private List<string> _knownEventIds;
        private List<string> _knownMilestoneIds;
        private List<string> _knownHustleIds;
        private EconomyConfig _economyConfigCore;
        private Game.Core.GearCatalog _gearCatalogCore;
        private TrendConfig _trendConfigCore;
        private EventCatalog _eventCatalogCore;
        private EventConfig _eventConfigCore;
        private Game.Core.MilestoneCatalog _milestoneCatalogCore;
        private Game.Core.Identity.IdentityConfig _identityConfigCore;
        private Game.Core.DayCycleConfig _dayCycleConfigCore;
        private Game.Core.Creation.FormatCatalog _formatCatalogCore;
        private Game.Core.Creation.OpportunityCardCatalog _cardCatalogCore;
        private Game.Core.Creation.CreationConfig _creationConfigCore;
        private Game.Core.Scoring.ScoringConfig _scoringConfigCore;
        private Game.Core.Mastery.MasteryConfig _masteryConfigCore;
        private Game.Core.Creation.BudgetTierCatalog _budgetTierCatalogCore;
        private Game.Core.Economy.HustleCatalog _hustleCatalogCore;
        private Game.Core.Economy.BillConfig _billConfigCore;

        /// <summary>Overridable only from an editor debug hook (below) so gate evidence
        /// can inject a synthetic elapsed time for pause-resume catch-up without a real
        /// wait. Production default is the real wall clock.</summary>
        private Func<long> _nowUnixMs = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        private long _pausedAtUnixMs;

        private void Awake()
        {
            Profile = _creatorProfile.ToCore();
            Config = _balanceConfig.ToCore();
            _economyConfigCore = _economyConfig.ToCore();
            _gearCatalogCore = new Game.Core.GearCatalog(_gearCatalog.ToCore());
            _trendConfigCore = _trendConfig.ToCore();
            _eventCatalogCore = _eventCatalog != null ? new EventCatalog(_eventCatalog.ToCore()) : null;
            _eventConfigCore = _eventConfig != null ? _eventConfig.ToCore() : null;
            _milestoneCatalogCore = _milestoneCatalog != null ? new Game.Core.MilestoneCatalog(_milestoneCatalog.ToCore()) : null;
            _identityConfigCore = _identityConfig != null ? _identityConfig.ToCore() : null;
            _dayCycleConfigCore = _dayCycleConfig != null ? _dayCycleConfig.ToCore() : null;

            // SPEC-content-scores.md §9 / SPEC-content-creation.md §13 step 6: ScoringConfig
            // is resolved FIRST (it is a pure input to FormatSO.ToCore(), not a facade
            // dependency) so the format catalog below bakes in the right Freshness weight.
            _scoringConfigCore = _scoringConfig != null ? _scoringConfig.ToCore() : Game.Core.Scoring.ScoringConfig.Default();
            _formatCatalogCore = _formatCatalog != null ? new Game.Core.Creation.FormatCatalog(_formatCatalog.ToCore(_scoringConfigCore)) : null;
            _cardCatalogCore = _cardCatalog != null ? new Game.Core.Creation.OpportunityCardCatalog(_cardCatalog.ToCore()) : null;
            _creationConfigCore = Game.Core.Creation.CreationConfig.Default();
            _masteryConfigCore = _masteryConfig != null ? _masteryConfig.ToCore() : null;

            // SPEC-economy-costs.md §11 step 6 / SPEC-economy-income.md §10 step 6:
            // always non-null (Budgets defaults to a free-only catalog inside
            // SimulationFacade itself when null is passed); Hustles/Bills stay opt-in,
            // mirroring Milestones/Identity.
            _budgetTierCatalogCore = _budgetTierCatalog != null ? new Game.Core.Creation.BudgetTierCatalog(_budgetTierCatalog.ToCore()) : null;
            _hustleCatalogCore = _hustleCatalog != null ? new Game.Core.Economy.HustleCatalog(_hustleCatalog.ToCore()) : null;
            _billConfigCore = _billConfig != null ? _billConfig.ToCore() : null;

            _knownGearIds = _gearCatalog.AllGearIds();
            _knownEventIds = _eventCatalog != null ? _eventCatalog.AllEventIds() : new List<string>();
            _knownMilestoneIds = _milestoneCatalog != null ? _milestoneCatalog.AllMilestoneIds() : new List<string>();
            _knownHustleIds = _hustleCatalog != null ? _hustleCatalog.AllHustleIds() : new List<string>();

            _topicDefs = new List<TopicDef>(_topicCatalog.Topics.Count);
            _knownTopicIds = new List<string>(_topicCatalog.Topics.Count);
            foreach (TopicSO topic in _topicCatalog.Topics)
            {
                _topicDefs.Add(topic.ToCore());
                _knownTopicIds.Add(topic.Id);
            }

            string savePath = Path.Combine(Application.persistentDataPath, "savegame.json");
            SaveService = new SaveService(
                new FileSaveFileStore(savePath),
                () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

            HasSaveAtBoot = SaveService.HasSave;

            // Deliberately no Load, no Facade construction here — see the class header.
        }

        /// <summary>SPEC §6.1: loads (or falls back to fresh on a non-Loaded outcome,
        /// unchanged existing behaviour) and starts the session. No-op if a session is
        /// already active.</summary>
        public LoadResult ContinueGame()
        {
            if (IsSessionActive) return default;

            LoadResult result = SaveService.Load(Config, _knownTopicIds, _knownGearIds, _knownEventIds, _knownMilestoneIds, _knownHustleIds);
            GameState state = result.Outcome == SaveLoadOutcome.Loaded
                ? result.State
                : NewGameFactory.CreateFreshState(_seed, Profile, _economyConfigCore, GameState.DefaultUsername, _dayCycleConfigCore);

            // Wiring hazard (S3.2b defect class, test 24b/SPEC-events.md §12 step 9,
            // SPEC-milestones.md §7.6, SPEC-content-identity.md §9/SPEC-content-pacing.md
            // §6, SPEC-economy-costs.md §11 step 6, SPEC-economy-income.md §10 step 6):
            // _eventCatalogCore/_eventConfigCore/_milestoneCatalogCore/
            // _identityConfigCore/_dayCycleConfigCore/_budgetTierCatalogCore/
            // _hustleCatalogCore/_billConfigCore must be passed here AND in
            // StartNewGame — a facade missing them silently disables the system end to
            // end.
            Facade = new SimulationFacade(state, Config, Profile, _topicDefs, _economyConfigCore, _gearCatalogCore, _trendConfigCore, _eventCatalogCore, _eventConfigCore, _milestoneCatalogCore, _identityConfigCore, _dayCycleConfigCore, _formatCatalogCore, _cardCatalogCore, _creationConfigCore, _scoringConfigCore, _masteryConfigCore, _budgetTierCatalogCore, _hustleCatalogCore, null, _billConfigCore);

            if (result.Outcome != SaveLoadOutcome.Loaded)
            {
                Debug.LogWarning($"[Save] {result.Outcome}: {result.FailureDetail}; backup at {result.BackupPath}");
            }
            foreach (string w in result.Warnings)
            {
                Debug.LogWarning($"[Save] {w}");
            }
            LastLoadWarnings = result.Warnings;

            // SPEC-energy.md §5.4: cold-boot catch-up runs BEFORE SessionStarted fires, so
            // nothing is subscribed yet — no heart bursts, no counter tweens for the
            // catch-up span. UIRootController.RebuildFeedFromSave (called from
            // EnterGameplay, triggered by SessionStarted below) then hydrates from the
            // already-caught-up state. Skipped on a fresh/corrupt/unknown-saved-at load.
            LastCatchUp = null;
            if (result.Outcome == SaveLoadOutcome.Loaded && result.SavedAtUnixMs > 0)
            {
                long elapsed = _nowUnixMs() - result.SavedAtUnixMs;
                LastCatchUp = Facade.CatchUp(elapsed);
            }

            IsSessionActive = true;
            SessionStarted?.Invoke();
            return result;
        }

        /// <summary>SPEC §2.1/§6.1: builds a fresh state, starts the session on it, and
        /// immediately writes it to disk (atomic overwrite — no backup, see §2.1's
        /// rationale). No-op if a session is already active.
        /// SPEC-content-identity.md §6: takes the player-chosen (or skipped-to-default)
        /// username; the caller (title flow) is always in the game's actual UI wiring,
        /// but the default keeps every pre-Spec-A call site (and DebugForce* hooks)
        /// compiling unmodified.</summary>
        public void StartNewGame(string username = GameState.DefaultUsername)
        {
            if (IsSessionActive) return;

            GameState fresh = NewGameFactory.CreateFreshState(_seed, Profile, _economyConfigCore, username, _dayCycleConfigCore);
            Facade = new SimulationFacade(fresh, Config, Profile, _topicDefs, _economyConfigCore, _gearCatalogCore, _trendConfigCore, _eventCatalogCore, _eventConfigCore, _milestoneCatalogCore, _identityConfigCore, _dayCycleConfigCore, _formatCatalogCore, _cardCatalogCore, _creationConfigCore, _scoringConfigCore, _masteryConfigCore, _budgetTierCatalogCore, _hustleCatalogCore, null, _billConfigCore);
            LastLoadWarnings = null;

            try
            {
                SaveService.Save(fresh, Config);
            }
            catch (IOException ex)
            {
                Debug.LogWarning($"[Save] New Game save failed: {ex.Message}");
            }

            IsSessionActive = true;
            SessionStarted?.Invoke();
        }

        private void Update()
        {
            if (IsSessionActive) Facade.Advance(Time.deltaTime);
        }

        /// <summary>
        /// SPEC-energy.md §5.4: pause-resume catch-up, using memory (_pausedAtUnixMs) not
        /// the save file — independent of SaveController's own OnApplicationPause on the
        /// same GameObject, the two do not order-depend. Unlike cold boot, subscribers
        /// ARE live here; SimulationFacade.CatchUp fires CatchUpStarted/CatchUpCompleted
        /// around the advance so UIRootController can suppress per-post events and
        /// resync the feed once (§5.4).
        /// </summary>
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _pausedAtUnixMs = _nowUnixMs();
                return;
            }

            if (!IsSessionActive || _pausedAtUnixMs <= 0) return;

            long elapsed = _nowUnixMs() - _pausedAtUnixMs;
            _pausedAtUnixMs = 0;
            LastCatchUp = Facade.CatchUp(elapsed);
        }

#if UNITY_EDITOR
        /// <summary>Gate-evidence hook: overrides the wall clock used by cold-boot and
        /// pause-resume catch-up so a synthetic elapsed time can be injected without a
        /// real wait. Compiled out of every non-editor build.</summary>
        public void DebugSetNowUnixMs(Func<long> nowUnixMs) => _nowUnixMs = nowUnixMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

        /// <summary>Gate-evidence hook mirroring UIRootController's DebugForce* precedent:
        /// OnApplicationPause is an engine-invoked message the editor cannot dispatch
        /// synthetically on demand, so this calls the identical handler.</summary>
        public void DebugSimulateApplicationPause(bool pauseStatus) => OnApplicationPause(pauseStatus);
#endif
    }
}
