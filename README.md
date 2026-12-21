# Grey Locked Items

A small [MelonLoader](https://github.com/LavaGang/MelonLoader) mod for **Over the Hill** that slightly greys out locked items (the ones showing a padlock) in the mechanic menu, so you can tell at a glance what is still out of reach.

## Features

- Locked items in the mechanic menu get a greyed-out logo. The padlock, background and price keep their usual colors.
- Works in every tab: performance upgrades, cosmetics, liveries, tools.
- An item gets its colors back as soon as it is unlocked.
- Hover effects keep working (shown greyed on locked items).
- **No performance cost outside the mechanic menu**: no code from the mod runs while the menu is closed.
- Client-side only: it changes nothing in your save or in multiplayer sessions.

## Requirements

- Over the Hill (Steam, Windows)
- [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) **0.7.x**

### Tested with

| | Version |
|---|---|
| Over the Hill | Steam build **27479565** (updated 2026-12-20), Unity 6000.0.75f1 |
| MelonLoader | 0.7.5 Open-Beta |

To see your game's build, open `steamapps\appmanifest_2929250.acf` in your Steam folder and look at the `buildid` line. Other builds may work too, but were not tested.

## Installation

1. Install MelonLoader on the game with the MelonLoader installer (select `over the hill.exe`).
2. Launch the game once so MelonLoader can finish its setup, then quit.
3. Download `GreyLockedItems.dll` from the [Releases](../../releases) page.
4. Copy it into the game's `Mods` folder, next to `over the hill.exe`:
   `...\steamapps\common\over the hill\Mods\GreyLockedItems.dll`
5. Launch the game. The MelonLoader console should show `Grey Locked Items loaded`.

### Uninstall

Delete `Mods\GreyLockedItems.dll`.

## Configuration

The grey intensity is set by the `Factor` constant in [`Greyer.cs`](Greyer.cs) (`1` = unchanged, lower = greyer; default `0.55`). To change it, edit the value and rebuild (see below).

## Compatibility

- A game update may rename the methods the mod hooks into. In that case the affected hook is skipped and the console shows a `Hook skipped` warning; the rest of the mod keeps working, but greying may react more slowly to changes in the menu.
- If something breaks after a game update, please open an issue with your `MelonLoader\Latest.log`.

## Building from source

Requirements:

- .NET SDK 6 or later (the project targets `net6.0`, the runtime used by MelonLoader)
- The game with MelonLoader installed and launched at least once, so that `MelonLoader\Il2CppAssemblies` exists

Build:

```powershell
dotnet build -c Release
```

If your game is not installed in the default Steam folder, pass its path:

```powershell
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\over the hill"
```

After each build, the DLL is copied into the game's `Mods` folder. Add `-p:DeployToGame=false` to skip that step. The game must be closed while building, otherwise the copy fails because the DLL is locked.

## How it works

- **Hooks** ([`MenuHooks.cs`](MenuHooks.cs)): Harmony postfixes on the game's mechanic menu state (`StateMerchantMenu`): `Open`, `Close`, and the methods that build or update the item cards. They only run when the game itself calls them, so they cost nothing outside the menu.
- **Runner** ([`GreyLockedRunner.cs`](GreyLockedRunner.cs)): a component added to the menu's GameObject. Unity only calls its `LateUpdate` while the menu is displayed. Running in `LateUpdate`, after the game's own `Update`, keeps hover animations from briefly overriding the grey.
- **Greying** ([`Greyer.cs`](Greyer.cs)): when the cards change, the mod lists the cards whose status icon is the padlock and remembers each logo's original color. Every frame, it only reads the color of the locked logos and writes the grey back if the game changed it. No memory is allocated per frame.

### Note for modders: folded IL2CPP methods

IL2CPP merges methods that compile to identical machine code. For example, every empty method of the game shares the same tiny native function. Hooking such a method with Harmony hooks all of them at once and crashes the game at startup. Before hooking a method, dump the game with Cpp2IL (`--use-processor attributeinjector --output-as diffable-cs`) and check that the method's `RVA` is not shared with other methods.

## Disclaimer

This is an unofficial fan mod, not affiliated with or endorsed by Funselektor. Modded games should not be used to report bugs to the developers: if you hit an issue, first check it also happens without mods.
