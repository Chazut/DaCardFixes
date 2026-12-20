#nullable enable
using System;
using System.IO;
using System.Reflection;
#if !NETFRAMEWORK
using System.Runtime.Loader;
#endif

namespace DaCardStutterFix;

// Linked into both entry points. Neither has a static reference to the patch assembly.
internal static class VersionGate
{
    internal const string DisplayName = "DaCard Fixes";
    // Keep the original mod ID and DLL paths so updates replace the existing installation.
    internal const string Id = "com.chazut.dacardstutterfix";
    internal const string DaCardId = "com.guro.dacard";
    internal const string Required = "2.1.0";
    private static readonly Version BinaryVersion = new(Required + ".0");
    private static readonly Lazy<Assembly> Patch = new(LoadPatch);
#if NETFRAMEWORK
    private const string Target = "DaCard.Client";
#else
    private const string Target = "DaCard.Server";
#endif

    internal static Assembly? Load(Assembly? card, string? declared, Action<string> warn)
    {
        var binary = card?.GetName();
        if (declared != Required || binary?.Name != Target || binary.Version != BinaryVersion)
        {
            warn($"{DisplayName} disabled. Requires {Target} {Required} (DLL {BinaryVersion}). " +
                 $"Detected {declared ?? "unknown"} ({binary?.Name ?? "missing"} {binary?.Version?.ToString() ?? "unknown"}).");
            return null;
        }

#if NETFRAMEWORK
        if (card!.GetType("DaCard.Client.CardTextureUsage") != null)
        {
            warn($"{DisplayName} disabled. This client already contains the local texture fix.");
            return null;
        }
#endif

        return Patch.Value;
    }

    // Unity can scan loose DLLs recursively before Awake. Keep the patch out of that scan.
    private static Assembly LoadPatch()
    {
        var entry = typeof(VersionGate).Assembly;
        using var stream = entry.GetManifestResourceStream("Patch.dll")
            ?? throw new InvalidDataException($"Missing embedded {DisplayName} module.");
#if NETFRAMEWORK
        using var reader = new BinaryReader(stream);
        return Assembly.Load(reader.ReadBytes(checked((int)stream.Length)));
#else
        // Use SPT's own load context so the patch sees the same prepatched server types.
        return AssemblyLoadContext.GetLoadContext(entry)!.LoadFromStream(stream);
#endif
    }
}
