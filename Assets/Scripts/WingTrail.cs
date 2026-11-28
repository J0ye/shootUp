using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Short streak behind a wingtip. The ship never really flies forward (the world
/// scrolls past it), so a TrailRenderer would stay invisible while hovering.
/// Instead, recorded points drift backward at <see cref="scrollSpeed"/>, which
/// gives a trail at rest and a curve when the ship moves sideways.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class WingTrail : MonoBehaviour
{
    [Tooltip("How long a point stays on the trail, in seconds.")]
    public float lifetime = 0.1f;
    [Tooltip("How fast old points drift backward (world units per second).")]
    public float scrollSpeed = 5f;

    struct Point { public Vector3 pos; public float age; }

    readonly List<Point> _points = new List<Point>();
    LineRenderer _line;
    Vector3[] _buffer = new Vector3[64];

    void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.useWorldSpace = true;
    }

    void OnEnable()
    {
        _points.Clear();
        if (_line != null) _line.positionCount = 0;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        for (int i = _points.Count - 1; i >= 0; i--)
        {
            var p = _points[i];
            p.age += dt;
            p.pos += Vector3.down * scrollSpeed * dt;
            if (p.age > lifetime) _points.RemoveAt(i);
            else _points[i] = p;
        }
        if (dt > 0f || _points.Count == 0)
            _points.Insert(0, new Point { pos = transform.position, age = 0f });
        else
            _points[0] = new Point { pos = transform.position, age = 0f }; // paused: follow the tip without growing

        if (_points.Count > _buffer.Length) _buffer = new Vector3[_points.Count * 2];
        for (int i = 0; i < _points.Count; i++) _buffer[i] = _points[i].pos;
        _line.positionCount = _points.Count;
        _line.SetPositions(_buffer);
    }
}
