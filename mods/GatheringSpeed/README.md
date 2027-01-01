# GatheringSpeed 1.3.0

[Русский](README.ru.md) · [All mods](../../README.md) · [Install files](dist/GatheringSpeed/) · [Translate this mod](../../localization/TRANSLATING.md)

Shortens individual gathering attempts in The Black Grimoire: Cursebreaker. Resource drops, experience, tools and equipment keep their normal rules. Very fast attempts can interrupt the original animations.

## Settings

Use ModConfigMenu or edit `BepInEx/config/cursebreaker.GatheringSpeed.cfg` with the game closed. Use a decimal point. Version 1.3 imports the previous Russian keys when the corresponding English key is absent.

| Key | Default | Effect |
| --- | --- | --- |
| Woodcutting, Mining, Fishing, Alchemy | 0.5 each | Percentage reduction per level above 1. Use 0 to disable a skill. Alchemy includes herbs, crops and eggs. |
| Maximum time reduction | 90 | Caps the overall reduction including equipment at 1–90% of the original time. |
| Speed up rock strikes | false | Applies Mining speed to rock strikes in tunnels. |

At level 100, the default rate leaves 50.5% of the time after equipment bonuses, subject to the cap. The cap keeps a 5-second fishing attempt at or above 0.5 seconds.

## Installation

Download **GatheringSpeed.zip** from the release assets and extract the enclosed folder into `BepInEx/plugins/` with the game closed. If you have the source tree, use the folder below.

Install BepInEx 5 with HarmonyX. Close the game and copy `dist/GatheringSpeed/` into `BepInEx/plugins/`. To uninstall, close the game and remove the `GatheringSpeed` folder from plugins.

English is built in. For Russian, install the full CursebreakerRu folder including ModLocalization.dll and Mods. Missing translations fall back to English. Restart after changing dictionaries. Configuration keys and logs stay in English.

## Build and test

Run `./tools/build.ps1` from this folder in PowerShell 7 on Windows. Use `-Game` to specify the installed game directory. The script compiles against the game and BepInEx assemblies, runs checks and writes to `dist/`. Installation is manual.
