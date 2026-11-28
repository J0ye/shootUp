using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Player health. Touching an asteroid or enemy damages both sides; enemy shots
/// damage the player. An active shield absorbs the next hit instead.
/// After any hit the player blinks and is briefly invulnerable.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 30;
    [Tooltip("Damage dealt to both the player and the obstacle when they collide.")]
    public int contactDamage = 10;
    [Tooltip("Seconds of invulnerability after taking a hit.")]
    public float invulnerableTime = 1f;
    public float blinkInterval = 0.08f;
    public ShieldController shield;

    [Tooltip("Called with the new health value whenever it changes.")]
    public UnityEvent<int> onHealthChanged = new UnityEvent<int>();
    public UnityEvent onDied = new UnityEvent();

    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    public bool IsInvulnerable => Time.time < _invulnerableUntil;

    SpriteRenderer _renderer;
    float _invulnerableUntil;
    Coroutine _blink;

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        CurrentHealth = maxHealth;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var target = other.GetComponentInParent<TargetEntity>();
        if (target == null || target.IsDestroyed || IsDead || IsInvulnerable) return;

        target.TakeDamage(contactDamage, byPlayerShot: false);
        TakeDamage(contactDamage);
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || IsInvulnerable) return;

        if (shield != null && shield.IsActive)
        {
            shield.Absorb();
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        onHealthChanged.Invoke(CurrentHealth);

        if (IsDead)
        {
            onDied.Invoke();
            gameObject.SetActive(false);
            return;
        }
        GrantInvulnerability();
    }

    /// <summary>Restores health, up to <see cref="maxHealth"/>.</summary>
    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        onHealthChanged.Invoke(CurrentHealth);
    }

    /// <summary>Blink and ignore hits for <see cref="invulnerableTime"/>.</summary>
    public void GrantInvulnerability()
    {
        _invulnerableUntil = Time.time + invulnerableTime;
        if (_blink != null) StopCoroutine(_blink);
        _blink = StartCoroutine(Blink());
    }

    IEnumerator Blink()
    {
        while (IsInvulnerable)
        {
            _renderer.enabled = !_renderer.enabled;
            yield return new WaitForSeconds(blinkInterval);
        }
        _renderer.enabled = true;
        _blink = null;
    }
}
