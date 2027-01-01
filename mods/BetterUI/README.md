# BetterUI

[Русский](README.ru.md) · [All mods](../../README.md) · [Install files](dist/BetterUI/) · [Translate this mod](../../localization/TRANSLATING.md)

Pick any combination of seven independent interface plugins for The Black Grimoire: Cursebreaker. Each DLL works on its own.

| Module | What changes |
| --- | --- |
| WiderTooltips | Widens item, ability and trait tooltips. Set WidthPercent to 100–150 in the Layout section of cursebreaker.widertooltips.cfg. The default is 120. |
| BetterCraftingUI | Enlarges the crafting window. A green recipe name means you have the level and materials for one craft. Inventory space is checked separately by the game. |
| BetterInventory | Adds a panel with 21 equipment stats. Hover over a stat to see the calculation and applicable modifiers. |
| BetterItemTooltips | Shows equipment bonuses to two decimal places. Hold Left Shift to preview swapping gear, including two-handed weapons and shields. |
| BetterAbilityTooltips | Separates cast time from effect duration and adds damage, healing, range and other effect details where known. |
| BetterTraitTooltips | Displays numerical effects in character creation and trait windows. Hold Left Shift for conditions, rounding and level scaling. |
| BetterHUD | Centres effects and the action bar above the hotbar. Adjust icon size, spacing and the player autocast indicator in cursebreaker.betterhud.cfg. |

Remove any older standalone copies of the same DLLs. You can remove individual modules from the BetterUI folder while the game is closed. Very long tooltips may extend beyond the screen. Try a larger WidthPercent if text wraps too often.

BuffsReworked is optional. When installed, ability and trait previews use its duration rules.

## Installation

Download **BetterUI.zip** from the release assets and extract the enclosed folder into `BepInEx/plugins/` with the game closed. If you have the source tree, use the folder below.

Install BepInEx 5 with HarmonyX. Close the game and copy `dist/BetterUI/` into `BepInEx/plugins/`. To uninstall, close the game and remove the `BetterUI` folder from plugins.

English is built in. For Russian, install the full CursebreakerRu folder including ModLocalization.dll and Mods. Missing translations fall back to English. Restart after changing dictionaries. Configuration keys and logs stay in English.

## Build and test

Run `./tools/build.ps1` from this folder in PowerShell 7 on Windows. Use `-Game` to specify the installed game directory. The script compiles against the game and BepInEx assemblies, runs checks and writes to `dist/`. Installation is manual.
