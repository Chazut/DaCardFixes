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
        Check(!mod.GetReferencedAssemblies().Any(a => a.Name.StartsWith("DaCard")), "Unexpected direct reference");
        var metadata = mod.GetType("DaCardStutterFix.Plugin", true).GetCustomAttributesData();
        var plugin = metadata.Single(a => a.AttributeType.Name == "BepInPlugin").ConstructorArguments;
        var dependency = metadata.Single(a => a.AttributeType.Name == "BepInDependency").ConstructorArguments;
        var targetPlugin = client.GetType("DaCard.Client.Plugin", true).GetCustomAttributesData()
            .Single(a => a.AttributeType.Name == "BepInPlugin").ConstructorArguments;
        Check((string)dependency[0].Value == (string)targetPlugin[0].Value, "Wrong dependency GUID");
        Check((string)plugin[2].Value == mod.GetName().Version.ToString(3), "Inconsistent addon version");
        var type = mod.GetType("DaCardStutterFix.Hooks", true);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var supportArgs = new object[] { new Version((string)targetPlugin[2].Value), client, null };
        var supported = (bool)type.GetMethod("Supports", flags).Invoke(null, supportArgs);
        if (args.Length > 3 && args[3] == "skip")
        {
            Check(!supported && supportArgs[2].ToString().Contains("already contains"), "Duplicate fix not detected");
            Console.WriteLine("PASS - " + supportArgs[2]);
            return;
        }
        Check(supported, "Unexpected version or patched build");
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
