using UnityEngine;

/// <summary>The player died. Shows the game over screen; the world keeps drifting behind it.</summary>
public class GameOverState : GameState
{
    public GameOverState(GameStateManager manager) : base(manager) { }

    public override void Enter()
    {
        Time.timeScale = 1f;
        if (Manager.spawner != null) Manager.spawner.enabled = false;
        if (Manager.gameOverScreen != null) Manager.gameOverScreen.Show();
    }
}
