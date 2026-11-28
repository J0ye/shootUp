using System;
using UnityEngine;

/// <summary>
/// Run progress: points (never shown), gold and shops. Points come from
/// collecting diamonds; every point is also one gold. A shop opens at every
/// multiple of <see cref="pointsPerShop"/> points (5, 10, 15, ...).
/// </summary>
public class GameProgress : MonoBehaviour
{
    public static GameProgress Instance { get; private set; }

    [Min(1)] public int pointsPerShop = 5;
    public Collectable collectablePrefab;
    [Tooltip("Starting price of the shop's Remove Box option. Goes up by 1 per purchase for the whole run.")]
    public int removeBoxStartCost = 1;

    public int Points { get; private set; }
    public int Gold { get; private set; }
    public int ShopsCompleted { get; private set; }
    public int RemoveBoxCost { get; private set; }
    public int NextShopAt => pointsPerShop * (ShopsCompleted + 1);
    public int PointsToNextShop => Mathf.Max(0, NextShopAt - Points);
    public bool ShopPending => Points >= NextShopAt;

    public event Action GoldChanged;

    void Awake()
    {
        Instance = this;
        RemoveBoxCost = removeBoxStartCost;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AddPoints(int amount)
    {
        if (amount <= 0) return;
        Points += amount;
        Gold += amount;
        GoldChanged?.Invoke();
    }

    public bool TrySpend(int price)
    {
        if (price > Gold) return false;
        Gold -= price;
        GoldChanged?.Invoke();
        return true;
    }

    public void IncreaseRemoveBoxCost()
    {
        RemoveBoxCost++;
    }

    public void CompleteShop()
    {
        ShopsCompleted++;
    }

    public void DropCollectables(Vector3 position, int count)
    {
        if (collectablePrefab == null) return;
        for (int i = 0; i < count; i++)
            Instantiate(collectablePrefab, position, Quaternion.identity);
    }
}
