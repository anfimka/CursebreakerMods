# BetterUI

[Русский](README.ru.md) · [All mods](../../README.md) · [Download BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip)

Choose any of seven independent interface modules. For gear comparisons, start with **BetterInventory** and **BetterItemTooltips**. Each module works on its own.

| Download DLL | What it does |
| --- | --- |
| [BetterInventory](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterInventory.dll) | Hover over any of 21 equipment stats to see how gear, skills and active effects contribute. |
| [BetterItemTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterItemTooltips.dll) | See item bonuses to two decimal places. Hold **Left Shift** to preview a gear swap, including a shield and a two-handed weapon. |
| [BetterAbilityTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterAbilityTooltips.dll) | Check damage, healing, cast time and effect duration. For ranged attacks without a target, the preview covers all distances. |
| [BetterTraitTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterTraitTooltips.dll) | Preview bonuses before learning a trait. Hold **Left Shift** to see conditions, rounding and the next skill threshold. |
| [BetterCraftingUI](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterCraftingUI.dll) | Enlarges the crafting window. A green recipe name means you have the level and materials for one craft. Check your inventory space separately. |
| [WiderTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/WiderTooltips.dll) | Widens item, ability and trait tooltips. Very long tooltips can still extend beyond the screen. |
| [BetterHUD](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterHUD.dll) | Centres effect icons above the hotbar and raises the action bar and autocast indicator. |

## Install and remove

1. Close the game. If you need the mod loader, [download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) and follow the [setup instructions](../../README.md#first-installation-on-windows).
2. Download [BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip) and extract the `BetterUI` folder into `BepInEx/plugins/`.
   If you downloaded individual DLLs from the table, create `BepInEx/plugins/BetterUI/` and place the selected files there. You can skip the ZIP.
3. Start the game. English is built in. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Close the game before replacing DLLs to update or removing the `BetterUI` folder to uninstall. To disable a single module, remove its DLL. Check for duplicate copies in older plugin folders.

## Reading the tooltips

- **With this item** previews the totals after the swap. Equipping a two-handed weapon also removes your shield from the calculation.
- **Mana Restoration** is measured per second. The item card shows the bonus from the item, while the character panel shows your total rate.
- **Cast time** is how long the ability takes to use. **Effect duration** is how long its effect lasts.
- Damage estimates assume a normal hit. Critical hits and target defences can change the result. Healing shows the full effect even when your health is full.

## Settings

After the first launch, close the game and open the relevant file in `BepInEx/config/`. Both use the `[Layout]` section.

- **WiderTooltips** — in `cursebreaker.widertooltips.cfg`, set `WidthPercent` from 100 to 150. The default is 120. Use 100 for the original width.
- **BetterHUD** — in `cursebreaker.betterhud.cfg`, use the settings below. Spacing is measured in UI units.

| Setting | Default | Range | Effect |
| --- | ---: | ---: | --- |
| BuffScalePercent | 85 | 50–125 | Effect icon size, % |
| CastScalePercent | 75 | 30–125 | Action bar, name and timer size, % |
| PanelGap | 22 | 0–100 | Gap above the hotbar |
| CastGap | 6 | 0–100 | Gap between icons and the action bar |
| AutoCastLift | 40 | 0–100 | Autocast icon lift. Use 0 for the original height. |

With [BuffsReworked](../BuffsReworked/README.md), ability and trait previews use its duration rules. BetterUI alone does not change combat.

---

**anfimka** developed and tested this mod with help from ChatGPT **Astra 6.3**.
