using DG.Tweening;
using UnityEngine;

/// <summary>
/// Flies along its own "up" direction. Player projectiles damage TargetEntities;
/// enemy projectiles (<see cref="hitsPlayer"/>) damage the player or its shield.
/// Removed on hit or once it leaves the view.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [Tooltip("World units per second.")]
    public float speed = 16f;
    public int damage = 10;
    [Tooltip("Off: hits asteroids/enemies (player shot). On: hits the player (enemy shot).")]
    public bool hitsPlayer;

    [Header("Explosion (bomb)")]
    [Tooltip("If > 0: explodes on impact, dealing this to every other entity on screen (never the player).")]
    public int splashDamage;
    public GameObject explosionPrefab;
    public float shakeStrength = 0.25f;

    Rigidbody2D _body;
    bool _spent;

    void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        _body.velocity = transform.up * speed;
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float halfH = cam.orthographicSize + 1f, halfW = cam.orthographicSize * cam.aspect + 1f;
        Vector2 d = transform.position - cam.transform.position;
        if (Mathf.Abs(d.y) > halfH || Mathf.Abs(d.x) > halfW) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_spent) return;

        if (hitsPlayer)
        {
            var shield = other.GetComponent<ShieldController>();
            if (shield != null && shield.IsActive)
            {
                Spend();
                shield.Absorb();
                return;
            }
            var player = other.GetComponent<PlayerHealth>();
            if (player != null && !player.IsDead)
            {
                Spend();
                player.TakeDamage(damage);
            }
            return;
        }

        var target = other.GetComponentInParent<TargetEntity>();
        if (target == null || target.IsDestroyed) return;
        Spend();
        target.TakeDamage(damage, byPlayerShot: true);
        if (splashDamage > 0) Explode(target);
    }

    void Explode(TargetEntity directHit)
    {
        if (explosionPrefab != null) Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        var cam = Camera.main;
        if (cam == null) return;
        if (shakeStrength > 0f)
        {
            cam.transform.DOComplete(); // finish a running shake so the camera never drifts
            cam.transform.DOShakePosition(0.25f, new Vector3(shakeStrength, shakeStrength, 0f), 25);
        }

        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        foreach (var t in FindObjectsOfType<TargetEntity>())
        {
            if (t == directHit || t.IsDestroyed) continue;
            Vector2 d = (Vector2)t.transform.position - c;
            if (Mathf.Abs(d.x) <= halfW && Mathf.Abs(d.y) <= halfH)
                t.TakeDamage(splashDamage, byPlayerShot: true);
        }
    }

    void Spend()
    {
        _spent = true; // never hit two things in the same frame
        Destroy(gameObject);
    }
}
