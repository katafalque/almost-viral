using Game.Core.Creation;
using Game.Presentation.Views;

namespace Game.Presentation.Flow
{
    /// <summary>
    /// Stage 1 of the 3-stage creation flow (SPEC-content-creation.md §3/§10):
    /// topic + format pick, trend visible, live affinity/Freshness readout.
    /// Replaces the retired TopicSelectFlowState. Opens the session via
    /// Facade.BeginCreation(); the topic/format choice is speculative (re-callable
    /// via TrySetConcept) until CommitCreationStage locks it into Production.
    /// </summary>
    public sealed class ConceptFlowState : IFlowState
    {
        private readonly UIRootController _ctrl;
        private CreationSession _session;
        private string _selectedTopicId = "";
        private string _selectedFormatId = "";

        public ConceptFlowState(UIRootController ctrl)
        {
            _ctrl = ctrl;
        }

        public void Enter()
        {
            _session = _ctrl.Facade.BeginCreation();

            _ctrl.ConceptView.Bind(_ctrl.BuildConceptOptions(), _ctrl.Facade.Mastery?.SpecializationTopicId ?? "", _ctrl.Facade.Mastery?.SpecializationTier ?? 0);
            _ctrl.ConceptView.SetSelectedTopic("");
            _ctrl.ConceptView.SetSelectedFormat("");
            _ctrl.ConceptView.SetAffinityReadout("");
            _ctrl.ConceptView.SetFreshnessPrediction(0, "");
            _ctrl.ConceptView.SetCommitLabel(_ctrl.StageCostLabel(0));
            _ctrl.ConceptView.SetCommitEnabled(false);
            _ctrl.ConceptView.SetReachBonus(_ctrl.Facade.Events?.NextPostReachBonusPercent ?? 0);
            _ctrl.ConceptView.SetCostChip(Views.CreationStageLabels.RunningCostLabel(_session.CurrentCost));

            _ctrl.ShowScreen(ScreenKind.Concept);

            _ctrl.ConceptView.TopicPicked += OnTopicPicked;
            _ctrl.ConceptView.FormatPicked += OnFormatPicked;
            _ctrl.ConceptView.CommitClicked += OnCommitClicked;
            _ctrl.ConceptView.BackClicked += OnBackClicked;

            // SPEC-trends.md §5.1: rotation while the modal is open re-binds the grid
            // so the TRENDING chip moves live (mirrors the retired TopicSelectFlowState).
            _ctrl.Facade.TrendChanged += OnTrendChanged;
        }

        public void Exit()
        {
            _ctrl.ConceptView.TopicPicked -= OnTopicPicked;
            _ctrl.ConceptView.FormatPicked -= OnFormatPicked;
            _ctrl.ConceptView.CommitClicked -= OnCommitClicked;
            _ctrl.ConceptView.BackClicked -= OnBackClicked;
            _ctrl.Facade.TrendChanged -= OnTrendChanged;
        }

        public void Tick(float deltaTime)
        {
        }

        private void OnTopicPicked(string topicId)
        {
            _selectedTopicId = topicId;
            _session.TrySetConcept(_selectedTopicId, _selectedFormatId);
            RefreshSelection();
        }

        private void OnFormatPicked(string formatId)
        {
            _selectedFormatId = formatId;
            if (!string.IsNullOrEmpty(_selectedTopicId))
            {
                _session.TrySetConcept(_selectedTopicId, _selectedFormatId);
            }
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            _ctrl.ConceptView.SetSelectedTopic(_selectedTopicId);
            _ctrl.ConceptView.SetSelectedFormat(_selectedFormatId);
            _ctrl.ConceptView.SetCostChip(Views.CreationStageLabels.RunningCostLabel(_session.CurrentCost));

            bool committed = !string.IsNullOrEmpty(_session.TopicId);
            _ctrl.ConceptView.SetCommitEnabled(committed);

            if (committed)
            {
                string readout = _session.AffinityPermille > 1000 ? "SHINES"
                    : _session.AffinityPermille < 1000 ? "CLASHES"
                    : "-";
                _ctrl.ConceptView.SetAffinityReadout(readout);

                string label = _session.Freshness >= 9 ? "Fresh" : _session.Freshness >= 5 ? "Warm" : "Overdone";
                _ctrl.ConceptView.SetFreshnessPrediction(_session.Freshness, label);
            }
            else
            {
                _ctrl.ConceptView.SetAffinityReadout("");
                _ctrl.ConceptView.SetFreshnessPrediction(0, "");
            }
        }

        private void OnCommitClicked()
        {
            if (string.IsNullOrEmpty(_session.TopicId)) return;
            if (!_ctrl.Facade.CommitCreationStage()) return;

            _ctrl.PopClockChip();
            _ctrl.Machine.ChangeState(new ProductionFlowState(_ctrl));
        }

        private void OnBackClicked() => _ctrl.CancelCreationAndReturn();

        private void OnTrendChanged(string newTopicId, string previousTopicId)
        {
            _ctrl.ConceptView.Bind(_ctrl.BuildConceptOptions(), _ctrl.Facade.Mastery?.SpecializationTopicId ?? "", _ctrl.Facade.Mastery?.SpecializationTier ?? 0);
            RefreshSelection();
        }
    }
}
