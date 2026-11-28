using UnityEngine;

/// <summary>
/// Fires an arrow straight down every few seconds while on screen.
/// </summary>
public class EnemyShooter : MonoBehaviour
{
    public Projectile projectilePrefab;
    [Tooltip("Random delay between shots, in seconds.")]
    public Vector2 fireInterval = new Vector2(1.4f, 2.8f);
    public int damage = 10;
    public float projectileSpeed = 7f;

    SpriteRenderer _renderer;
    float _nextShot;

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        _nextShot = Time.time + Random.Range(fireInterval.x, fireInterval.y);
    }

    void Update()
    {
        if (Time.time < _nextShot || projectilePrefab == null) return;
        _nextShot = Time.time + Random.Range(fireInterval.x, fireInterval.y);
        if (IsOnScreen()) Fire();
    }

    void Fire()
    {
        float bottom = _renderer != null ? _renderer.bounds.min.y : transform.position.y;
        var pos = new Vector3(transform.position.x, bottom, 0f);
        // Rotated 180 degrees: the projectile flies along its "up", i.e. straight down. Ignores the enemy's bank.
        var proj = Instantiate(projectilePrefab, pos, Quaternion.Euler(0f, 0f, 180f));
        proj.hitsPlayer = true;
        proj.damage = damage;
        proj.speed = projectileSpeed;
    }

    bool IsOnScreen()
    {
        var cam = Camera.main;
        if (cam == null) return false;
        Vector2 d = transform.position - cam.transform.position;
        return Mathf.Abs(d.y) < cam.orthographicSize && Mathf.Abs(d.x) < cam.orthographicSize * cam.aspect;
    }
}
