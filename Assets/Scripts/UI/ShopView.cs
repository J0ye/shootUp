using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shop opened by <see cref="ShopState"/>. Offers five ammo types (extra ammo
/// joins the pool after the first shop), plus two services:
/// Remove Box (price rises by 1 per purchase for the whole run) and
/// Reroll (price rises by 1 per use, resets every shop).
/// </summary>
public class ShopView : MonoBehaviour
{
    public GameObject panel;
    public RectTransform offersContent;
    public ShopOfferUI offerPrefab;
    public Text goldLabel;
    public AmmoMagazine magazine;
    public GameProgress progress;

    [Header("Services")]
    public Button removeButton;
    public Text removePriceLabel;
    public Button rerollButton;
    public Text rerollPriceLabel;
    public int rerollStartCost = 1;

    [Header("Offers")]
    [Min(1)] public int offerCount = 5;
    public List<AmmoType> basicPool = new List<AmmoType>();
    [Tooltip("Added to the pool after the first shop.")]
    public List<AmmoType> extraPool = new List<AmmoType>();

    readonly List<ShopOfferUI> _offers = new List<ShopOfferUI>();
    int _rerollCost;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        var removeTip = removeButton != null ? removeButton.GetComponent<TooltipTrigger>() : null;
        if (removeTip != null)
            removeTip.textProvider = () => "REMOVE ONE BOX\nOpens your ammo list: click a box to remove it.\nCosts " +
                progress.RemoveBoxCost + " gold, then 1 more each time (for the rest of the run).";
        var rerollTip = rerollButton != null ? rerollButton.GetComponent<TooltipTrigger>() : null;
        if (rerollTip != null)
            rerollTip.textProvider = () => "REROLL\nReplaces all five offers with new ones.\nCosts " +
                _rerollCost + " gold, then 1 more each time in this shop.";
    }

    /// <param name="freshVisit">True for a new shop (new offers, reroll price reset); false when returning from removing a box.</param>
    public void Open(bool freshVisit)
    {
        panel.SetActive(true);
        progress.GoldChanged += OnGoldChanged;
        if (freshVisit || _offers.Count == 0)
        {
            _rerollCost = rerollStartCost;
            BuildOffers();
        }
        OnGoldChanged();
        panel.transform.localScale = Vector3.one * 0.92f;
        panel.transform.DOKill();
        panel.transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void Close()
    {
        progress.GoldChanged -= OnGoldChanged;
        panel.SetActive(false);
    }

    /// <summary>Hooked up to the Continue button.</summary>
    public void Continue()
    {
        Deselect();
        if (GameStateManager.Instance != null) GameStateManager.Instance.FinishShop();
    }

    public void TryBuy(ShopOfferUI offer)
    {
        Deselect();
        if (offer.Sold || !progress.TrySpend(offer.Ammo.price)) return;
        magazine.Add(offer.Ammo);
        offer.MarkSold();
        offer.transform.DOKill(true);
        offer.transform.DOPunchScale(Vector3.one * 0.06f, 0.2f).SetUpdate(true);
        RefreshButtons();
    }

    /// <summary>Hooked up to the Reroll button.</summary>
    public void Reroll()
    {
        Deselect();
        if (!progress.TrySpend(_rerollCost)) return;
        _rerollCost++;
        BuildOffers();
        for (int i = 0; i < _offers.Count; i++)
        {
            var t = _offers[i].transform;
            t.localScale = new Vector3(1f, 0f, 1f);
            t.DOScaleY(1f, 0.15f).SetDelay(i * 0.04f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(t.gameObject);
        }
        RefreshButtons();
    }

    /// <summary>Hooked up to the Remove Box button.</summary>
    public void BuyRemoveBox()
    {
        Deselect();
        if (magazine.Entries.Count <= 1 || !progress.TrySpend(progress.RemoveBoxCost)) return;
        progress.IncreaseRemoveBoxCost();
        var manager = GameStateManager.Instance;
        if (manager != null) manager.ChangeState(new RemoveAmmoState(manager));
    }

    void BuildOffers()
    {
        for (int i = offersContent.childCount - 1; i >= 0; i--)
            Destroy(offersContent.GetChild(i).gameObject);
        _offers.Clear();

        var all = new List<AmmoType>(basicPool);
        if (progress.ShopsCompleted >= 1) all.AddRange(extraPool);
        if (all.Count == 0) return;

        // Different types while the pool lasts; repeats only if there are fewer types than slots.
        var pool = new List<AmmoType>(all);
        for (int i = 0; i < offerCount; i++)
        {
            if (pool.Count == 0) pool.AddRange(all);
            int pick = Random.Range(0, pool.Count);
            var offer = Instantiate(offerPrefab, offersContent);
            offer.Setup(pool[pick], this);
            _offers.Add(offer);
            pool.RemoveAt(pick);
        }
    }

    void OnGoldChanged()
    {
        goldLabel.text = progress.Gold.ToString();
        goldLabel.transform.DOKill(true);
        goldLabel.transform.DOPunchScale(Vector3.one * 0.15f, 0.2f).SetUpdate(true);
        RefreshButtons();
    }

    void RefreshButtons()
    {
        foreach (var o in _offers) o.RefreshAffordable(progress.Gold);
        if (removePriceLabel != null) removePriceLabel.text = progress.RemoveBoxCost.ToString();
        if (removeButton != null) removeButton.interactable = progress.Gold >= progress.RemoveBoxCost && magazine.Entries.Count > 1;
        if (rerollPriceLabel != null) rerollPriceLabel.text = _rerollCost.ToString();
        if (rerollButton != null) rerollButton.interactable = progress.Gold >= _rerollCost;
    }

    static void Deselect()
    {
        // Keeps keyboard "Submit" from re-clicking the last button.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
