using UnityEngine;

/// <summary>
/// One parallax layer of stars scrolling from top to bottom. Stars that leave the
/// bottom of the view reappear above the top at a new random x position.
/// </summary>
public class StarLayer : MonoBehaviour
{
    public Sprite starSprite;
    public Camera targetCamera;

    [Min(1)] public int starCount = 30;
    [Tooltip("Scroll speed in world units per second.")]
    public float speed = 2f;
    public Color color = Color.white;
    [Tooltip("Star size in sprite pixels (scale multiplier for the 1px star sprite).")]
    [Min(1)] public int pixelSize = 1;
    public int sortingOrder = -10;

    Transform[] _stars;

    Camera Cam => targetCamera != null ? targetCamera : Camera.main;

    void Start()
    {
        var cam = Cam;
        if (cam == null || starSprite == null) return;
        GetViewBounds(cam, out var min, out var max);

        _stars = new Transform[starCount];
        for (int i = 0; i < starCount; i++)
        {
            var go = new GameObject("Star");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * pixelSize;
            go.transform.position = new Vector3(Random.Range(min.x, max.x), Random.Range(min.y, max.y), 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = starSprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            _stars[i] = go.transform;
        }
    }

    void Update()
    {
        var cam = Cam;
        if (_stars == null || cam == null) return;
        GetViewBounds(cam, out var min, out var max);

        float margin = pixelSize / starSprite.pixelsPerUnit;
        float dy = speed * Time.deltaTime;
        foreach (var s in _stars)
        {
            var p = s.position;
            p.y -= dy;
            if (p.y < min.y - margin)
            {
                p.y += (max.y - min.y) + 2f * margin;
                p.x = Random.Range(min.x, max.x);
            }
            s.position = p;
        }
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
