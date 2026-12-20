using System;
using BepInEx;
using BepInEx.Bootstrap;

namespace DaCardStutterFix;

[BepInPlugin(VersionGate.Id, VersionGate.DisplayName, "1.0.0")]
[BepInDependency(VersionGate.DaCardId, VersionGate.Required)]
public sealed class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        try
        {
            if (!Chainloader.PluginInfos.TryGetValue(VersionGate.DaCardId, out var mod) || mod.Instance == null)
            {
                Logger.LogWarning("DaCard is unavailable. No changes applied.");
                return;
            }

            var assembly = mod.Instance.GetType().Assembly;
            var patch = VersionGate.Load(assembly, mod.Metadata?.Version?.ToString(), message => Logger.LogWarning(message));
            if (patch == null) return;

            // Unity must discover the component on startup for cloned card models.
            // Tracking stays off until both Harmony patches have succeeded.
            patch.GetType("DaCardStutterFix.Hooks", true).GetMethod("Install")
                .Invoke(null, new object[] { VersionGate.Id, assembly, typeof(CardTracker) });
            CardTracker.StartTracking(message => Logger.LogError(message));
            Logger.LogInfo($"DaCard {VersionGate.Required} texture fix active. Cleanup checks active card renderers only.");
        }
        catch (Exception ex)
        {
            Logger.LogError($"Could not enable {VersionGate.DisplayName}. Keeping DaCard's original cleanup. " + ex);
        }
    }
}
