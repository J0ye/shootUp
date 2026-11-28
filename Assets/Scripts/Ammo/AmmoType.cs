using System.Text;
using UnityEngine;

public enum AmmoKind
{
    /// <summary>Fires one projectile.</summary>
    Projectile,
    /// <summary>Fires several projectiles at once in a small fan.</summary>
    Burst,
    /// <summary>Immediately fires (and uses up) the next entries in the magazine.</summary>
    MultiShot,
    /// <summary>Spawns a shield in front of the ship that absorbs the next hit.</summary>
    Shield,
    /// <summary>Grants progress points.</summary>
    Point,
    /// <summary>Fires several projectiles straight ahead, one after another.</summary>
    RapidFire,
    /// <summary>Shortens the fire delay of the next few projectile shots.</summary>
    Overdrive,
    /// <summary>Doubles the damage of the next projectile shot. Stacks: two in a row = x4.</summary>
    DoubleDamage,
    /// <summary>Repairs health, then removes itself from the magazine for good.</summary>
    Repair,
}

/// <summary>
/// One kind of magazine entry. Projectile kinds spawn a projectile prefab;
/// the "extra" kinds trigger an effect instead.
/// </summary>
[CreateAssetMenu(menuName = "DeckShoot/Ammo Type", fileName = "Ammo")]
public class AmmoType : ScriptableObject
{
    [Header("Shop & UI")]
    public string displayName = "Ammo";
    [TextArea] public string description;
    [Tooltip("Shown on the ammo box in the ammo view, the magazine HUD and the shop.")]
    public Sprite icon;
    [Min(0)] public int price = 1;
    [Tooltip("Extra (effect) ammo only appears in shops after the first one.")]
    public bool isExtra;

    [Header("Behaviour")]
    public AmmoKind kind = AmmoKind.Projectile;
    [Tooltip("Seconds after the previous shot before this entry fires automatically.")]
    public float fireDelay = 0.3f;

    [Header("Projectile / Burst / Rapid fire")]
    public Projectile projectilePrefab;
    public int damage = 10;
    public float speed = 16f;
    [Min(1)] public int burstCount = 4;
    [Tooltip("Burst: total fan angle in degrees.")]
    public float burstSpread = 24f;
    [Tooltip("Rapid fire: seconds between the individual shots.")]
    public float rapidInterval = 0.1f;
    [Tooltip("If > 0: on impact the projectile explodes and deals this much to every other entity on screen.")]
    public int splashDamage;
    [Tooltip("Reloads until this entry is loaded again after firing. 1 = every magazine, 2 = skips one magazine.")]
    [Min(1)] public int reloadsToReturn = 1;

    [Header("Multi-shot")]
    [Min(1)] public int multiShotCount = 2;

    [Header("Point")]
    [Min(1)] public int pointAmount = 1;

    [Header("Repair")]
    [Tooltip("Health restored (10 = one cog).")]
    public int healAmount = 10;
    [Tooltip("Removed from the magazine for good once fired.")]
    public bool removeAfterUse;

    [Header("Overdrive")]
    [Min(1)] public int overdriveShots = 3;
    public float overdriveReduction = 0.1f;

    public bool SpawnsProjectiles =>
        kind == AmmoKind.Projectile || kind == AmmoKind.Burst || kind == AmmoKind.RapidFire;

    /// <summary>Hover text for the ammo view and the shop.</summary>
    public string GetTooltip()
    {
        var sb = new StringBuilder();
        sb.Append(displayName.ToUpperInvariant());
        if (isExtra) sb.Append("  (extra)");
        sb.Append('\n').Append(description);
        switch (kind)
        {
            case AmmoKind.Projectile:
                sb.Append("\n").Append(damage).Append(" damage per hit.");
                if (splashDamage > 0)
                    sb.Append("\nExplodes on impact: ").Append(splashDamage).Append(" damage to every other entity on screen.");
                break;
            case AmmoKind.Burst:
                sb.Append("\n").Append(burstCount).Append(" shots in a fan, ").Append(damage).Append(" damage each.");
                break;
            case AmmoKind.RapidFire:
                sb.Append("\n").Append(burstCount).Append(" shots straight ahead, ").Append(rapidInterval.ToString("0.0#"))
                  .Append(" s apart, ").Append(damage).Append(" damage each.");
                break;
            case AmmoKind.DoubleDamage:
                sb.Append("\nSeveral before one shot stack: x2, x4, x8 ...");
                break;
        }
        sb.Append("\nFires ").Append(fireDelay.ToString("0.0#")).Append(" s after the previous shot.");
        if (removeAfterUse) sb.Append("\nSingle use: removed from your list once fired.");
        if (reloadsToReturn > 1)
            sb.Append("\nAfter firing it sits out ").Append(reloadsToReturn - 1).Append(reloadsToReturn == 2 ? " magazine." : " magazines.");
        return sb.ToString();
    }
}
