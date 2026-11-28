using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small ammo list in the bottom-left corner showing only the entries still
/// loaded (next shot on top). Shows a reload bar while reloading, then refills
/// the boxes one by one.
/// </summary>
public class MagazineHUD : MonoBehaviour
{
    public AmmoMagazine magazine;
    public RectTransform listContent;
    public AmmoSlotUI smallSlotPrefab;
    [Tooltip("Shown while reloading.")]
    public GameObject reloadGroup;
    public Image reloadFill;
    [Min(1)] public int maxVisible = 10;
    public Text overflowLabel;

    void OnEnable()
    {
        magazine.Changed += Rebuild;
        magazine.ReloadStarted += OnReloadStarted;
        magazine.Reloaded += OnReloaded;
    }

    void OnDisable()
    {
        magazine.Changed -= Rebuild;
        magazine.ReloadStarted -= OnReloadStarted;
        magazine.Reloaded -= OnReloaded;
    }

    void Start()
    {
        if (reloadGroup != null) reloadGroup.SetActive(false);
        Rebuild();
    }

    void Update()
    {
        if (magazine.IsReloading && reloadFill != null)
            reloadFill.fillAmount = magazine.ReloadProgress;
    }

    void Rebuild()
    {
        for (int i = listContent.childCount - 1; i >= 0; i--)
            Destroy(listContent.GetChild(i).gameObject);

        // Only what is still loaded: fired, ejected and cooling-down slots are hidden.
        var entries = magazine.Entries;
        int shown = 0;
        for (int i = magazine.NextIndex; i < entries.Count && shown < maxVisible; i++)
        {
            if (!magazine.IsLoaded(i)) continue;
            Instantiate(smallSlotPrefab, listContent).Setup(entries[i]);
            shown++;
        }

        int hidden = magazine.RemainingCount - shown;
        if (overflowLabel != null)
        {
            overflowLabel.gameObject.SetActive(hidden > 0);
            overflowLabel.text = "+" + hidden;
        }
    }

    void OnReloadStarted()
    {
        if (reloadGroup == null) return;
        reloadGroup.SetActive(true);
        reloadGroup.transform.DOKill();
        reloadGroup.transform.localScale = new Vector3(1f, 0f, 1f);
        reloadGroup.transform.DOScaleY(1f, 0.12f).SetEase(Ease.OutBack);
    }

    void OnReloaded()
    {
        if (reloadGroup != null) reloadGroup.SetActive(false);
        Rebuild();
        // Boxes slot back in one after another.
        for (int i = 0; i < listContent.childCount; i++)
        {
            var t = listContent.GetChild(i);
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.16f).SetDelay(i * 0.05f).SetEase(Ease.OutBack).SetLink(t.gameObject);
        }
    }
}
