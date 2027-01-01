# Mods for The Black Grimoire: Cursebreaker

[Русский](README.ru.md) · [Download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) · [Russian translation](https://github.com/anfimka/CursebreakerRu) · [Report a problem](https://github.com/anfimka/CursebreakerMods/issues)

Pick any combination of four independent mods. Open a mod’s page to download its files and see its settings.

| Mod | What changes in the game |
| --- | --- |
| [BetterUI](mods/BetterUI/README.md) | Choose from seven interface upgrades. Compare gear, preview spell effects and check trait bonuses before learning them. |
| [BuffsReworked](mods/BuffsReworked/README.md) | Eight buffs last longer as your skills improve. At level 100 they last until death or logout. |
| [GatheringSpeed](mods/GatheringSpeed/README.md) | Spend less time gathering as you level up. Adjust woodcutting, mining, fishing and alchemy separately. |
| [KeepInventory](mods/KeepInventory/README.md) | Keep your inventory and equipped gear when you die. |

## First installation on Windows

1. Close the game. In your Steam library, right-click the game and choose **Manage → Browse local files**. Look for `Cursebreaker.exe`.
2. If you already have BepInEx 5, skip this step. Otherwise extract [BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) into the game folder. You should see `winhttp.dll` next to `Cursebreaker.exe`. Launch the game once and close it.
3. On the mod page, download the DLL you want. Create a folder named after the mod inside `BepInEx/plugins/` and put the DLL there. For example, `BepInEx/plugins/KeepInventory/KeepInventory.dll`.
4. Start the game. Mods use English by default. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu) once for all supported mods.

**Prefer a ZIP?** You can also [download the collection](https://github.com/anfimka/CursebreakerMods/archive/refs/heads/main.zip). Open `mods`, choose a mod, then copy the folder inside its `dist` directory into `BepInEx/plugins/`. For a ZIP from [Releases](https://github.com/anfimka/CursebreakerMods/releases), extract the enclosed mod folder directly into `plugins`.

## Update or remove a mod

Close the game first. Replace the old DLLs to update, or remove the mod’s folder to uninstall. Keep only one copy of each DLL. Settings in `BepInEx/config/` are separate from the mod files.

## Credits

**anfimka** developed the mods and ModLocalization with help from ChatGPT (Codex) on code, testing, translation and documentation.

[Translate the mods](localization/TRANSLATING.md) · [Contribute](CONTRIBUTING.md) · [MIT license](LICENSE)
