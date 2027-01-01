# BuffsReworked 1.3.0

[Русский](README.ru.md) · [All mods](../../README.md) · [Download BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip)

Eight buffs have a **30-second base cooldown** and last longer as your skills improve. At level 100 they last until death or logout. Recasting refreshes the timer without stacking the effect. Mana costs still apply. The mod also improves damage bonuses from kills. No configuration is needed.

## Install and remove

1. Close the game. If you need the mod loader, [download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) and follow the [setup instructions](../../README.md#first-installation-on-windows).
2. Download [BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip) and extract the `BuffsReworked` folder into `BepInEx/plugins/`.
3. Start the game. English is built in. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Close the game before replacing DLLs to update or removing the `BuffsReworked` folder to uninstall.

## Which skill sets the duration?

| Buff | Skill |
| --- | --- |
| Oberon’s Spellscreen, Tassia’s Aegis, Varda’s Deadly Strikes, Wardane’s Flight of Arrows, Yrdan’s Meditation, Blessing of the Dreamguard | Sorcery |
| Flaming Arrows | Higher of Archery and Alchemy |
| Frozen Arrows | Higher of Archery and Sorcery |

Duration starts at 60 seconds and grows by 3.5% per level above 1. At level 10 it lasts 1 min 22 s, at 50 it lasts 5 min 24 s, and at 99 it lasts 29 min 7 s. Cast again after levelling up to get the longer duration. Burning still lasts 5 seconds and the slow lasts 2 seconds.

## Kill bonuses

Once you learn the corresponding trait, every qualifying killing blow **guarantees +1 damage**. The original chance roll is gone for these three bonuses. Each stacks up to +10.

| Trait | Killing blow | Bonus per kill |
| --- | --- | --- |
| Empowered Casting | Spell | +1 spell damage |
| Bloodrage | Melee attack | +1 melee damage |
| Arrow Spree | Ranged attack | +1 ranged damage |

Each bonus has its own 60-second timer, regardless of skill level. A matching kill refreshes the whole stack even at +10. For example, a ranged kill refreshes the ranged bonus while the spell damage timer keeps counting down. When a timer expires, you lose that entire stack. Other traits keep their usual chances to heal, restore mana or increase movement speed.

Hover over the effect icon to see the current bonus. With BetterTraitTooltips from [BetterUI](../BetterUI/README.md), hold **Left Shift** on the trait for timer details.

---

**anfimka** developed and tested this mod with help from ChatGPT **Astra 6.3**.
