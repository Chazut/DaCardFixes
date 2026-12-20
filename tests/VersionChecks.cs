using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

internal static class VersionChecks
{
    // Exercise the packaged entry point before the first successful load in each process.
    internal static void RejectMismatches(Assembly entry, Assembly card, string module)
    {
        var target = card.GetName().Name;
        if (entry.GetReferencedAssemblies().Any(a => a.Name == module || a.Name == "0Harmony"))
            throw new Exception("The entry point has an eager patch dependency");

        void Reject(Assembly candidate, string declared)
        {
            var warnings = new List<string>();
            if (Load(entry, candidate, declared, warnings.Add) != null ||
                warnings.Count != 1 || !warnings[0].Contains("DaCard Fixes disabled") || !warnings[0].Contains("2.1.0"))
                throw new Exception("Expected a disabled warning for " + declared + " / " + candidate?.FullName);
            AssertUnloaded(module);
        }

        foreach (var declared in new[] { null, "", "2.0.0", "2.1.0-beta", "2.1.0.1", "2.1.1", "3.0.0" })
            Reject(card, declared);
        Reject(null, "2.1.0");
        Reject(entry, "2.1.0");
        foreach (var version in new[] { "2.0.0.0", "2.1.0.1", "2.1.1.0", "3.0.0.0" })
        {
            var name = new AssemblyName(target) { Version = new Version(version) };
            Reject(AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run), "2.1.0");
        }
        Console.WriteLine("PASS - " + module + " remained unloaded for missing, older and newer versions and mismatched DLLs");
    }

    internal static void AssertUnloaded(string module)
    {
        if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == module))
            throw new Exception("Premature module load: " + module);
    }

    internal static Assembly Load(Assembly entry, Assembly card, string declared, Action<string> warn)
        => (Assembly)entry.GetType("DaCardStutterFix.VersionGate", true)
            .GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { card, declared, warn });
}
