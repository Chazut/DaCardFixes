using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace DaCardStutterFix.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = VersionGate.Id;
    public string Name { get; init; } = VersionGate.DisplayName;
    public string Author { get; init; } = "Chazut";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.6");
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "All rights reserved";
    public bool HasPrepatcher { get; init; }
}

// DaCard 2.1.0 registers its trading patches at Preload + 1.
[Injectable(TypePriority = OnLoadOrder.Preload)]
public sealed class FenceCompatibility(ISptLogger<FenceCompatibility> logger, IReadOnlyList<SptMod> loadedMods) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var mod = loadedMods.SingleOrDefault(m => m.ModMetadata.ModGuid == VersionGate.DaCardId);
            var card = mod?.Assemblies.SingleOrDefault(a => a.GetName().Name == "DaCard.Server");
            if (Install(card, mod?.ModMetadata.Version?.ToString(), message => logger.Warning(message)))
                logger.Info($"DaCard {VersionGate.Required} Fence compatibility fix active.");
        }
        catch (Exception ex)
        {
            logger.Error($"Could not enable {VersionGate.DisplayName}. Keeping DaCard's original Fence lookup.", ex);
        }
        return Task.CompletedTask;
    }

    internal static bool Install(Assembly? card, string? declared, Action<string> warn)
    {
        var patch = VersionGate.Load(card, declared, warn);
        if (patch == null) return false;
        return (bool)patch.GetType("DaCardStutterFix.Server.FencePatch", true)!.GetMethod("Install")!
            .Invoke(null, [VersionGate.Id, card])!;
    }
}
