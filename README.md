# DaCard Fixes

An unofficial addon by Chazut for [Guro's DaCard 2.1.0](https://sp-mod.com/mod/3090/dacard) on SPT 4.1. The client plugin reduces the five-second stutter after loading or inspecting cards in any collection. The server component fixes the Fence error that prevents DaCard from loading on SPT 4.1.7.

## Why I made this addon

I hadn't seen any recent news from Guro, DaCard's author, so I made these fixes to help players keep using DaCard while we wait for an update. Both fixes run in memory and leave Guro's original files untouched.

**DaCard Fixes automatically disables itself when you update DaCard beyond 2.1.0.** The client and server check their own versions at startup. If you update just one side, only the fix on that side turns off.

## Installation

1. Close the game and server. Install the original DaCard 2.1.0 client and server components.
2. Extract **DaCardFixes-1.0.0.zip** into the SPT game directory. If you run a separate server, install the `SPT_Runtime` folder only on the server and the `BepInEx` folder on each game client.
3. Start the server, then the game. Check the logs for the messages below.

| Component | Installed file | Log message |
| --- | --- | --- |
| Client | `BepInEx/plugins/DaCardFixes/DaCardFixes.dll` | `DaCard 2.1.0 texture fix active` in `BepInEx/LogOutput.log` |
| Server | `SPT_Runtime/user/mods/DaCardFixes/DaCardFixes.Server.dll` | `DaCard 2.1.0 Fence compatibility fix active` in the server log on SPT 4.1.7 |

Keep both original DaCard DLLs in place. If you have the earlier custom client with the fix built in, switch back to Guro's original 2.1.0 client before using the addon. The plugin recognizes that custom build and skips it.

To uninstall, stop the game and server and remove both `DaCardFixes` folders listed above. This also removes the startup fix on SPT 4.1.7. The addon leaves profiles and collections untouched.

## Version checks

Each component checks its own local copy of DaCard at startup. The client reads BepInEx metadata and the server reads the mod registered by SPT. Both require the declared version `2.1.0` and the matching assembly version `2.1.0.0`. BepInEx can reject missing or older dependencies before running the client check.

The loaders can list the addon while its fixes are inactive. If a check fails, the entry point logs `DaCard Fixes disabled` and leaves its embedded Harmony module unloaded. After updating DaCard, wait for a compatible addon release. The server check runs locally to avoid imposing a version dependency on SPT's global mod validation.

## What changes

### Server startup

SPT 4.1.7 added a second overload of `FenceService.CreateAssorts`. DaCard 2.1.0 looks up the method by name, which now matches both overloads. The server addon directs that lookup to the three-parameter method that handles all offers. It stays inactive on SPT 4.1.6.

### Client texture cleanup

DaCard's [CardLayers.Tick](https://github.com/gurobase/DaCard/blob/e4187565b5fe717915a4e25a2e62d0e9b505cbb5/src/DaCard.Client/CardLayers.cs) runs a cleanup check every five seconds. When there are idle candidates or previously released stacks, it checks which textures are still in use. The original implementation enumerates all loaded renderers, including unrelated objects in the raid.

Two narrowly scoped Harmony transpilers run in memory.

- In `CardRegistry.Apply`, the material assignment runs as usual and registers the renderer's object. A small component follows Unity clones and handles activation, pooling and destruction.
- In `CardLayers.TexturesInUse`, the renderer query returns a snapshot of the tracked renderers. DaCard still reads current materials, checks front and back textures and makes every release and rebuild decision. No other use of Unity's renderer query is patched.

The addon checks the DaCard version, method signatures and both call sites. It enables tracking only after both patches install. A tracking exception restores the original query for the rest of the session and logs an error. Recheck compatibility before targeting another DaCard version.

## Build and checks

Use Windows, the .NET 10 SDK, the .NET Framework 4.7.2 targeting pack or equivalent reference assemblies, and SPT 4.1.6 or 4.1.7 with the original DaCard 2.1.0 installed. From PowerShell in this repository, run

```powershell
.\build.ps1 -SptRoot 'C:\Games\SPT-4.1' -Test
```

The script writes the release ZIP under `artifacts` and leaves the game directory untouched. If necessary, pass `-DaCardDll` with the path to an original 2.1.0 client for the compatibility check.

The client checks exercise Harmony with simulated Unity objects and 20,000 unrelated renderers. They cover activation, repeated application, clones, pooling, material replacement, destroyed components, errors and patch removal. They also run the transpilers against DaCard's client instructions and check BepInEx metadata.

Both test suites verify that missing, older, newer and inconsistent DaCard versions leave the patch modules unloaded. The server check runs the startup service with the original DaCard metadata and a simulated update. On SPT 4.1.7 it reproduces the ambiguous lookup, applies the fix and verifies the target. On 4.1.6 it checks that the original lookup still runs. These checks do not launch the game or measure frame times.

## In-game verification

1. Confirm the activation line in the client log. Check for later fallback messages.
2. Inspect a layered card from both sides, close the preview, wait at least 35 seconds and reopen it. Check the artwork, foil and binder thumbnails.
3. Enter a raid after inspecting cards. Compare frame times over at least a minute with and without the addon, using the same collection, map and settings. Watch for recurring spikes at five-second intervals.

## Credits

DaCard and its renderer are by [Guro](https://github.com/gurobase/DaCard). This separate addon contains no DaCard binaries, assets or collections.

## License

DaCard Fixes is distributed under the [MIT License](LICENSE). Copyright (c) 2026 Chazut. DaCard and its assets remain under their own licenses.
