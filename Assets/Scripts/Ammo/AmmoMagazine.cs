using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's ammo list. Shots are taken in list order; once nothing loaded is
/// left the magazine reloads and starts again from the top.
/// A slot is skipped while it is ejected (until the next reload) or cooling down
/// (ammo like the bomb only returns after several reloads).
/// Reload time grows with every entry added beyond the starting list.
/// </summary>
public class AmmoMagazine : MonoBehaviour
{
    [Tooltip("The list every game starts with.")]
    public List<AmmoType> startingEntries = new List<AmmoType>();
    [Tooltip("Reload time with the starting list, in seconds.")]
    public float baseReloadTime = 1f / 3f;
    [Tooltip("Extra reload time per entry added beyond the starting list.")]
    public float reloadTimePerAddedEntry = 0.1f;

    readonly List<AmmoType> _entries = new List<AmmoType>();
    // Per-slot state, kept in step with _entries.
    readonly List<bool> _ejected = new List<bool>();
    readonly List<int> _reloadsUntilBack = new List<int>();
    int _startingCount;

    public IReadOnlyList<AmmoType> Entries => _entries;
    public int NextIndex { get; private set; }
    public bool IsReloading { get; private set; }
    /// <summary>0..1 while reloading.</summary>
    public float ReloadProgress { get; private set; }
    public float ReloadTime => baseReloadTime + reloadTimePerAddedEntry * Mathf.Max(0, _entries.Count - _startingCount);

    /// <summary>Slots still loaded in this magazine (not fired, ejected or cooling down).</summary>
    public int RemainingCount
    {
        get
        {
            int n = 0;
            for (int i = NextIndex; i < _entries.Count; i++) if (!IsSkipped(i)) n++;
            return n;
        }
    }

    /// <summary>The list or the loaded position changed.</summary>
    public event Action Changed;
    public event Action ReloadStarted;
    public event Action Reloaded;
    public event Action Ejected;

    void Awake()
    {
        foreach (var e in startingEntries) Append(e);
        _startingCount = startingEntries.Count;
    }

    /// <summary>Ejected until the next reload, or still cooling down.</summary>
    public bool IsSkipped(int index) => _ejected[index] || _reloadsUntilBack[index] > 0;
    public bool IsCoolingDown(int index) => _reloadsUntilBack[index] > 0;
    /// <summary>Will fire later in this magazine.</summary>
    public bool IsLoaded(int index) => index >= NextIndex && !IsSkipped(index);

    void SkipAhead()
    {
        while (NextIndex < _entries.Count && IsSkipped(NextIndex)) NextIndex++;
    }

    /// <summary>The entry that will fire next, or null while reloading / empty.</summary>
    public AmmoType Peek()
    {
        if (IsReloading) return null;
        SkipAhead();
        return NextIndex < _entries.Count ? _entries[NextIndex] : null;
    }

    /// <summary>Takes the next loaded entry. Fails while reloading or when empty.</summary>
    public bool TryTake(out AmmoType ammo)
    {
        ammo = Peek();
        if (ammo == null) return false;
        if (ammo.removeAfterUse && _entries.Count > 1)
        {
            // Single-use: the slot disappears; the next entry slides into this position.
            RemoveSlot(NextIndex);
            SkipAhead();
            Changed?.Invoke();
            return true;
        }
        // Ammo that returns only after N reloads sits out the next N-1 magazines.
        if (ammo.reloadsToReturn > 1) _reloadsUntilBack[NextIndex] = ammo.reloadsToReturn;
        NextIndex++;
        SkipAhead();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Skips the current entry until the next reload (R key).</summary>
    public bool EjectCurrent()
    {
        if (Peek() == null) return false;
        _ejected[NextIndex] = true;
        NextIndex++;
        SkipAhead();
        Ejected?.Invoke();
        Changed?.Invoke();
        ReloadIfEmpty();
        return true;
    }

    /// <summary>Starts the reload if nothing loaded is left. Call after a shot is fully resolved.</summary>
    public void ReloadIfEmpty()
    {
        if (!IsReloading && _entries.Count > 0 && RemainingCount == 0)
            StartCoroutine(Reload());
    }

    IEnumerator Reload()
    {
        IsReloading = true;
        ReloadProgress = 0f;
        ReloadStarted?.Invoke();
        float duration = ReloadTime;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            ReloadProgress = t / duration;
            yield return null;
        }
        ReloadProgress = 1f;
        NextIndex = 0;
        for (int i = 0; i < _entries.Count; i++)
        {
            _ejected[i] = false;
            if (_reloadsUntilBack[i] > 0) _reloadsUntilBack[i]--;
        }
        IsReloading = false;
        SkipAhead();
        Reloaded?.Invoke();
        Changed?.Invoke();
        ReloadIfEmpty(); // everything still cooling down -> next reload right away
    }

    /// <summary>Adds a new entry to the end of the list (it is loaded right away).</summary>
    public void Add(AmmoType ammo)
    {
        Append(ammo);
        Changed?.Invoke();
    }

    void Append(AmmoType ammo)
    {
        _entries.Add(ammo);
        _ejected.Add(false);
        _reloadsUntilBack.Add(0);
    }

    /// <summary>Removes an entry. The list always keeps at least one entry.</summary>
    public void RemoveAt(int index)
    {
        if (_entries.Count <= 1 || index < 0 || index >= _entries.Count) return;
        RemoveSlot(index);
        if (index < NextIndex) NextIndex--;
        Changed?.Invoke();
        ReloadIfEmpty();
    }

    void RemoveSlot(int index)
    {
        _entries.RemoveAt(index);
        _ejected.RemoveAt(index);
        _reloadsUntilBack.RemoveAt(index);
    }

    /// <summary>Moves an entry (and its state) to a new position (drag & drop in the ammo view).</summary>
    public void Move(int from, int to)
    {
        if (from == to || from < 0 || from >= _entries.Count) return;
        to = Mathf.Clamp(to, 0, _entries.Count - 1);
        MoveItem(_entries, from, to);
        MoveItem(_ejected, from, to);
        MoveItem(_reloadsUntilBack, from, to);
        Changed?.Invoke();
    }

    static void MoveItem<T>(List<T> list, int from, int to)
    {
        var item = list[from];
        list.RemoveAt(from);
        list.Insert(to, item);
    }
}
