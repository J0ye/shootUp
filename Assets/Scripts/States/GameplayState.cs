using UnityEngine;

/// <summary>Normal play. H opens the ammo view; reaching a shop threshold opens the shop.</summary>
public class GameplayState : GameState
{
    public GameplayState(GameStateManager manager) : base(manager) { }

    public override bool AllowsGameplayInput => true;

    public override void Enter()
    {
        Time.timeScale = 1f;
    }

    public override void Tick()
    {
        if (Manager.progress != null && Manager.progress.ShopPending)
        {
            Manager.ChangeState(new ShopState(Manager));
            return;
        }
        if (Input.GetKeyDown(Manager.ammoViewKey))
            Manager.ChangeState(new PausedState(Manager));
    }
}
