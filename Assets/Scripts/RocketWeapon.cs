using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fires the magazine automatically: each entry fires once its own fire delay
/// has passed since the previous shot, then the next entry is up.
/// Projectiles spawn at the ship's tip, fly straight up regardless of tilt and
/// never collide with the ship. Ejects a shell per projectile shot and a spent
/// clip when the magazine runs dry.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class RocketWeapon : MonoBehaviour
{
    public AmmoMagazine magazine;
    public ShieldController shield;
    [Tooltip("Ejects the current entry: it is skipped until the next reload.")]
    public KeyCode ejectKey = KeyCode.R;
    [Tooltip("Delay between the shots released by a multi-shot entry.")]
    public float multiShotDelay = 0.09f;
    [Tooltip("No entry fires faster than this, even with overdrive.")]
    public float minFireDelay = 0.05f;

    [Header("Juice")]
    [Tooltip("Right-hand shell ejector.")]
    public ParticleSystem shellEjector;
    [Tooltip("Left-hand shell ejector; shots alternate between the two sides.")]
    public ParticleSystem shellEjectorLeft;
    [Tooltip("Smoke puffs at the ejection ports (right, left).")]
    public ParticleSystem ejectPuff;
    public ParticleSystem ejectPuffLeft;
    [Min(1)] public int shellsPerShot = 2;
    public ParticleSystem clipEjector;

    [Tooltip("Tint for projectiles boosted by Double Damage.")]
    public Color boostedTint = new Color(1f, 0.35f, 0.3f);

    /// <summary>Projectile shots left that get the overdrive bonus.</summary>
    public int OverdriveShots { get; private set; }
    /// <summary>Damage multiplier waiting for the next projectile shot (x2 per Double Damage used).</summary>
    public int PendingDamageMultiplier { get; private set; } = 1;

    SpriteRenderer _renderer;
    PlayerHealth _health;
    Collider2D[] _ownColliders;
    float _sinceLastShot;
    float _overdriveReduction;
    bool _ejectLeft;

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _health = GetComponent<PlayerHealth>();
        _ownColliders = GetComponents<Collider2D>();
    }

    void OnEnable()
    {
        if (magazine == null) return;
        magazine.ReloadStarted += OnReloadStarted;
        magazine.Ejected += OnEjected;
    }

    void OnDisable()
    {
        if (magazine == null) return;
        magazine.ReloadStarted -= OnReloadStarted;
        magazine.Ejected -= OnEjected;
    }

    void Update()
    {
        if (!GameStateManager.GameplayInputAllowed || magazine == null) return;

        if (Input.GetKeyDown(ejectKey)) magazine.EjectCurrent();

        var next = magazine.Peek();
        if (next == null)
        {
            _sinceLastShot = 0f; // the first entry after a reload waits its full delay
            return;
        }

        _sinceLastShot += Time.deltaTime;
        if (_sinceLastShot >= EffectiveDelay(next))
        {
            _sinceLastShot = 0f;
            FireNext();
        }
    }

    public float EffectiveDelay(AmmoType ammo)
    {
        float delay = ammo.fireDelay;
        if (ammo.SpawnsProjectiles && OverdriveShots > 0) delay -= _overdriveReduction;
        return Mathf.Max(minFireDelay, delay);
    }

    /// <summary>Fires the current entry right away and moves to the next one.</summary>
    public void FireNext()
    {
        if (magazine == null || !magazine.TryTake(out var ammo)) return;

        // Resolve multi-shot chains now (they use up entries immediately), fire them over a few frames.
        var shots = new List<AmmoType>();
        Collect(ammo, shots);
        magazine.ReloadIfEmpty();

        if (shots.Count > 0) Fire(shots[0]);
        if (shots.Count > 1) StartCoroutine(FireDelayed(shots));
    }

    void Collect(AmmoType ammo, List<AmmoType> shots)
    {
        if (ammo.kind != AmmoKind.MultiShot)
        {
            shots.Add(ammo);
            return;
        }
        for (int i = 0; i < ammo.multiShotCount; i++)
            if (magazine.TryTake(out var next)) Collect(next, shots);
    }

    IEnumerator FireDelayed(List<AmmoType> shots)
    {
        for (int i = 1; i < shots.Count; i++)
        {
            yield return new WaitForSeconds(multiShotDelay);
            Fire(shots[i]);
        }
    }

    void Fire(AmmoType ammo)
    {
        int multiplier = 1;
        if (ammo.SpawnsProjectiles)
        {
            if (OverdriveShots > 0) OverdriveShots--;
            // The whole shot (every pellet of a burst / rapid fire) gets the stacked bonus, then it is used up.
            multiplier = PendingDamageMultiplier;
            PendingDamageMultiplier = 1;
        }

        switch (ammo.kind)
        {
            case AmmoKind.Projectile:
                SpawnProjectile(ammo, 0f, multiplier);
                EjectShell();
                break;
            case AmmoKind.Burst:
                for (int i = 0; i < ammo.burstCount; i++)
                {
                    float t = ammo.burstCount == 1 ? 0.5f : i / (ammo.burstCount - 1f);
                    SpawnProjectile(ammo, Mathf.Lerp(ammo.burstSpread * 0.5f, -ammo.burstSpread * 0.5f, t), multiplier);
                }
                EjectShell();
                break;
            case AmmoKind.RapidFire:
                StartCoroutine(RapidFire(ammo, multiplier));
                break;
            case AmmoKind.DoubleDamage:
                PendingDamageMultiplier *= 2;
                break;
            case AmmoKind.Repair:
                if (_health != null) _health.Heal(ammo.healAmount); // the magazine already removed the slot
                break;
            case AmmoKind.Shield:
                if (shield != null) shield.TryActivate(); // already up -> skipped
                break;
            case AmmoKind.Point:
                if (GameProgress.Instance != null) GameProgress.Instance.AddPoints(ammo.pointAmount);
                break;
            case AmmoKind.Overdrive:
                OverdriveShots += ammo.overdriveShots;
                _overdriveReduction = ammo.overdriveReduction;
                break;
        }
    }

    IEnumerator RapidFire(AmmoType ammo, int multiplier)
    {
        for (int i = 0; i < ammo.burstCount; i++)
        {
            if (i > 0) yield return new WaitForSeconds(ammo.rapidInterval);
            SpawnProjectile(ammo, 0f, multiplier);
            EjectShell();
        }
    }

    void SpawnProjectile(AmmoType ammo, float angle, int damageMultiplier)
    {
        if (ammo.projectilePrefab == null) return;

        // Tip of the ship = top-center of its sprite, following the current tilt/squash.
        var tip = transform.TransformPoint(new Vector3(0f, _renderer.sprite.bounds.max.y, 0f));
        var projRenderer = ammo.projectilePrefab.GetComponent<SpriteRenderer>();
        float halfHeight = projRenderer != null && projRenderer.sprite != null
            ? projRenderer.sprite.bounds.extents.y * ammo.projectilePrefab.transform.localScale.y
            : 0f;
        var spawnPos = new Vector3(tip.x, tip.y + halfHeight, transform.position.z);

        // Rotation only comes from the burst fan, never from the ship's tilt.
        var proj = Instantiate(ammo.projectilePrefab, spawnPos, Quaternion.Euler(0f, 0f, angle));
        proj.damage = ammo.damage * damageMultiplier;
        proj.splashDamage = ammo.splashDamage * damageMultiplier;
        proj.speed = ammo.speed;
        proj.hitsPlayer = false;
        if (damageMultiplier > 1)
        {
            // Boosted shots read as such: red tint, a bit bigger the more they are boosted.
            var sr = proj.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = boostedTint;
            proj.transform.localScale *= 1f + 0.15f * Mathf.Log(damageMultiplier, 2f);
        }
        foreach (var projCol in proj.GetComponents<Collider2D>())
            foreach (var own in _ownColliders)
                Physics2D.IgnoreCollision(projCol, own);
    }

    void EjectShell()
    {
        // Alternate sides; each shot throws a few shells and a little smoke puff.
        _ejectLeft = !_ejectLeft && shellEjectorLeft != null;
        var shells = _ejectLeft ? shellEjectorLeft : shellEjector;
        var puff = _ejectLeft ? ejectPuffLeft : ejectPuff;
        if (shells != null) shells.Emit(shellsPerShot);
        if (puff != null) puff.Emit(4);
    }

    void OnReloadStarted()
    {
        if (clipEjector != null) clipEjector.Emit(1);
    }

    void OnEjected()
    {
        // An ejected round pops out like a spent shell.
        EjectShell();
    }
}
