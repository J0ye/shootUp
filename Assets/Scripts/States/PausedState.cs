using UnityEngine;

/// <summary>Game paused with the ammo view open. H (or Escape) resumes.</summary>
public class PausedState : GameState
{
    public PausedState(GameStateManager manager) : base(manager) { }

    public override void Enter()
    {
        Time.timeScale = 0f;
        if (Manager.ammoView != null) Manager.ammoView.Open();
    }

    public override void Tick()
    {
        if (Input.GetKeyDown(Manager.ammoViewKey) || Input.GetKeyDown(KeyCode.Escape))
            Manager.ChangeState(new GameplayState(Manager));
    }

    public override void Exit()
    {
        if (Manager.ammoView != null) Manager.ammoView.Close();
    }
}
