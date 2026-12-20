using System.Reflection;
using HarmonyLib;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Fence;
using SPTarkov.Server.Core.Services.Commerce;

namespace DaCardStutterFix.Server;

internal static class FencePatch
{
    private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static MethodInfo? target;

    public static bool Install(string owner, Assembly card)
    {
        // On 4.1.6 the original lookup is unambiguous. On 4.1.7 both overloads
        // ultimately use the three-parameter method, so stamp each offer once.
        if (typeof(FenceService).GetMethods(Methods).Count(m => m.Name == "CreateAssorts") < 2)
            return false;

        var create = typeof(FenceService).GetMethod("CreateAssorts", Methods,
            [typeof(GenerationAssortValues), typeof(int), typeof(TraderAssort)]);
        var patch = card.GetType("DaCard.Server.CardTrading+FenceOffersPatch", throwOnError: true)!;
        var lookup = patch.GetMethod("GetTargetMethod", Methods | BindingFlags.DeclaredOnly, Type.EmptyTypes);
        if (create?.ReturnType != typeof(CreateFenceAssortsResult) || lookup?.ReturnType != typeof(MethodBase)
            || patch.GetMethod("Postfix", BindingFlags.Public | BindingFlags.Static, [create.ReturnType]) == null)
            throw new MissingMethodException("Unexpected Fence or DaCard signature. Check DaCard Stutter Fix compatibility.");

        if (Harmony.GetPatchInfo(lookup)?.Owners.Contains(owner) == true)
            return false;
        target = create;
        new Harmony(owner).Patch(lookup, prefix: new HarmonyMethod(typeof(FencePatch), nameof(SelectTarget)));
        return true;
    }

    // Only replace DaCard's target selection. DaCard installs its own postfix.
    private static bool SelectTarget(ref MethodBase __result)
    {
        __result = target!;
        return false;
    }
}
