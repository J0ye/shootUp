using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Something that can be damaged: asteroids and enemies. Flashes when hit and
/// destroys itself at zero health, dropping one collectable diamond per point
/// it is worth.
/// </summary>
public class TargetEntity : MonoBehaviour
{
    [FormerlySerializedAs("maxHits")]
    [Min(1)] public int maxHealth = 10;
    [Tooltip("Diamonds (= points) dropped when destroyed.")]
    public int pointsOnKill = 1;
    public Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
    public float hitFlashDuration = 0.08f;

    public int Health { get; private set; }
    public bool IsDestroyed => Health <= 0;

    SpriteRenderer _renderer;
    Color _baseColor;

    void Awake()
    {
        Health = maxHealth;
        _renderer = GetComponent<SpriteRenderer>();
        if (_renderer != null) _baseColor = _renderer.color;
    }

    /// <summary>Applies damage. Returns true if this destroyed the target.</summary>
    public bool TakeDamage(int damage, bool byPlayerShot)
    {
        if (IsDestroyed || damage <= 0) return false;

        Health -= damage;
        if (IsDestroyed)
        {
            if (GameProgress.Instance != null)
                GameProgress.Instance.DropCollectables(transform.position, pointsOnKill);
            Destroy(gameObject);
            return true;
        }

        if (_renderer != null)
        {
            StopAllCoroutines();
            StartCoroutine(Flash());
        }
        return false;
    }

    IEnumerator Flash()
    {
        _renderer.color = hitFlashColor;
        yield return new WaitForSeconds(hitFlashDuration);
        _renderer.color = _baseColor;
    }
}
