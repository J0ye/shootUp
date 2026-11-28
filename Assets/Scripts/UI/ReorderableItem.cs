using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Drag & drop reordering for an entry inside a layout group. While dragging, a
/// placeholder keeps the gap where the item will land.
/// List mode (vertical layout): moves only vertically, compares heights.
/// Grid mode (GridLayoutGroup): moves freely, lands on the nearest cell.
/// Reports (fromIndex, toIndex) when dropped. Works while the game is paused.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ReorderableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public event Action<int, int> Reordered;

    RectTransform _rt;
    RectTransform _content;
    RectTransform _canvasRect;
    RectTransform _placeholder;
    CanvasGroup _group;
    int _startIndex;
    Vector3 _grabOffset;
    bool _grid;

    void Awake()
    {
        _rt = (RectTransform)transform;
        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!enabled) return;
        if (Tooltip.Instance != null) Tooltip.Instance.Hide(null);
        _content = (RectTransform)_rt.parent;
        _grid = _content.GetComponent<GridLayoutGroup>() != null;
        _canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        _startIndex = _rt.GetSiblingIndex();

        // Placeholder keeps the item's slot in the list / grid.
        var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(LayoutElement));
        _placeholder = (RectTransform)ph.transform;
        var le = ph.GetComponent<LayoutElement>();
        le.preferredWidth = _rt.rect.width;
        le.preferredHeight = _rt.rect.height;
        _placeholder.SetParent(_content, false);
        _placeholder.SetSiblingIndex(_startIndex);

        // Lift the item above everything else.
        _rt.SetParent(_canvasRect, true);
        _rt.SetAsLastSibling();
        _group.blocksRaycasts = false;

        _grabOffset = _rt.position - PointerWorld(eventData);
        _rt.DOKill();
        _rt.DOScale(1.08f, 0.1f).SetUpdate(true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_placeholder == null) return;
        var pointer = PointerWorld(eventData) + _grabOffset;

        if (_grid)
        {
            _rt.position = new Vector3(pointer.x, pointer.y, _rt.position.z);
            // Land on whichever cell (including the gap itself) is closest.
            int best = _placeholder.GetSiblingIndex();
            float bestDist = float.MaxValue;
            for (int i = 0; i < _content.childCount; i++)
            {
                float d = ((Vector2)(_content.GetChild(i).position - _rt.position)).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            _placeholder.SetSiblingIndex(best);
            return;
        }

        // List: only vertical movement, locked to the list's column.
        _rt.position = new Vector3(_placeholder.position.x, pointer.y, _rt.position.z);
        int index = _content.childCount - 1;
        for (int i = 0; i < _content.childCount; i++)
        {
            var child = _content.GetChild(i);
            if (child == _placeholder) continue;
            if (_rt.position.y > child.position.y)
            {
                index = i;
                if (_placeholder.GetSiblingIndex() < i) index--;
                break;
            }
        }
        _placeholder.SetSiblingIndex(index);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_placeholder == null) return;
        int to = _placeholder.GetSiblingIndex();
        _placeholder.SetParent(null);
        Destroy(_placeholder.gameObject);
        _placeholder = null;

        _rt.SetParent(_content, true);
        _rt.SetSiblingIndex(to);
        _group.blocksRaycasts = true;
        _rt.DOKill();
        _rt.DOScale(1f, 0.12f).SetEase(Ease.OutBack).SetUpdate(true);

        Reordered?.Invoke(_startIndex, to);
    }

    Vector3 PointerWorld(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToWorldPointInRectangle(_canvasRect, eventData.position, eventData.pressEventCamera, out var world);
        return world;
    }
}
