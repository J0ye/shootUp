/// <summary>
/// Base class for every game state. The <see cref="GameStateManager"/> owns the
/// current state and calls Enter / Tick / Exit.
/// </summary>
public abstract class GameState
{
    protected readonly GameStateManager Manager;

    protected GameState(GameStateManager manager)
    {
        Manager = manager;
    }

    /// <summary>True if the ship may move and shoot in this state.</summary>
    public virtual bool AllowsGameplayInput => false;

    public virtual void Enter() { }
    public virtual void Tick() { }
    public virtual void Exit() { }

    public override string ToString() => GetType().Name;
}
