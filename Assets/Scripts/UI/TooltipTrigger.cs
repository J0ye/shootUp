using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a hover text after the mouse has rested on this element for
/// <see cref="delay"/> seconds (real time, so it works while paused).
/// Hides when the mouse leaves or the element is clicked.
/// </summary>
public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [TextArea] public string text;
    public float delay = 2f;

    /// <summary>Optional: builds the text when it is shown (overrides <see cref="text"/>).</summary>
    public Func<string> textProvider;

    Coroutine _wait;

    public void OnPointerEnter(PointerEventData eventData)
    {
        Cancel();
        _wait = StartCoroutine(ShowAfterDelay());
    }

    public void OnPointerExit(PointerEventData eventData) => Cancel();
    public void OnPointerDown(PointerEventData eventData) => Cancel();
    void OnDisable() => Cancel();

    IEnumerator ShowAfterDelay()
    {
        yield return new WaitForSecondsRealtime(delay);
        _wait = null;
        string content = textProvider != null ? textProvider() : text;
        if (!string.IsNullOrEmpty(content) && Tooltip.Instance != null)
            Tooltip.Instance.Show(this, content, (RectTransform)transform);
    }

    void Cancel()
    {
        if (_wait != null) StopCoroutine(_wait);
        _wait = null;
        if (Tooltip.Instance != null) Tooltip.Instance.Hide(this);
    }
}
