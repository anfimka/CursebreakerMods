# KeepInventory

[Русский](README.ru.md) · [All mods](../../README.md) · [Install files](dist/KeepInventory/)

Keeps inventory and equipped items on death in The Black Grimoire: Cursebreaker. No new death pile is created. Previously dropped items remain where they were.

Scripted quest removal still applies. Manual drops, enemy loot, respawning and autosaving retain their original behaviour. There are no settings or additional player-facing strings. This plugin works with any language.

## Installation

Download **KeepInventory.zip** from the release assets and extract the enclosed folder into `BepInEx/plugins/` with the game closed. If you have the source tree, use the folder below.

Install BepInEx 5 with HarmonyX. Close the game and copy `dist/KeepInventory/` into `BepInEx/plugins/`. To uninstall, close the game and remove the `KeepInventory` folder from plugins.

## Build and test

Run `./tools/build.ps1` from this folder in PowerShell 7 on Windows. Use `-Game` to specify the installed game directory. The script compiles against the game and BepInEx assemblies, runs checks and writes to `dist/`. Installation is manual.
