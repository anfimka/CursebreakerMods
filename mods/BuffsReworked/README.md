# BuffsReworked 1.3.0

[Русский](README.ru.md) · [All mods](../../README.md) · [Install files](dist/BuffsReworked/) · [Translate this mod](../../localization/TRANSLATING.md)

Changes eight buffs in The Black Grimoire: Cursebreaker. Their base cooldown is 30 seconds. At levels 1–99, duration in seconds is 60 × 1.035 raised to the power of (level − 1), rounded once. At level 100, the buff lasts until death or logout. Recasting refreshes the timer. Mana costs still apply.

The six spell buffs use Sorcery. Fire arrows use the higher of Archery and Alchemy. Ice arrows use the higher of Archery and Sorcery. The level is sampled when you cast.

Three kill-based traits now grant +1 damage per eligible kill up to +10. Magic, melee and ranged bonuses have separate 60-second timers. Each qualifying kill refreshes its timer even at the cap. The whole stack expires together.

BetterUI is optional. BetterAbilityTooltips shows the duration in its own row. BetterTraitTooltips shows the timer rules under Left Shift.

## Installation

Download **BuffsReworked.zip** from the release assets and extract the enclosed folder into `BepInEx/plugins/` with the game closed. If you have the source tree, use the folder below.

Install BepInEx 5 with HarmonyX. Close the game and copy `dist/BuffsReworked/` into `BepInEx/plugins/`. To uninstall, close the game and remove the `BuffsReworked` folder from plugins.

English is built in. For Russian, install the full CursebreakerRu folder including ModLocalization.dll and Mods. Missing translations fall back to English. Restart after changing dictionaries. Configuration keys and logs stay in English.

## Build and test

Run `./tools/build.ps1` from this folder in PowerShell 7 on Windows. Use `-Game` to specify the installed game directory. The script compiles against the game and BepInEx assemblies, runs checks and writes to `dist/`. Installation is manual.
