using System;

namespace Game.Presentation.Flow
{
    public sealed class FlowStateMachine
    {
        public IFlowState Current { get; private set; }

        public event Action<IFlowState> StateChanged;

        public void ChangeState(IFlowState next)
        {
            Current?.Exit();
            Current = next;
            Current?.Enter();
            StateChanged?.Invoke(Current);
        }

        public void Tick(float deltaTime)
        {
            Current?.Tick(deltaTime);
        }
    }
}
