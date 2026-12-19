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

    internal static bool Supports(Version version, Assembly client, out string reason)
    {
        if (version.Major != 2 || version.Minor != 1 || version.Build != 0 || version.Revision > 0)
        {
            reason = $"Unsupported DaCard version {version}. This build targets 2.1.0.";
            return false;
        }
        if (client.GetType("DaCard.Client.CardTextureUsage") != null)
        {
            reason = "This DaCard build already contains the local texture fix.";
            return false;
        }
        reason = null;
        return true;
    }

    internal static void Install(Harmony harmony, Assembly client, Action<string> onError)
    {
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
            CardTracker.StartTracking(onError);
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
        => Redirect(instructions, Setter, ((Action<Renderer, Material[]>)CardTracker.Assign).Method);

    private static IEnumerable<CodeInstruction> PatchCollection(IEnumerable<CodeInstruction> instructions)
        => Redirect(instructions, FindAll, ((Func<Renderer[]>)CardTracker.Snapshot).Method);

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
