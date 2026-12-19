using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaCardStutterFix;

// Unity carries this component onto cloned inspect models and pooled copies.
// Reacquire renderers on the current instance on every activation.
[DisallowMultipleComponent]
internal sealed class CardTracker : MonoBehaviour
{
    private static readonly HashSet<Renderer> Active = new();
    private static Renderer[] _snapshot;
    private static Action<string> _onError;
    [NonSerialized] private Renderer[] _members;

    internal static void StartTracking(Action<string> onError) => _onError = onError;

    internal static void Assign(Renderer renderer, Material[] materials)
    {
        renderer.sharedMaterials = materials;
        if (_onError == null) return;

        try
        {
            var tracker = renderer.GetComponent<CardTracker>();
            if (tracker == null)
                tracker = renderer.gameObject.AddComponent<CardTracker>();
            if (tracker == null)
                throw new InvalidOperationException("Unity rejected the card tracker.");
            if (renderer.gameObject.activeInHierarchy && !Active.Contains(renderer))
            {
                if (!tracker.isActiveAndEnabled)
                    throw new InvalidOperationException("Card tracker disabled on an active model.");
                tracker.Register();
            }
        }
        catch (Exception ex) { Fail(ex); }
    }

    private void OnEnable()
    {
        if (_onError == null) return;
        try { Register(); }
        catch (Exception ex) { Fail(ex); }
    }

    private void Register()
    {
        Unregister();
        _members = GetComponents<Renderer>();
        foreach (var renderer in _members)
            Active.Add(renderer);
        _snapshot = null;
    }

    private void Unregister()
    {
        if (_members == null) return;
        foreach (var renderer in _members)
            Active.Remove(renderer);
        _members = null;
        _snapshot = null;
    }

    private void OnDisable() => Unregister();
    private void OnDestroy() => Unregister();

    // Only the renderer list is cached. DaCard still reads current materials every pass.
    internal static Renderer[] Snapshot()
    {
        if (_onError != null)
        {
            try
            {
                if (Active.RemoveWhere(r => r == null) != 0) _snapshot = null;
                if (_snapshot == null)
                {
                    _snapshot = Active.Count == 0 ? Array.Empty<Renderer>() : new Renderer[Active.Count];
                    Active.CopyTo(_snapshot);
                }
                return _snapshot;
            }
            catch (Exception ex) { Fail(ex); }
        }
        return Resources.FindObjectsOfTypeAll<Renderer>();
    }

    private static void Fail(Exception ex)
    {
        var report = _onError;
        _onError = null;
        Active.Clear();
        _snapshot = null;
        report?.Invoke("Card tracking failed. Reverting to DaCard's original cleanup for this session. " + ex);
    }
}
