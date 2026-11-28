using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The single hover text box. Placed above (or, if there is no room, below) the
/// hovered element and kept inside the screen. Driven by <see cref="TooltipTrigger"/>.
/// </summary>
public class Tooltip : MonoBehaviour
{
    public static Tooltip Instance { get; private set; }

    public RectTransform box;
    public Text label;
    public float gap = 16f;

    TooltipTrigger _owner;

    void Awake()
    {
        Instance = this;
        box.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show(TooltipTrigger owner, string text, RectTransform target)
    {
        _owner = owner;
        label.text = text;
        box.gameObject.SetActive(true);
        box.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(box);

        var canvasRect = (RectTransform)box.parent;
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 top = canvasRect.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
        Vector2 bottom = canvasRect.InverseTransformPoint((corners[0] + corners[3]) * 0.5f);

        var size = box.rect.size;
        var half = canvasRect.rect.size * 0.5f;
        // Pivot is bottom-center: above the element if it fits, otherwise below it.
        Vector2 pos = top + Vector2.up * gap;
        if (pos.y + size.y > half.y) pos = bottom - Vector2.up * (gap + size.y);
        pos.x = Mathf.Clamp(pos.x, -half.x + size.x * 0.5f + 10f, half.x - size.x * 0.5f - 10f);
        box.localPosition = pos;
    }

    public void Hide(TooltipTrigger owner)
    {
        if (owner != null && owner != _owner) return;
        _owner = null;
        box.gameObject.SetActive(false);
    }
}
