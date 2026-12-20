using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;

internal static class Program
{
    internal static void Check(bool result, string failure)
    {
        if (!result) throw new Exception(failure);
    }

    private static void Main(string[] args)
    {
        if (args.Length != 1 && args.Length != 3 && args.Length != 4)
            throw new ArgumentException("Expected SPT_ROOT [DACARD_DLL ADDON_DLL [skip]]");
        var directories = new[] { "BepInEx/core", "BepInEx/plugins/spt", "EscapeFromTarkov_Data/Managed" };
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            var name = new AssemblyName(e.Name).Name + ".dll";
            var found = directories.Select(dir => Path.Combine(args[0], dir, name)).FirstOrDefault(File.Exists);
            return found == null ? null : Assembly.LoadFrom(found);
        };
        if (args.Length == 1)
        {
            Lifecycle.Run();
            return;
        }
        ClientCheck(args);
    }

    // Verify the release binary against a real client without starting the game.
    private static void ClientCheck(string[] args)
    {
        var client = Assembly.LoadFrom(args[1]);
        var mod = Assembly.LoadFrom(args[2]);
        Check(mod.GetName().Name == "DaCardFixes", "Unexpected client assembly name");
        Check(!mod.GetReferencedAssemblies().Any(a => a.Name.StartsWith("DaCard")), "Unexpected direct reference");
        var metadata = mod.GetType("DaCardFixes.Plugin", true).GetCustomAttributesData();
        var plugin = metadata.Single(a => a.AttributeType.Name == "BepInPlugin").ConstructorArguments;
        var dependency = metadata.Single(a => a.AttributeType.Name == "BepInDependency").ConstructorArguments;
        var targetPlugin = client.GetType("DaCard.Client.Plugin", true).GetCustomAttributes(false)
            .Single(a => a.GetType().Name == "BepInPlugin");
        var declared = targetPlugin.GetType().GetProperty("Version").GetValue(targetPlugin).ToString();
        Check((string)dependency[0].Value == (string)targetPlugin.GetType().GetProperty("GUID").GetValue(targetPlugin), "Wrong dependency GUID");
        Check((string)dependency[1].Value == "2.1.0", "Wrong BepInEx minimum version");
        Check((string)plugin[0].Value == "com.chazut.dacardfixes", "Unexpected client ID");
        Check((string)plugin[1].Value == "DaCard Fixes", "Unexpected client display name");
        Check((string)plugin[2].Value == mod.GetName().Version.ToString(3), "Inconsistent addon version");
        const string module = "DaCardFixes.Textures";
        VersionChecks.RejectMismatches(mod, client, module);
        var warnings = new List<string>();
        var patchModule = VersionChecks.Load(mod, client, declared, warnings.Add);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        if (args.Length > 3 && args[3] == "skip")
        {
            Check(patchModule == null && warnings.Single().Contains("already contains"), "Duplicate fix not detected");
            VersionChecks.AssertUnloaded(module);
            Console.WriteLine("PASS - " + warnings[0]);
            return;
        }
        Check(patchModule?.GetName().Name == module && warnings.Count == 0, "Unexpected version or patched build");
        var type = patchModule.GetType("DaCardFixes.Hooks", true);
        Check(type.GetMethod("Install", new[] { typeof(string), typeof(Assembly), typeof(Type) }) != null, "Missing entry point");
        type.GetMethod("Bind", flags).Invoke(null, new object[] { mod.GetType("DaCardFixes.CardTracker", true) });
        var methods = new[]
        {
            client.GetType("DaCard.Client.CardRegistry", true).GetMethod("Apply", flags),
            client.GetType("DaCard.Client.CardLayers", true).GetMethod("TexturesInUse", flags)
        };
        foreach (var target in methods)
        {
            var original = PatchProcessor.GetOriginalInstructions(target);
            int length = original.Count;
            var apply = target.Name == "Apply";
            var patch = type.GetMethod(apply ? "PatchApply" : "PatchCollection", flags);
            var expected = apply ? "Assign" : "Snapshot";
            var il = ((IEnumerable<CodeInstruction>)patch.Invoke(null, new object[] { original })).ToArray();
            var calls = il.Select(i => i.operand).OfType<MethodInfo>().ToArray();
            Check(il.Length == length, "Instruction count changed");
            Check(calls.Count(m => m.DeclaringType.Assembly == mod && m.Name == expected) == 1, "Missing hook");
            Check(!calls.Any(m => m.Name == "FindObjectsOfTypeAll" || m.Name == "set_sharedMaterials"), "Original call survived");
            bool rejected = false;
            try { patch.Invoke(null, new object[] { il }); }
            catch (TargetInvocationException ex) when (ex.InnerException is NotSupportedException) { rejected = true; }
            Check(rejected, "Already rewritten method accepted");
            Console.WriteLine("PASS - " + target.DeclaringType.Name + "." + target.Name + " -> " + expected);
        }
    }
}
