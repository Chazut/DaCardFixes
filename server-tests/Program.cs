using System.Reflection;
using System.Runtime.Loader;

string runtime = Path.GetFullPath(args[0]);
string cardFolder = Path.Combine(runtime, "user", "mods", "Guro-DaCard");
var context = AssemblyLoadContext.Default;
context.Resolving += (_, name) =>
{
    foreach (var dir in new[] {runtime, cardFolder})
    {
        var path = Path.Combine(dir, name.Name + ".dll");
        if (File.Exists(path)) return context.LoadFromAssemblyPath(path);
    }
    return null;
};

var server = context.LoadFromAssemblyPath(Path.Combine(runtime, "SPTarkov.Server.Core.dll"));
var card = context.LoadFromAssemblyPath(Path.Combine(cardFolder, "DaCard.Server.dll"));
var addon = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
if (addon.GetName().Name != "DaCardFixes.Server")
    throw new Exception("Unexpected server assembly name");
var addonType = addon.GetType("DaCardFixes.Server.ModMetadata", true)!;
var addonInfo = Activator.CreateInstance(addonType);
if (addonType.GetProperty("Name")!.GetValue(addonInfo) as string != "DaCard Fixes" ||
    addonType.GetProperty("ModGuid")!.GetValue(addonInfo) as string != "com.chazut.dacardfixes")
    throw new Exception("Unexpected server display name or mod ID");
if (addonType.GetProperty("License")!.GetValue(addonInfo) as string != "MIT")
    throw new Exception("Expected MIT in the SPT mod metadata");
const string module = "DaCardFixes.Fence";
VersionChecks.RejectMismatches(addon, card, module);
var metadata = card.GetType("DaCard.Server.ModMetadata", true)!;
var mod = server.GetType("SPTarkov.Server.Core.Models.Spt.Mod.SptMod", true)!;
var entry = addon.GetType("DaCardFixes.Server.FenceCompatibility", true)!;
var log = (TestLogger)DispatchProxy.Create(entry.GetConstructors().Single().GetParameters()[0].ParameterType, typeof(TestLogger));

// Use the original metadata and SPT mod record. Simulate an update without changing files on disk.
void Start(Assembly assembly, string overrideVersion = null)
{
    var info = Activator.CreateInstance(metadata)!;
    var property = metadata.GetProperty("Version")!;
    if (overrideVersion != null)
        property.SetValue(info, Activator.CreateInstance(property.PropertyType, overrideVersion, false));
    var record = Activator.CreateInstance(mod)!;
    mod.GetProperty("ModMetadata")!.SetValue(record, info);
    mod.GetProperty("Assemblies")!.SetValue(record, new[] { assembly });
    var mods = Array.CreateInstance(mod, 1);
    mods.SetValue(record, 0);
    var service = Activator.CreateInstance(entry, log, mods);
    ((Task)entry.GetMethod("OnLoadAsync")!.Invoke(service, [CancellationToken.None])!).GetAwaiter().GetResult();
}

Start(server);
Start(card, "2.1.1");
if (log.Warnings.Count != 2 || !log.Warnings.Last().Contains("2.1.1") || log.Activations != 0)
    throw new Exception("Incompatible server accepted");
VersionChecks.AssertUnloaded(module);
var patch = card.GetType("DaCard.Server.CardTrading+FenceOffersPatch", true)!;
var lookup = patch.GetMethod("GetTargetMethod", BindingFlags.Instance | BindingFlags.NonPublic)!;
var instance = Activator.CreateInstance(patch, nonPublic: true);
var version = server.GetName().Version!;
bool multiple = version >= new Version(4, 1, 7, 0);
if (multiple)
{
    try
    {
        lookup.Invoke(instance, null);
        throw new Exception("Expected ambiguous DaCard 2.1.0 lookup before the fix");
    }
    catch (TargetInvocationException e) when (e.InnerException is AmbiguousMatchException) { }
}
Start(card);
Start(card);
if (log.Activations != (multiple ? 1 : 0) || log.Warnings.Count != 2)
    throw new Exception("Unexpected installation count");
var result = (MethodInfo)lookup.Invoke(instance, null)!;
if (result.DeclaringType?.FullName != "SPTarkov.Server.Core.Services.Commerce.FenceService"
    || result.Name != "CreateAssorts" || result.ReturnType.Name != "CreateFenceAssortsResult"
    || result.GetParameters().Length != (multiple ? 3 : 2))
    throw new Exception("Unexpected target " + result);
Console.WriteLine($"Passed on SPT {version}. DaCard selected {result}");

public class TestLogger : DispatchProxy
{
    public readonly List<string> Warnings = [];
    public int Activations;

    protected override object Invoke(MethodInfo method, object[] args)
    {
        switch (method.Name)
        {
            case "Warning": Warnings.Add((string)args[0]); break;
            case "Info": Activations++; break;
            default: throw new Exception((string)args[0], args[1] as Exception);
        }
        return null;
    }
}
