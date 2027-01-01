# Mods for The Black Grimoire: Cursebreaker

[Русский](README.ru.md) · [Download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) · [Russian translation](https://github.com/anfimka/CursebreakerRu) · [Report a problem](https://github.com/anfimka/CursebreakerMods/issues)

Pick any combination of four independent mods. Choose your ZIP in [Releases](https://github.com/anfimka/CursebreakerMods/releases/latest). Open a mod’s page for settings.

| Mod | What changes in the game | Download |
| --- | --- | --- |
| [BetterUI](mods/BetterUI/README.md) | Choose from seven interface upgrades. Compare gear, preview damage and healing, check trait bonuses and spot recipes you have the level and materials for. | [BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip) |
| [BuffsReworked](mods/BuffsReworked/README.md) | Buffs last longer as your skills improve. At level 100 they last until death or logout. Some buffs are also more effective. For example, once you learn the relevant trait, each qualifying kill adds to your damage bonus. | [BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip) |
| [GatheringSpeed](mods/GatheringSpeed/README.md) | Gather faster as your skills improve. Adjust woodcutting, mining, fishing and the collection of herbs, crops and eggs separately. | [GatheringSpeed.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/GatheringSpeed.zip) |
| [KeepInventory](mods/KeepInventory/README.md) | Keep your inventory and equipped gear when you die. Quests can still remove items. | [KeepInventory.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/KeepInventory.zip) |

## First installation on Windows

1. Close the game. In your Steam library, right-click the game and choose **Manage → Browse local files**. Look for `Cursebreaker.exe`.
2. If you already have BepInEx 5, skip this step. Otherwise extract [BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) into the game folder. You should see `winhttp.dll` next to `Cursebreaker.exe`. Launch the game once and close it.
3. Extract the mod folder from the ZIP into `BepInEx/plugins/`. For example, `BepInEx/plugins/KeepInventory/KeepInventory.dll`.
4. Start the game. Mods use English by default. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu) once for all supported mods.

CursebreakerRu already includes ModLocalization. The separate ModLocalization download is for other language packs.

## Update or remove a mod

Close the game first. Replace the old DLLs to update, or remove the mod’s folder to uninstall. Keep only one copy of each DLL. Settings in `BepInEx/config/` are separate from the mod files.

## Credits

**anfimka** developed and tested the mods and ModLocalization with help from ChatGPT **Astra 6.3**.

[Translate the mods](localization/TRANSLATING.md) · [Contribute](CONTRIBUTING.md) · [MIT license](LICENSE)
