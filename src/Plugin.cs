using System;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace DaCardStutterFix;

[BepInPlugin(Id, "DaCard Stutter Fix", "1.1.0")]
[BepInDependency(DaCardId, BepInDependency.DependencyFlags.HardDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    internal const string Id = "com.chazut.dacardstutterfix";
    private const string DaCardId = "com.guro.dacard";

    private void Awake()
    {
        try
        {
            if (!Chainloader.PluginInfos.TryGetValue(DaCardId, out var mod) || mod.Instance == null)
            {
                Logger.LogWarning("DaCard is unavailable. No changes applied.");
                return;
            }

            var assembly = mod.Instance.GetType().Assembly;
            if (!Hooks.Supports(mod.Metadata.Version, assembly, out var reason))
            {
                Logger.LogWarning(reason + " No changes applied.");
                return;
            }

            Hooks.Install(new Harmony(Id), assembly, message => Logger.LogError(message));
            Logger.LogInfo("DaCard 2.1.0 texture fix active. Cleanup checks active card renderers only.");
        }
        catch (Exception ex)
        {
            Logger.LogError("Could not enable DaCard Stutter Fix. Keeping DaCard's original cleanup. " + ex);
        }
    }
}
