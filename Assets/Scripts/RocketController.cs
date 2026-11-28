using DG.Tweening;
using UnityEngine;

/// <summary>
/// Moves the rocket with WASD / arrow keys and keeps every visible pixel of the
/// sprite inside the orthographic camera's view. Starts at the bottom center.
/// Tilts (around Z only) toward its horizontal movement, and squashes on Y
/// while reversing.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class RocketController : MonoBehaviour
{
    [Tooltip("Camera whose view the rocket is confined to. Defaults to Camera.main.")]
    public Camera targetCamera;

    [Tooltip("Movement speed in world units per second.")]
    public float speed = 6f;

    [Tooltip("Starting gap between the rocket and the bottom of the view, in world units.")]
    public float startBottomPadding = 0.5f;

    [Header("Tilt")]
    [Tooltip("Maximum tilt in degrees when moving sideways.")]
    public float maxTiltAngle = 18f;
    [Tooltip("How quickly the rocket reaches its target tilt (smaller = snappier).")]
    public float tiltSmoothTime = 0.08f;

    [Header("Squash & stretch (DOTween)")]
    [Tooltip("Y scale while moving forwards.")]
    public float forwardScaleY = 1.15f;
    [Tooltip("Y scale while moving backwards.")]
    public float reverseScaleY = 0.8f;
    [Tooltip("Time to reach the stretched/squashed scale.")]
    public float squashDuration = 0.12f;
    [Tooltip("Time to spring back to normal scale.")]
    public float unsquashDuration = 0.2f;

    enum Thrust { None, Forward, Reverse }

    SpriteRenderer _renderer;
    float _baseScaleY;
    float _tilt, _tiltVelocity;
    Thrust _thrust;
    Tween _squashTween;

    Camera Cam => targetCamera != null ? targetCamera : Camera.main;

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _baseScaleY = transform.localScale.y;
    }

    void Start()
    {
        var cam = Cam;
        if (cam == null) return;
        GetViewBounds(cam, out var min, out _);
        var p = transform.position;
        p.x = cam.transform.position.x;
        p.y = min.y + startBottomPadding + (p.y - _renderer.bounds.min.y);
        transform.position = p;
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))  input.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))  input.y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))    input.y += 1f;
        if (input.sqrMagnitude > 1f) input.Normalize(); // no faster diagonals

        transform.position += (Vector3)(input * speed * Time.deltaTime);

        bool reversing = input.y < 0f;
        SetThrust(input.y > 0f ? Thrust.Forward : reversing ? Thrust.Reverse : Thrust.None);

        // Tilt toward horizontal movement (right = clockwise = negative Z), none while reversing.
        float targetTilt = (reversing || input.x == 0f) ? 0f : -Mathf.Sign(input.x) * maxTiltAngle;
        _tilt = Mathf.SmoothDampAngle(_tilt, targetTilt, ref _tiltVelocity, tiltSmoothTime);
        transform.rotation = Quaternion.Euler(0f, 0f, _tilt);
    }

    // Stretch on Y going forwards, squash going backwards, spring back when neither.
    void SetThrust(Thrust thrust)
    {
        if (thrust == _thrust) return;
        _thrust = thrust;

        _squashTween?.Kill();
        switch (thrust)
        {
            case Thrust.Forward:
                _squashTween = transform.DOScaleY(_baseScaleY * forwardScaleY, squashDuration).SetEase(Ease.OutQuad);
                break;
            case Thrust.Reverse:
                _squashTween = transform.DOScaleY(_baseScaleY * reverseScaleY, squashDuration).SetEase(Ease.OutQuad);
                break;
            default:
                _squashTween = transform.DOScaleY(_baseScaleY, unsquashDuration).SetEase(Ease.OutBack);
                break;
        }
        _squashTween.SetLink(gameObject);
    }

    void LateUpdate()
    {
        var cam = Cam;
        if (cam == null || !cam.orthographic) return;
        GetViewBounds(cam, out var viewMin, out var viewMax);

        // Offsets from the pivot to the sprite's edges (bounds already include tilt and squash),
        // so no visible pixel can leave the view.
        var pos = transform.position;
        var b = _renderer.bounds;
        float left = pos.x - b.min.x, right = b.max.x - pos.x;
        float down = pos.y - b.min.y, up = b.max.y - pos.y;

        // Clamping per axis means blocked directions stop while the others keep moving.
        pos.x = Mathf.Clamp(pos.x, viewMin.x + left, viewMax.x - right);
        pos.y = Mathf.Clamp(pos.y, viewMin.y + down, viewMax.y - up);
        transform.position = pos;
    }

    static void GetViewBounds(Camera cam, out Vector2 min, out Vector2 max)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        min = new Vector2(c.x - halfW, c.y - halfH);
        max = new Vector2(c.x + halfW, c.y + halfH);
    }
}
