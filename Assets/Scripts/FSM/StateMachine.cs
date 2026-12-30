using UnityEngine;

public class StateMachine
{
    public IState currentState { get; private set; }

    private readonly bool logTransitions;

    public StateMachine(bool logTransitions = false)
    {
        this.logTransitions = logTransitions;
    }

    public void ChangeState(IState newState)
    {
        if (newState == null || newState == currentState) return;

        if (logTransitions)
        {
            string previousName = currentState != null ? currentState.GetType().Name : "None";
            Debug.Log($"[FSM] {previousName} -> {newState.GetType().Name}");
        }

        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    public void Tick()
    {
        currentState?.Tick();
    }
}
