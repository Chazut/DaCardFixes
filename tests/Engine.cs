// Minimal Unity lifecycle simulation. No game code or assets are included.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine;

internal sealed class DisallowMultipleComponent : Attribute { }

internal abstract class Component
{
    internal GameObject gameObject;
    internal T GetComponent<T>() where T : Component => gameObject.All.OfType<T>().FirstOrDefault();
    internal T[] GetComponents<T>() where T : Component => gameObject.All.OfType<T>().ToArray();
}

internal class MonoBehaviour : Component
{
    internal bool isActiveAndEnabled => gameObject.activeInHierarchy;
    internal void Notify(string callback)
        => GetType().GetMethod(callback, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(this, null);
}

internal sealed class GameObject
{
    internal readonly List<Component> All = new();
    internal bool activeInHierarchy = true;
    internal bool RejectTracker { get; set; }
    internal T AddComponent<T>() where T : Component, new()
    {
        if (RejectTracker && typeof(T).IsSubclassOf(typeof(MonoBehaviour))) return null;
        var item = new T { gameObject = this };
        All.Add(item);
        if (item is MonoBehaviour behaviour && activeInHierarchy) behaviour.Notify("OnEnable");
        if (item is Renderer renderer) Resources.Scene.Add(renderer);
        return item;
    }

    internal void Toggle(bool active)
    {
        if (active == activeInHierarchy) return;
        activeInHierarchy = active;
        foreach (var m in All.OfType<MonoBehaviour>()) m.Notify(active ? "OnEnable" : "OnDisable");
    }

    internal void Destroy()
    {
        Toggle(false);
        foreach (var m in All.OfType<MonoBehaviour>()) m.Notify("OnDestroy");
        foreach (var r in All.OfType<Renderer>()) Resources.Scene.Remove(r);
    }

    internal GameObject Clone()
    {
        var copy = new GameObject { activeInHierarchy = false };
        foreach (var r in All.OfType<Renderer>())
            copy.AddComponent<Renderer>().sharedMaterials = r.sharedMaterials.Select(m => new Material(m.Front, m.Back)).ToArray();
        if (All.OfType<MonoBehaviour>().Any()) copy.AddComponent<DaCardStutterFix.CardTracker>();
        copy.Toggle(activeInHierarchy);
        return copy;
    }
}

internal sealed class Renderer : Component
{
    internal bool Destroyed { get; set; }
    public Material[] sharedMaterials { get; set; } = Array.Empty<Material>();
    public override int GetHashCode() => base.GetHashCode();
    public override bool Equals(object obj) => ReferenceEquals(obj, this);
    public static bool operator ==(Renderer a, Renderer b)
        => ReferenceEquals(a, b) || (ReferenceEquals(b, null) && a.Destroyed);
    public static bool operator !=(Renderer a, Renderer b) => !(a == b);
}

internal sealed class Material
{
    internal readonly Texture Front, Back;
    internal Material(Texture front, Texture back) { Front = front; Back = back; }
}

internal sealed class Texture { }

internal static class Resources
{
    internal static readonly List<Renderer> Scene = new();
    internal static int Scans;
    public static T[] FindObjectsOfTypeAll<T>() { Scans++; return Scene.OfType<T>().ToArray(); }
}
