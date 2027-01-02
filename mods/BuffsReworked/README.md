# BuffsReworked 1.3.0

[Русский](README.ru.md) · [All mods](../../README.md) · [Download BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip)

Eight buffs have a **30-second base cooldown** and last longer as your skills improve. At level 100 they last until death or logout. Recasting refreshes the timer without stacking the effect. Mana costs still apply. The mod also improves damage bonuses from kills. No configuration is needed.

## Install and remove

1. Close the game. If you need the mod loader, [download BepInEx 5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) and follow the [setup instructions](../../README.md#first-installation-on-windows).
2. Download [BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip) and extract the `BuffsReworked` folder into `BepInEx/plugins/`.
3. Start the game. English is built in. For Russian, install [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Close the game before replacing DLLs to update or removing the `BuffsReworked` folder to uninstall.

## Reworked buffs

Both tables show values as `without the mod -> with the mod`.

### Active buffs

| Buff ID | Icon | Ability | Base duration | Cooldown | Skill | Effect |
|---:|:---:|---|---:|---:|---|---|
| 19 | ![Oberon’s Spellscreen](icons/19.png) | **Oberon’s Spellscreen** | 60 s -> 60 s | 180 s -> 30 s | Sorcery | Spell resistance |
| 20 | ![Tassia’s Aegis](icons/20.png) | **Tassia’s Aegis** | 60 s -> 60 s | 180 s -> 30 s | Sorcery | Melee and ranged protection |
| 68 | ![Varda’s Deadly Strikes](icons/68.png) | **Varda’s Deadly Strikes**<br>Trait · Student of Varda | 60 s -> 60 s | 120 s -> 30 s | Sorcery | Melee damage |
| 69 | ![Wardane’s Flight of Arrows](icons/69.png) | **Wardane’s Flight of Arrows**<br>Trait · Student of Wardane | 60 s -> 60 s | 120 s -> 30 s | Sorcery | Ranged damage |
| 70 | ![Yrdan’s Meditation](icons/70.png) | **Yrdan’s Meditation**<br>Trait · Student of Yrdan | 60 s -> 60 s | 180 s -> 30 s | Sorcery | Mana restoration |
| 39 | ![Blessing of the Dreamguard](icons/39.png) | **Blessing of the Dreamguard** | 30 s -> 60 s | 60 s -> 30 s | Sorcery | Damage against undead |
| 35 | ![Flaming Arrows](icons/35.png) | **Flaming Arrows** | 30 s -> 60 s | 60 s -> 30 s | Archery or Alchemy | Arrows ignite targets for 5 s. Burning damage uses the higher skill. |
| 109 | ![Frozen Arrows](icons/109.png) | **Frozen Arrows** | 20 s -> 60 s | 60 s -> 30 s | Archery or Sorcery | Arrows and bolts deal area magic damage and slow enemies for 2 s. |

#### Which skill sets the duration?

Base duration increases by 3.5% for every level above 1. Arrow buffs use the higher of the two listed skills. Cast again after levelling up to get the longer duration.

At level 10 the buff lasts **1 min 22 s**, at 50 it lasts **5 min 24 s**, and at 99 it lasts **29 min 7 s**. At level 100 it lasts until death or logout.

### Stacking buffs

| Buff ID | Icon | Buff and trait | Duration | Chance to gain a stack | Max stacks | Trigger | Per stack |
|---:|:---:|---|---:|---:|---:|---|---|
| 44 | ![Soul Siphon](icons/44.png) | **Soul Siphon**<br>Trait · Empowered Casting | 20 s -> 60 s | 24.75% -> 100% | 1 -> 10 | Spell kill | +1 spell damage |
| 45 | ![Victor’s Vigor](icons/45.png) | **Victor’s Vigor**<br>Trait · Bloodrage | 20 s -> 60 s | 24.75% -> 100% | 1 -> 10 | Melee kill | +1 melee damage |
| 91 | ![Sniper’s Spoils](icons/91.png) | **Sniper’s Spoils**<br>Trait · Arrow Spree | 20 s -> 60 s | 24.75% -> 100% | 1 -> 10 | Ranged kill | +1 ranged damage |

#### Kill bonuses

Once you learn the corresponding trait, every qualifying kill grants one stack. Each stack adds **+1 damage**, up to **+10** at ten stacks. The killing blow determines which bonus you gain. There is no cooldown.

Each bonus has its own 60-second timer, regardless of skill level. A matching kill refreshes the whole stack even at +10. For example, a ranged kill refreshes the ranged bonus while the spell damage timer keeps counting down. When a timer expires, you lose that entire stack. Other traits keep their usual chances to heal, restore mana or increase movement speed.

Hover over the effect icon to see the current bonus. With BetterTraitTooltips from [BetterUI](../BetterUI/README.md), hold **Left Shift** on the trait for timer details.

---

**anfimka** developed and tested this mod with help from ChatGPT **Astra 6.3**.
