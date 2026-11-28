using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the current <see cref="GameState"/> and the references states need.
/// Starts in <see cref="GameplayState"/>.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    /// <summary>True while the ship may move and shoot.</summary>
    public static bool GameplayInputAllowed => Instance == null || (Instance.Current != null && Instance.Current.AllowsGameplayInput);

    public KeyCode ammoViewKey = KeyCode.H;

    [Header("References")]
    public GameProgress progress;
    public PlayerHealth player;
    public SpawnDirector spawner;
    public AmmoView ammoView;
    public ShopView shopView;
    public GameOverScreen gameOverScreen;

    public GameState Current { get; private set; }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void OnEnable()
    {
        if (player != null) player.onDied.AddListener(OnPlayerDied);
    }

    void OnDisable()
    {
        if (player != null) player.onDied.RemoveListener(OnPlayerDied);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        ChangeState(new GameplayState(this));
    }

    void Update()
    {
        Current?.Tick();
    }

    public void ChangeState(GameState next)
    {
        Current?.Exit();
        Current = next;
        Current?.Enter();
    }

    /// <summary>Leaves a pause-type state (ammo view, shop) back to gameplay.</summary>
    public void ResumeGameplay()
    {
        if (Current is PausedState || Current is ShopState)
            ChangeState(new GameplayState(this));
    }

    /// <summary>
    /// Leaves the shop for good: counts it as completed and opens the ammo view
    /// so the new boxes can be arranged before play resumes.
    /// </summary>
    public void FinishShop()
    {
        if (!(Current is ShopState)) return;
        if (progress != null) progress.CompleteShop();
        ChangeState(new PausedState(this));
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnPlayerDied()
    {
        ChangeState(new GameOverState(this));
    }
}
