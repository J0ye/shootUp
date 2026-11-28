using UnityEngine;

/// <summary>
/// Spawns asteroids and enemies above the view at random intervals.
/// Before the first shop: only asteroids (every 5th one big). After each shop
/// enemies become more likely and asteroids rarer; shooters also get more common.
/// </summary>
public class SpawnDirector : MonoBehaviour
{
    public GameProgress progress;

    [Header("Asteroids")]
    public GameObject[] smallAsteroidPrefabs;
    public GameObject bigAsteroidPrefab;
    [Min(1)] public int smallBeforeBig = 4;

    [Header("Enemies")]
    public GameObject wandererPrefab;
    public GameObject shooterPrefab;

    [Header("Timing")]
    public float minInterval = 0.6f;
    public float maxInterval = 1.8f;

    [Header("Progression (index = shops completed, last value repeats)")]
    [Tooltip("Chance that a spawn is an asteroid instead of an enemy.")]
    public float[] asteroidChance = { 1f, 0.55f, 0.3f, 0.1f };
    [Tooltip("Chance that an enemy spawn is a shooter instead of a wanderer.")]
    public float[] shooterChance = { 0f, 0.3f, 0.45f, 0.6f, 0.7f };

    float _timer;
    int _smallSinceBig;

    void Start()
    {
        _timer = Random.Range(minInterval, maxInterval);
    }

    void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = Random.Range(minInterval, maxInterval);
        if (EnoughOnScreenForNextShop()) return;

        int shops = progress != null ? progress.ShopsCompleted : 0;
        var prefab = Random.value < Stage(asteroidChance, shops) ? NextAsteroid() : NextEnemy(shops);
        if (prefab != null) Spawn(prefab);
    }

    /// <summary>
    /// True if destroying everything alive (plus collecting the diamonds already
    /// dropped) would be enough points to open the next shop. No new spawns then.
    /// </summary>
    bool EnoughOnScreenForNextShop()
    {
        if (progress == null) return false;
        int potential = Collectable.Active.Count;
        foreach (var t in FindObjectsOfType<TargetEntity>())
            if (!t.IsDestroyed) potential += t.pointsOnKill;
        return potential >= progress.PointsToNextShop;
    }

    /// <summary>Removes every asteroid, enemy and projectile; remaining diamonds are collected.</summary>
    public static void ClearField()
    {
        foreach (var t in FindObjectsOfType<TargetEntity>()) Destroy(t.gameObject);
        foreach (var p in FindObjectsOfType<Projectile>()) Destroy(p.gameObject);
        foreach (var c in new System.Collections.Generic.List<Collectable>(Collectable.Active)) c.Collect();
    }

    static float Stage(float[] values, int index)
    {
        if (values == null || values.Length == 0) return 0f;
        return values[Mathf.Min(index, values.Length - 1)];
    }

    GameObject NextAsteroid()
    {
        if (_smallSinceBig >= smallBeforeBig && bigAsteroidPrefab != null)
        {
            _smallSinceBig = 0;
            return bigAsteroidPrefab;
        }
        if (smallAsteroidPrefabs == null || smallAsteroidPrefabs.Length == 0) return null;
        _smallSinceBig++;
        return smallAsteroidPrefabs[Random.Range(0, smallAsteroidPrefabs.Length)];
    }

    GameObject NextEnemy(int shops)
    {
        return Random.value < Stage(shooterChance, shops) ? shooterPrefab : wandererPrefab;
    }

    void Spawn(GameObject prefab)
    {
        var cam = Camera.main;
        if (cam == null) return;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;

        var sr = prefab.GetComponent<SpriteRenderer>();
        Vector2 ext = sr != null && sr.sprite != null
            ? Vector2.Scale(sr.sprite.bounds.extents, prefab.transform.localScale)
            : Vector2.one * 0.5f;

        float x = Random.Range(c.x - halfW + ext.x, c.x + halfW - ext.x);
        float y = c.y + halfH + ext.y + 0.1f;
        Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, transform);
    }
}
