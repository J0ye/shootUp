using DG.Tweening;
using UnityEngine;

/// <summary>
/// Blue shield in front of the ship that absorbs the next hit. Only one can be
/// up at a time. Has its own kinematic Rigidbody2D so its trigger callbacks stay
/// separate from the ship's.
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class ShieldController : MonoBehaviour
{
    public PlayerHealth player;
    public float popDuration = 0.18f;

    public bool IsActive { get; private set; }

    Vector3 _baseScale;
    Collider2D _collider;
    SpriteRenderer _renderer;

    void Awake()
    {
        _baseScale = transform.localScale;
        _collider = GetComponent<Collider2D>();
        _renderer = GetComponent<SpriteRenderer>();
        SetVisible(false);
    }

    /// <summary>Raises the shield. Returns false (and does nothing) if one is already up.</summary>
    public bool TryActivate()
    {
        if (IsActive) return false;
        IsActive = true;
        SetVisible(true);
        transform.DOKill();
        transform.localScale = Vector3.zero;
        transform.DOScale(_baseScale, popDuration).SetEase(Ease.OutBack).SetLink(gameObject);
        return true;
    }

    /// <summary>Takes a hit for the player and breaks.</summary>
    public void Absorb()
    {
        if (!IsActive) return;
        IsActive = false;
        _collider.enabled = false;
        if (player != null) player.GrantInvulnerability(); // whatever hit the shield may still graze the ship
        transform.DOKill();
        transform.DOScale(_baseScale * 1.4f, 0.15f).SetLink(gameObject);
        _renderer.DOFade(0f, 0.15f).SetLink(gameObject).OnComplete(() => SetVisible(false));
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsActive) return;
        var target = other.GetComponentInParent<TargetEntity>();
        if (target == null || target.IsDestroyed) return;
        target.TakeDamage(player != null ? player.contactDamage : 10, byPlayerShot: false);
        Absorb();
    }

    void SetVisible(bool visible)
    {
        _renderer.enabled = visible;
        _collider.enabled = visible;
        var c = _renderer.color; c.a = 1f; _renderer.color = c;
        transform.localScale = _baseScale;
    }
}
