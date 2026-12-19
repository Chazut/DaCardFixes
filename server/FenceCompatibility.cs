using System.Reflection;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Fence;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Services.Commerce;

namespace DaCardStutterFix.Server;

public record ModMetadata : IModMetadata
{
    internal const string Id = "com.chazut.dacardstutterfix";
    public string ModGuid { get; init; } = Id;
    public string Name { get; init; } = "DaCard Stutter Fix";
    public string Author { get; init; } = "Chazut";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.1.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "All rights reserved";
    public bool HasPrepatcher { get; init; }
}

// DaCard 2.1.0 registers its trading patches at Preload + 1.
[Injectable(TypePriority = OnLoadOrder.Preload)]
public sealed class FenceCompatibility(ISptLogger<FenceCompatibility> logger) : IOnLoad
{
    private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static MethodInfo? target;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var card = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "DaCard.Server");
        if (card != null && Install(card))
            logger.Info("DaCard 2.1.0 Fence compatibility fix active.");
        return Task.CompletedTask;
    }

    internal static bool Install(Assembly card)
    {
        if (card.GetName().Name != "DaCard.Server" || card.GetName().Version != new Version(2, 1, 0, 0))
            return false;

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

        if (Harmony.GetPatchInfo(lookup)?.Owners.Contains(ModMetadata.Id) == true)
            return false;
        target = create;
        new Harmony(ModMetadata.Id).Patch(lookup, prefix: new HarmonyMethod(typeof(FenceCompatibility), nameof(SelectTarget)));
        return true;
    }

    // Only replace DaCard's target selection. DaCard installs its own postfix.
    private static bool SelectTarget(ref MethodBase __result)
    {
        __result = target!;
        return false;
    }
}
