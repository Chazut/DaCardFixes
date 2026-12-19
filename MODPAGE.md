## DaCard Stutter Fix {.tabset}

### Overview

**Getting a hitch every five seconds after looking through your cards?**

I ran into this while working on Tushonka Trading Cards. Once DaCard has card textures to check, its cleanup routine can go through every loaded renderer in the raid, even with your binder closed.

This small client addon keeps track of the cards as they appear, so DaCard only checks card renderers during cleanup. DaCard still frees unused GPU memory and restores textures when you open a card again.

**Requires [DaCard 2.1.0 by Guro](https://sp-mod.com/mod/3090/dacard).** Works independently of your collection. You don't need TTC.

### Installation

1. Install the original **DaCard 2.1.0**.
2. Extract the addon ZIP into your SPT folder, where the `BepInEx` folder is located.
3. Restart the client.

You should have one new file at `BepInEx/plugins/DaCardStutterFix/DaCardStutterFix.dll`.

Keep the original DaCard files. No server changes, collection reimports or profile changes are needed.

**To uninstall**, delete the `DaCardStutterFix` folder and restart the client.

### FAQ

#### How do I know it's running?

Look for `DaCard 2.1.0 texture fix active` in `BepInEx/LogOutput.log`. The plugin skips unsupported versions. If tracking fails during play, it logs an error and switches back to DaCard's original cleanup for that session.

#### Does this disable texture cleanup?

No. The five-second timer stays in place. The addon narrows the search to active card objects, including copies created for inspection. DaCard still checks the materials on both sides and decides when to release or rebuild textures.

#### Will it fix every stutter?

It targets the periodic renderer scan in DaCard 2.1.0. Loading a new illustration, generating thumbnails or spawning bots can still take time.

If you still see a regular hitch, please include your SPT and DaCard versions, the map, whether you opened a card or binder first, and the relevant log lines.

### Credits

Thanks to [Guro](https://github.com/gurobase/DaCard) for DaCard and the tools behind it.

This is an unofficial addon by [Chazut](https://sp-mod.com/user/53567/chazut). I used AI assistance to develop and test the fix.
