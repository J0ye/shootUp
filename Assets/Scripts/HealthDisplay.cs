using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the player's health as a row of cog icons, each worth an equal share of
/// max health (30 health / 3 cogs = 10 per cog). Lost cogs turn black.
/// </summary>
public class HealthDisplay : MonoBehaviour
{
    public PlayerHealth player;
    [Tooltip("Icons left to right.")]
    public Image[] cogs;
    public Color fullColor = Color.white;  // white = the sprite's own grey
    public Color lostColor = Color.black;

    void OnEnable()
    {
        if (player != null) player.onHealthChanged.AddListener(Refresh);
    }

    void OnDisable()
    {
        if (player != null) player.onHealthChanged.RemoveListener(Refresh);
    }

    void Start()
    {
        if (player != null) Refresh(player.CurrentHealth);
    }

    void Refresh(int health)
    {
        if (cogs.Length == 0 || player == null) return;
        float perCog = (float)player.maxHealth / cogs.Length;
        for (int i = 0; i < cogs.Length; i++)
            if (cogs[i] != null) cogs[i].color = health > i * perCog ? fullColor : lostColor;
    }
}
