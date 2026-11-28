using UnityEngine;
using UnityEngine.UI;

/// <summary>One item for sale: ammo box, name, description, price and a buy button.</summary>
public class ShopOfferUI : MonoBehaviour
{
    public AmmoSlotUI slot;
    public Text nameLabel;
    public Text descriptionLabel;
    public Text priceLabel;
    public Button buyButton;
    public Text buyLabel;

    public AmmoType Ammo { get; private set; }
    public bool Sold { get; private set; }

    ShopView _shop;

    public void Setup(AmmoType ammo, ShopView shop)
    {
        Ammo = ammo;
        _shop = shop;
        Sold = false;
        slot.Setup(ammo);
        nameLabel.text = ammo.displayName.ToUpperInvariant();
        descriptionLabel.text = ammo.description;
        priceLabel.text = ammo.price.ToString();
        if (buyLabel != null) buyLabel.text = "BUY";
        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(() => _shop.TryBuy(this));

        var tip = GetComponent<TooltipTrigger>();
        if (tip != null)
            tip.textProvider = () => Ammo.GetTooltip() + "\nCosts " + Ammo.price + " gold. Added to the end of your list.";
    }

    public void RefreshAffordable(int gold)
    {
        buyButton.interactable = !Sold && gold >= Ammo.price;
    }

    public void MarkSold()
    {
        Sold = true;
        buyButton.interactable = false;
        if (buyLabel != null) buyLabel.text = "SOLD";
    }
}
