# DaCard Stutter Fix

A small, unofficial BepInEx client plugin by Chazut for [Guro's DaCard 2.1.0](https://sp-mod.com/mod/3090/dacard) on SPT 4.1. It targets a recurring hitch that can follow loading or inspecting cards. It works independently of the installed collections.

## Installation

1. Install the original DaCard 2.1.0 client and server components.
2. Extract the **release ZIP** into the SPT game directory. Check for `BepInEx/plugins/DaCardStutterFix/DaCardStutterFix.dll`.
3. Restart the game client. Check `BepInEx/LogOutput.log` for `DaCard 2.1.0 texture fix active`.

Leave `DaCard.Client.dll` in place. If you have the earlier custom client with the fix built in, switch back to Guro's original 2.1.0 client before using the addon. The plugin recognizes that custom build and skips it.

To uninstall, remove the `DaCardStutterFix` folder and restart the game. There are no server files, profile edits or collection imports.

## What changes

DaCard's [CardLayers.Tick](https://github.com/gurobase/DaCard/blob/e4187565b5fe717915a4e25a2e62d0e9b505cbb5/src/DaCard.Client/CardLayers.cs) runs a cleanup check every five seconds. When there are idle candidates or previously released stacks, it checks which textures are still in use. The original implementation enumerates all loaded renderers, including unrelated objects in the raid.

Two narrowly scoped Harmony transpilers run in memory.

- In `CardRegistry.Apply`, the material assignment runs as usual and registers the renderer's object. A small component follows Unity clones and handles activation, pooling and destruction.
- In `CardLayers.TexturesInUse`, the renderer query returns a snapshot of the tracked renderers. DaCard still reads current materials, checks front and back textures and makes every release and rebuild decision. No other use of Unity's renderer query is patched.

The addon checks the DaCard version, method signatures and both call sites. It enables tracking only after both patches install. A tracking exception restores the original query for the rest of the session and logs an error. Recheck compatibility before targeting another DaCard version.

## Build and checks

Use Windows, a recent .NET SDK, the .NET Framework 4.7.2 targeting pack or equivalent reference assemblies, and an SPT 4.1 installation. From PowerShell in this repository, run

```powershell
.\build.ps1 -SptRoot 'C:\Games\SPT-4.1' -Test
```

The script writes the release ZIP under `artifacts` and leaves the game directory untouched. If necessary, pass `-DaCardDll` with the path to an original 2.1.0 client for the compatibility check.

The first check exercises Harmony with simulated Unity objects and 20,000 unrelated renderers. It covers activation, repeated application, clones, pooling, material replacement, destroyed components, errors and patch removal. The second runs the compiled addon's transpilers against the real client's method instructions and checks BepInEx metadata. Neither test launches the game or measures frame times.

## In-game verification

1. Confirm the activation line in the client log. Check for later fallback messages.
2. Inspect a layered card from both sides, close the preview, wait at least 35 seconds and reopen it. Check the artwork, foil and binder thumbnails.
3. Enter a raid after inspecting cards. Compare frame times over at least a minute with and without the addon, using the same collection, map and settings. Watch for recurring spikes at five-second intervals.

## Credits

DaCard and its renderer are by [Guro](https://github.com/gurobase/DaCard). This separate addon contains no DaCard binaries, assets or collections.
