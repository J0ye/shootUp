using UnityEngine;

/// <summary>
/// Moves the object down the screen at a constant speed and destroys it once it
/// has fully left the bottom of the view.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class DownwardMover : MonoBehaviour
{
    [Tooltip("World units per second.")]
    public float speed = 2.5f;

    Rigidbody2D _body;
    Renderer _renderer;

    void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _renderer = GetComponent<Renderer>();
    }

    void Start()
    {
        _body.velocity = Vector2.down * speed;
    }

    void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        float viewBottom = cam.transform.position.y - cam.orthographicSize;
        float top = _renderer != null ? _renderer.bounds.max.y : transform.position.y;
        if (top < viewBottom) Destroy(gameObject);
    }
}
