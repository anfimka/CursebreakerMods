# GatheringSpeed 1.3.0

[Русский](README.ru.md) · [All mods](../../README.md) · [Download GatheringSpeed.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/GatheringSpeed.zip)

Spend less time chopping wood, mining, fishing and collecting herbs, crops and eggs. At level 100 the default settings reduce a five-second fishing attempt to about **2.53 seconds** without equipment bonuses. Resource drops and XP follow the usual rules.

## Install and remove

1. Close the game. If you need the mod loader, [download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) and follow the [setup instructions](../../README.md#first-installation-on-windows).
2. Download [GatheringSpeed.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/GatheringSpeed.zip) and extract the `GatheringSpeed` folder into `BepInEx/plugins/`.
3. Start the game. English is built in. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Close the game before replacing DLLs to update or removing the `GatheringSpeed` folder to uninstall.

## Settings

After the first launch, close the game and edit `BepInEx/config/cursebreaker.GatheringSpeed.cfg`, or use ModConfigMenu. Changes in the menu apply to your next attempt.

| Setting | Default | What it controls |
| --- | --- | --- |
| `Woodcutting` | 0.5 | Chopping time |
| `Mining` | 0.5 | Ore gathering time |
| `Fishing` | 0.5 | Time per fishing attempt |
| `Alchemy` | 0.5 | Herbs, vegetables, grains and eggs |
| `Maximum time reduction` | 90 | Overall percentage cap including equipment, from 1 to 90 |
| `Speed up rock strikes` | false | Extend the Mining bonus to rock strikes in tunnels |

The first four settings are percentage points per level above 1. Set a skill to `0` to disable its bonus. For example, `Fishing = 1` cuts the time by 20% at level 21. Use a decimal point.

The cap applies from skill level 2 when the skill bonus is enabled. The skill bonus reduces the time remaining after equipment bonuses. The cap uses the original time before equipment bonuses. With the default cap a five-second attempt takes at least 0.5 seconds. Fast attempts can cut animations short. Version 1.3 imports older Russian settings unless the matching English key already exists.

---

**anfimka** developed and tested this mod with help from ChatGPT **Astra 6.3**.
