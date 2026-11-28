using UnityEngine;

/// <summary>
/// Flies a random path: enters from above, steers between random points in the
/// upper part of the view for a while, then leaves through the bottom.
/// Banks slightly toward its sideways movement.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyWanderer : MonoBehaviour
{
    public float speed = 2.2f;
    [Tooltip("How quickly the velocity turns toward the next waypoint.")]
    public float acceleration = 4f;
    [Tooltip("Seconds of wandering before heading off the bottom of the screen.")]
    public Vector2 wanderTime = new Vector2(8f, 13f);
    [Tooltip("Vertical band (0 = bottom, 1 = top of view) the waypoints are picked in.")]
    public Vector2 waypointBand = new Vector2(0.35f, 0.9f);
    public float maxBank = 20f;

    Rigidbody2D _body;
    Renderer _renderer;
    Vector2 _waypoint;
    float _leaveAt;
    bool _leaving;

    void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _renderer = GetComponent<Renderer>();
    }

    void Start()
    {
        _leaveAt = Time.time + Random.Range(wanderTime.x, wanderTime.y);
        PickWaypoint();
        _body.velocity = Vector2.down * speed;
    }

    void FixedUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;

        if (!_leaving && Time.time >= _leaveAt)
        {
            _leaving = true;
            float bottom = cam.transform.position.y - cam.orthographicSize - 2f;
            _waypoint = new Vector2(transform.position.x + Random.Range(-1.5f, 1.5f), bottom);
        }
        else if (!_leaving && Vector2.Distance(transform.position, _waypoint) < 0.3f)
        {
            PickWaypoint();
        }

        Vector2 desired = (_waypoint - (Vector2)transform.position).normalized * speed;
        _body.velocity = Vector2.MoveTowards(_body.velocity, desired, acceleration * Time.fixedDeltaTime);
        _body.MoveRotation(-_body.velocity.x / Mathf.Max(speed, 0.01f) * maxBank);
    }

    void Update()
    {
        if (!_leaving) return;
        var cam = Camera.main;
        if (cam == null) return;
        float viewBottom = cam.transform.position.y - cam.orthographicSize;
        float top = _renderer != null ? _renderer.bounds.max.y : transform.position.y;
        if (top < viewBottom) Destroy(gameObject);
    }

    void PickWaypoint()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        float inset = _renderer != null ? _renderer.bounds.extents.x + 0.2f : 0.8f;
        _waypoint = new Vector2(
            Random.Range(c.x - halfW + inset, c.x + halfW - inset),
            Mathf.Lerp(c.y - halfH, c.y + halfH, Random.Range(waypointBand.x, waypointBand.y)));
    }
}
