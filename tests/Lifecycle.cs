using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DaCardStutterFix;
using HarmonyLib;
using UnityEngine;
using static Program;
using DaCard.Client;

namespace DaCard.Client
{
    internal sealed class CardStamp
    {
        internal readonly Material[] Materials;
        internal CardStamp(Material material) => Materials = new[] { material };
    }

    internal static class CardRegistry
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Apply(GameObject model, CardStamp stamp, string id)
        {
            foreach (var r in model.All.OfType<Renderer>().ToArray()) r.sharedMaterials = stamp.Materials;
        }
    }

    internal static class CardLayers
    {
        internal static int Visits;
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static HashSet<Texture> TexturesInUse()
        {
            var found = new HashSet<Texture>();
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                Visits++;
                foreach (var m in r.sharedMaterials)
                    if (m != null) found.UnionWith(new[] { m.Front, m.Back });
            }
            return found;
        }
    }
}

internal static class Lifecycle
{
    internal static void Run()
    {
        var fixture = typeof(CardLayers).Assembly;
        Check(Hooks.Supports(new Version(2, 1, 0), fixture, out _), "2.1.0 rejected");
        Check(!Hooks.Supports(new Version(2, 1, 1), fixture, out _), "Future version accepted");
        Check(!Hooks.Supports(new Version(2, 0, 0), fixture, out _), "Old version accepted");

        for (int i = 0; i < 20000; i++) new GameObject().AddComponent<Renderer>();
        CardLayers.TexturesInUse();
        Check(Resources.Scans == 1 && CardLayers.Visits == 20000, "Invalid baseline");
        CardLayers.Visits = Resources.Scans = 0;
        var errors = new List<string>();
        var harmony = new Harmony("com.chazut.dacardstutterfix.lifecycle");
        Hooks.Install(harmony, fixture, errors.Add);
        for (int i = 0; i < 12; i++) CardLayers.TexturesInUse();
        Check(Resources.Scans == 0 && CardLayers.Visits == 0, "Scene scanned with idle cache");

        var card = new GameObject { activeInHierarchy = false };
        var r = card.AddComponent<Renderer>();
        var front = new Texture();
        var back = new Texture();
        var stamp = new CardStamp(new Material(front, back));
        CardRegistry.Apply(card, stamp, "original");
        Check(CardLayers.TexturesInUse().Count == 0, "Inactive renderer included");
        card.Toggle(true);
        Check(CardLayers.TexturesInUse().SetEquals(new[] { front, back }), "Activation lost a texture");
        CardRegistry.Apply(card, stamp, "original");
        CardRegistry.Apply(card, stamp, "original");
        var clone = card.Clone();
        card.Toggle(false);
        CardLayers.Visits = 0;
        Check(CardLayers.TexturesInUse().SetEquals(new[] { front, back }), "Preview clone not tracked");
        Check(CardLayers.Visits == 1 && card.All.OfType<CardTracker>().Count() == 1, "Duplicate registration");
        var swapped = new Texture();
        clone.All.OfType<Renderer>().Single().sharedMaterials = new[] { new Material(null, swapped) };
        var changed = CardLayers.TexturesInUse();
        Check(changed.Contains(swapped) && !changed.Contains(back), "Stale pooled material");
        clone.Destroy();
        Check(CardTracker.Snapshot().Length == 0, "Destroyed clone retained");
        var pooled = card.Clone();
        pooled.Toggle(true);
        Check(CardLayers.TexturesInUse().Contains(front), "Inactive clone not tracked on activation");
        pooled.Toggle(false);
        card.Toggle(true);
        card.AddComponent<Renderer>();
        CardRegistry.Apply(card, stamp, "original");
        Check(CardTracker.Snapshot().Length == 2, "Additional renderer missed");
        r.Destroyed = true;
        Check(CardTracker.Snapshot().Length == 1, "Destroyed component retained");
        Check(Resources.Scans == 0 && errors.Count == 0, "Unexpected fallback");
        Console.WriteLine("PASS - 20000 unrelated renderers, 12 idle passes, no scene scans. Lifecycle and material checks passed.");

        var broken = new GameObject { RejectTracker = true };
        var renderer = broken.AddComponent<Renderer>();
        CardRegistry.Apply(broken, stamp, "fallback");
        CardRegistry.Apply(broken, stamp, "fallback");
        Check(errors.Count == 1 && renderer.sharedMaterials == stamp.Materials, "Failed registration corrupted assignment");
        Check(CardLayers.TexturesInUse().Contains(front) && Resources.Scans == 1, "Fallback did not restore original scan");
        harmony.UnpatchSelf();
        CardLayers.TexturesInUse();
        Check(Resources.Scans == 2, "Unpatch did not restore original scan");
        Console.WriteLine("PASS - Safe fallback and patch removal");
    }
}
