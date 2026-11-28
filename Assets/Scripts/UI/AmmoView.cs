using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The ammo list shown while paused, as a vertical list or as a 5 x 5 grid
/// (read left to right, top to bottom). Both orders are the firing order.
/// Normal mode: drag & drop to rearrange; entries not loaded right now are dimmed.
/// Remove mode: click one box to remove it.
/// </summary>
public class AmmoView : MonoBehaviour
{
    public enum Layout { List, Grid }

    public GameObject panel;
    public AmmoMagazine magazine;

    [Header("List layout")]
    public GameObject listRoot;
    public RectTransform listContent;
    public AmmoSlotUI slotPrefab;

    [Header("Grid layout")]
    public GameObject gridRoot;
    [Tooltip("Has a GridLayoutGroup (5 columns, upper-left start, horizontal).")]
    public RectTransform gridContent;
    public AmmoSlotUI gridSlotPrefab;

    [Header("Layout toggle")]
    public Button layoutToggle;
    public Text layoutToggleLabel;

    [Header("Mode texts")]
    public Text hintLabel;
    public GameObject resumeButton;
    public string normalHint = "Drag to reorder  -  top fires first  -  dimmed = not loaded  -  H to close";
    public string gridHint = "Drag to reorder  -  fires left to right, top to bottom  -  H to close";
    public string removeHint = "Remove one box";
    public Color normalHintColor = new Color(0.75f, 0.78f, 0.85f);
    public Color removeHintColor = new Color(0.95f, 0.35f, 0.35f);

    const string LayoutPrefKey = "DeckShoot.AmmoViewLayout";

    Action<int> _onRemovePicked;
    Layout _layout;

    public Layout CurrentLayout => _layout;
    RectTransform Content => _layout == Layout.Grid ? gridContent : listContent;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        _layout = (Layout)PlayerPrefs.GetInt(LayoutPrefKey, (int)Layout.List);
    }

    public void Open()
    {
        _onRemovePicked = null;
        Show();
    }

    /// <summary>Opens the view so the player can click one box to remove.</summary>
    public void OpenRemoveMode(Action<int> onPicked)
    {
        _onRemovePicked = onPicked;
        Show();
    }

    public void Close()
    {
        _onRemovePicked = null;
        panel.SetActive(false);
    }

    /// <summary>Hooked up to the Resume button.</summary>
    public void Resume()
    {
        Deselect();
        if (GameStateManager.Instance != null) GameStateManager.Instance.ResumeGameplay();
    }

    /// <summary>Hooked up to the List/Grid toggle button.</summary>
    public void ToggleLayout()
    {
        Deselect();
        SetLayout(_layout == Layout.List ? Layout.Grid : Layout.List);
    }

    public void SetLayout(Layout layout)
    {
        _layout = layout;
        PlayerPrefs.SetInt(LayoutPrefKey, (int)layout);
        if (panel.activeSelf) Rebuild();
        RefreshChrome();
    }

    void Show()
    {
        panel.SetActive(true);
        Rebuild();
        RefreshChrome();
        panel.transform.localScale = Vector3.one * 0.92f;
        panel.transform.DOKill();
        panel.transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    void RefreshChrome()
    {
        bool removing = _onRemovePicked != null;
        if (listRoot != null) listRoot.SetActive(_layout == Layout.List);
        if (gridRoot != null) gridRoot.SetActive(_layout == Layout.Grid);
        if (layoutToggleLabel != null) layoutToggleLabel.text = _layout == Layout.List ? "GRID" : "LIST";
        if (resumeButton != null) resumeButton.SetActive(!removing);
        if (hintLabel == null) return;
        hintLabel.text = removing ? removeHint : _layout == Layout.Grid ? gridHint : normalHint;
        hintLabel.color = removing ? removeHintColor : normalHintColor;
        hintLabel.fontSize = removing ? 64 : 36;
    }

    void Rebuild()
    {
        // Clear both layouts; only the active one is filled.
        foreach (var c in new[] { listContent, gridContent })
            if (c != null)
                for (int i = c.childCount - 1; i >= 0; i--)
                    Destroy(c.GetChild(i).gameObject);

        bool removing = _onRemovePicked != null;
        var prefab = _layout == Layout.Grid && gridSlotPrefab != null ? gridSlotPrefab : slotPrefab;
        var content = Content;
        var entries = magazine.Entries;
        for (int i = 0; i < entries.Count; i++)
        {
            var slot = Instantiate(prefab, content);
            slot.Setup(entries[i], spent: !removing && !magazine.IsLoaded(i));
            var item = slot.GetComponent<ReorderableItem>();
            if (item == null) item = slot.gameObject.AddComponent<ReorderableItem>();
            item.enabled = !removing;
            item.Reordered += OnReordered;
            slot.Clicked += OnSlotClicked;
        }
    }

    void OnSlotClicked(AmmoSlotUI slot)
    {
        if (_onRemovePicked == null || magazine.Entries.Count <= 1) return;
        var pick = _onRemovePicked;
        _onRemovePicked = null;
        pick(slot.transform.GetSiblingIndex());
    }

    void OnReordered(int from, int to)
    {
        magazine.Move(from, to);
        RefreshSpent();
    }

    void RefreshSpent()
    {
        var content = Content;
        for (int i = 0; i < content.childCount; i++)
        {
            var slot = content.GetChild(i).GetComponent<AmmoSlotUI>();
            if (slot != null) slot.Setup(slot.Ammo, spent: !magazine.IsLoaded(i));
        }
    }

    static void Deselect()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
