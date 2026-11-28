using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>An ammo box showing the sprite of the ammo it produces. Clickable in remove mode.</summary>
public class AmmoSlotUI : MonoBehaviour, IPointerClickHandler
{
    public Image icon;
    [Tooltip("Optional name label.")]
    public Text label;
    [Tooltip("Alpha for entries already fired this magazine (ammo view only).")]
    public float spentAlpha = 0.4f;

    public event Action<AmmoSlotUI> Clicked;

    CanvasGroup _group;

    public AmmoType Ammo { get; private set; }

    void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(AmmoType ammo, bool spent = false)
    {
        Ammo = ammo;
        if (icon != null) icon.sprite = ammo != null ? ammo.icon : null;
        if (label != null) label.text = ammo != null ? ammo.displayName.ToUpperInvariant() : "";
        if (_group == null) Awake();
        _group.alpha = spent ? spentAlpha : 1f;

        var tip = GetComponent<TooltipTrigger>();
        if (tip != null) tip.textProvider = () => Ammo != null ? Ammo.GetTooltip() : null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Clicked?.Invoke(this);
    }
}
