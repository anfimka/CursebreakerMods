# The Black Grimoire: Cursebreaker

[Русский](README.ru.md) · [Translate the mods](localization/TRANSLATING.md) · [Build and contribute](CONTRIBUTING.md)

Four independent BepInEx mods and an optional Russian translation. Install any combination.

## Choose a download

Open [Releases](https://github.com/anfimka/CursebreakerMods/releases) on the repository page. Under **Assets**, select the ZIP named after the project you want, for example `BetterUI.zip`. For individual DLLs, open an install folder below, select a file and use **Download raw file**.

Install BepInEx 5 with HarmonyX first. Close the game and extract each selected folder directly into `BepInEx/plugins/`. For example, the path for KeepInventory should be `BepInEx/plugins/KeepInventory/KeepInventory.dll`. Remove duplicate older DLLs.

| Project | Install folder | Purpose |
| --- | --- | --- |
| [BetterUI](mods/BetterUI/README.md) | [BetterUI](mods/BetterUI/dist/BetterUI/) | Choose any of seven interface modules. |
| [BuffsReworked](mods/BuffsReworked/README.md) | [BuffsReworked](mods/BuffsReworked/dist/BuffsReworked/) | Scales buff duration and revises kill bonuses. |
| [GatheringSpeed](mods/GatheringSpeed/README.md) | [GatheringSpeed](mods/GatheringSpeed/dist/GatheringSpeed/) | Adjusts gathering speed by skill level. |
| [KeepInventory](mods/KeepInventory/README.md) | [KeepInventory](mods/KeepInventory/dist/KeepInventory/) | Keeps equipment and inventory on death. |

English is built in. [CursebreakerRu](https://github.com/anfimka/CursebreakerRu) translates the game and supported mods into Russian. For other languages use [ModLocalization](localization/TRANSLATING.md) and the English templates. ModLocalization is also available as a standalone release asset.

## Forking

The code, templates and documentation in this repository are available under the [MIT license](LICENSE). See [building a fork](CONTRIBUTING.md).
