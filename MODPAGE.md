## DaCard Stutter Fix {.tabset}

### Overview

**You close your binder, head into a raid and get a tiny freeze every five seconds. Sound familiar?**

I ran into this while working on Tushonka Trading Cards. The timing was the clue. DaCard checks every five seconds for card textures it can release. When it needs to find out which ones are still in use, it can end up searching every loaded renderer in the raid.

**DaCard Stutter Fix** keeps track of active card models so DaCard can check those directly. The cleanup timer stays in place. DaCard can still free unused textures and rebuild them when you open a card again.

**New in 1.1.1** — The client and server each check their local DaCard version before loading their fix. If you update DaCard, the affected fix stays off until you install a compatible release.

- **Requires** [DaCard 2.1.0 by Guro](https://sp-mod.com/mod/3090/dacard) on **SPT 4.1**.
- **Works with any DaCard collection.** You don't need Tushonka Trading Cards.
- **No settings to tune.** Keep your existing profiles and collections.

You may still see a pause when loading new artwork or generating thumbnails.

Thanks to [Guro](https://github.com/gurobase/DaCard) for DaCard. This unofficial addon is by [Chazut](https://sp-mod.com/user/53567/chazut). I used AI assistance for development, testing and the icon.

### Installation

1. Close the game and server. Make sure the original **DaCard 2.1.0** client and server files are installed.
2. Extract **DaCard-Stutter-Fix-1.1.1.zip** into your SPT game folder. You can overwrite versions 1.0.0 and 1.1.0 of this addon.
3. Start the server, then the game.

**Running a separate server?** Install the `SPT_Runtime` folder only on the server and the `BepInEx` folder on each game client.

The ZIP adds two files. Leave both original DaCard DLLs in place.

- Client — `BepInEx/plugins/DaCardStutterFix/DaCardStutterFix.dll`
- Server — `SPT_Runtime/user/mods/DaCardStutterFix/DaCardStutterFix.Server.dll`

#### Check that it's active

On **SPT 4.1.7**, look for `DaCard 2.1.0 Fence compatibility fix active` in the server log. The server fix stays inactive on **4.1.6**.

On the client, open `BepInEx/LogOutput.log` and search for this line.

```text
DaCard 2.1.0 texture fix active. Cleanup checks active card renderers only.
```

#### Uninstall

Close the game and server and remove both `DaCardStutterFix` folders listed above. Removing the server fix can bring back the startup error on SPT 4.1.7.

### How it works

DaCard can display several copies of a card, including a separate model in the inspection window. Before freeing a texture, it needs to know whether any of those copies still use it.

The addon tracks card models as they appear, disappear or get reused. During cleanup, DaCard reads the current materials on those models and checks the front and back textures as usual. The change only affects the renderer search inside DaCard's texture check.

SPT 4.1.7 added a second method with the same name for generating Fence's offers. DaCard 2.1.0 can't tell them apart at startup. The server addon points DaCard to the right method in memory.

#### What I tested

In a simulated scene with **20,000 unrelated renderers**, the original search visited all 20,000. With the fix active, **12 consecutive idle checks ran without a single scene-wide search**.

I also checked the patch against the original DaCard 2.1.0 client DLL. These tests verify which objects the cleanup visits. The actual change in frame times will depend on your setup.

### Troubleshooting

#### The addon is listed but the fix is disabled

BepInEx and SPT can list the version checker even when the fix stays off. Look for `DaCard Stutter Fix disabled` in the relevant log. The checker requires DaCard **2.1.0** and DLL version **2.1.0.0**. BepInEx may also report a missing or outdated dependency before the client check runs.

#### The client activation line is missing

Check that the DLL is in the folder shown under **Installation**. Look for `DaCard Stutter Fix` in the client log. The addon skips unsupported versions and detects the earlier custom client that already included this fix. If you're using that build, restore Guro's original 2.1.0 client before installing this addon.

#### The hitch came back

Search the log for `Card tracking failed`. If tracking fails, the addon switches back to DaCard's original cleanup for the rest of that session.

If you still see a regular hitch, please include your SPT and DaCard versions, the map, whether you opened a card or binder first, and the relevant log lines. A short frame time graph showing the interval between spikes helps too.
