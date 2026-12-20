using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace DaCardStutterFix;

internal static class Hooks
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly MethodInfo Setter = typeof(Renderer).GetProperty(nameof(Renderer.sharedMaterials)).SetMethod;
    private static readonly MethodInfo FindAll = ((Func<Renderer[]>)Resources.FindObjectsOfTypeAll<Renderer>).Method;

    private static MethodInfo assign;
    private static MethodInfo snapshot;

    internal static void Bind(Type tracker)
    {
        assign = Delegate.CreateDelegate(typeof(Action<Renderer, Material[]>), tracker, "Assign").Method;
        snapshot = Delegate.CreateDelegate(typeof(Func<Renderer[]>), tracker, "Snapshot").Method;
    }

    public static void Install(string owner, Assembly client, Type tracker)
    {
        Bind(tracker);
        var harmony = new Harmony(owner);
        var registry = client.GetType("DaCard.Client.CardRegistry", true);
        var stamp = client.GetType("DaCard.Client.CardStamp", true);
        var layers = client.GetType("DaCard.Client.CardLayers", true);
        var apply = registry.GetMethod("Apply", Static, null, new[] { typeof(GameObject), stamp, typeof(string) }, null);
        var collect = layers.GetMethod("TexturesInUse", Static, null, Type.EmptyTypes, null);
        if (apply?.ReturnType != typeof(void) || collect?.ReturnType != typeof(HashSet<Texture>))
            throw new NotSupportedException("Unexpected DaCard method signatures.");

        // Check both sites before patching. Recheck the live IL after other transpilers.
        RequireOne(PatchProcessor.GetOriginalInstructions(apply), Setter);
        RequireOne(PatchProcessor.GetOriginalInstructions(collect), FindAll);
        try
        {
            harmony.Patch(apply, transpiler: new HarmonyMethod(typeof(Hooks), nameof(PatchApply)));
            harmony.Patch(collect, transpiler: new HarmonyMethod(typeof(Hooks), nameof(PatchCollection)));
        }
        catch
        {
            // Inactive hooks always call through to the original Unity methods.
            harmony.UnpatchSelf();
            throw;
        }
    }

    private static CodeInstruction RequireOne(IEnumerable<CodeInstruction> code, MethodInfo target)
    {
        var calls = code.Where(i => i.Calls(target)).ToArray();
        if (calls.Length != 1)
            throw new NotSupportedException($"Expected one call to {target.Name}, found {calls.Length}.");
        return calls[0];
    }

    private static IEnumerable<CodeInstruction> PatchApply(IEnumerable<CodeInstruction> instructions)
        => Redirect(instructions, Setter, assign);

    private static IEnumerable<CodeInstruction> PatchCollection(IEnumerable<CodeInstruction> instructions)
        => Redirect(instructions, FindAll, snapshot);

    private static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions, MethodInfo from, MethodInfo to)
    {
        var code = instructions.ToList();
        var call = RequireOne(code, from);
        // Keep the instruction's labels and exception boundaries.
        call.opcode = OpCodes.Call;
        call.operand = to;
        return code;
    }
}
