using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Rainbow diamond dropped by destroyed entities. Spins around Z and drifts
/// down; the player has to fly into it to collect it and get the points.
/// </summary>
[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class Collectable : MonoBehaviour
{
    /// <summary>Every diamond currently in the scene.</summary>
    public static readonly HashSet<Collectable> Active = new HashSet<Collectable>();

    public int points = 1;
    public float fallSpeed = 1.2f;
    [Tooltip("Degrees per second around Z.")]
    public float spinSpeed = 200f;
    [Tooltip("How far the drops scatter from where the entity died.")]
    public float scatterRadius = 0.6f;

    bool _collected;
    Renderer _renderer;

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
    }

    void Start()
    {
        transform.Rotate(0f, 0f, Random.Range(0f, 360f));
        var offset = Random.insideUnitCircle * scatterRadius;
        transform.DOMove(transform.position + (Vector3)offset, 0.25f).SetEase(Ease.OutQuad).SetLink(gameObject);
        transform.localScale = Vector3.zero;
        transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    void Update()
    {
        if (_collected) return;
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        transform.position += Vector3.down * fallSpeed * Time.deltaTime;

        var cam = Camera.main;
        if (cam != null && _renderer.bounds.max.y < cam.transform.position.y - cam.orthographicSize)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected || other.GetComponent<PlayerHealth>() == null) return;
        Collect();
    }

    /// <summary>Awards the points and pops the diamond.</summary>
    public void Collect()
    {
        if (_collected) return;
        _collected = true;
        Active.Remove(this); // no longer counts toward the spawn limit while it pops
        if (GameProgress.Instance != null) GameProgress.Instance.AddPoints(points);
        GetComponent<Collider2D>().enabled = false;
        transform.DOKill();
        transform.DOScale(1.6f, 0.12f).SetUpdate(true).SetLink(gameObject).OnComplete(() => Destroy(gameObject));
    }
}
