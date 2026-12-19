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
var install = addon.GetType("DaCardStutterFix.Server.FenceCompatibility", true)!
    .GetMethod("Install", BindingFlags.Static | BindingFlags.NonPublic)!;
var patch = card.GetType("DaCard.Server.CardTrading+FenceOffersPatch", true)!;
var lookup = patch.GetMethod("GetTargetMethod", BindingFlags.Instance | BindingFlags.NonPublic)!;
var instance = Activator.CreateInstance(patch, nonPublic: true);
var version = server.GetName().Version!;
bool multiple = version >= new Version(4, 1, 7, 0);
bool Apply(Assembly asm) => (bool)install.Invoke(null, [asm])!;
if (Apply(server)) throw new Exception("Unrelated assembly patched");
if (multiple)
{
    try
    {
        lookup.Invoke(instance, null);
        throw new Exception("Expected ambiguous DaCard 2.1.0 lookup before the fix");
    }
    catch (TargetInvocationException e) when (e.InnerException is AmbiguousMatchException) { }
}
if (Apply(card) != multiple || Apply(card)) throw new Exception("Unexpected installation count");
var result = (MethodInfo)lookup.Invoke(instance, null)!;
if (result.DeclaringType?.FullName != "SPTarkov.Server.Core.Services.Commerce.FenceService"
    || result.Name != "CreateAssorts" || result.ReturnType.Name != "CreateFenceAssortsResult"
    || result.GetParameters().Length != (multiple ? 3 : 2))
    throw new Exception("Unexpected target " + result);
Console.WriteLine($"Passed on SPT {version}. DaCard selected {result}");
