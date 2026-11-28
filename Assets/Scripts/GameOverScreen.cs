using UnityEngine;

/// <summary>The game over panel. Shown by <see cref="GameOverState"/>.</summary>
public class GameOverScreen : MonoBehaviour
{
    [Tooltip("The panel to show on game over. Hidden at start.")]
    public GameObject panel;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Show()
    {
        if (panel != null) panel.SetActive(true);
    }

    /// <summary>Hooked up to the Restart button.</summary>
    public void Restart()
    {
        if (GameStateManager.Instance != null) GameStateManager.Instance.RestartGame();
    }
}
