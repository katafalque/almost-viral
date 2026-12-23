namespace Game.Presentation.Flow
{
    /// <summary>One state in the Home -> TopicSelect -> Creating -> ScorePreview -> Home
    /// screen flow (SPEC §6.1).</summary>
    public interface IFlowState
    {
        void Enter();
        void Exit();
        void Tick(float deltaTime);
    }
}
