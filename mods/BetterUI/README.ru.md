# BetterUI

[English](README.md) · [Все моды](../../README.ru.md) · [Скачать BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip)

Выберите любые из семи независимых модулей интерфейса. Для сравнения экипировки начните с **BetterInventory** и **BetterItemTooltips**. Каждый модуль можно установить отдельно.

| Скачать DLL | Что меняется |
| --- | --- |
| [BetterInventory](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterInventory.dll) | Наведите курсор на одну из 21 характеристики в окне снаряжения, чтобы увидеть влияние экипировки, навыков и эффектов. |
| [BetterItemTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterItemTooltips.dll) | Показывает бонусы предметов с точностью до сотых. Удерживайте **левый Shift**, чтобы сравнить экипировку, в том числе щит и двуручное оружие. |
| [BetterAbilityTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterAbilityTooltips.dll) | Показывает урон, лечение, время применения и длительность эффекта. Для выстрелов без выбранной цели виден диапазон урона на разных дистанциях. |
| [BetterTraitTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterTraitTooltips.dll) | Показывает бонусы до изучения черты. Удерживайте **левый Shift**, чтобы увидеть условия, округление и следующий порог навыка. |
| [BetterCraftingUI](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterCraftingUI.dll) | Расширяет окно создания предметов. Зелёное название означает, что уровня и материалов хватит на одно изготовление. Свободное место в инвентаре подсветка не учитывает. |
| [WiderTooltips](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/WiderTooltips.dll) | Расширяет подсказки предметов, способностей и черт. Очень длинные описания всё ещё могут выходить за край экрана. |
| [BetterHUD](https://github.com/anfimka/CursebreakerMods/raw/refs/heads/main/mods/BetterUI/dist/BetterUI/BetterHUD.dll) | Центрирует значки эффектов над панелью навыков, поднимает полосу действий и значок автокаста. |

## Установка и удаление

1. Закройте игру. Если загрузчика ещё нет, [скачайте BepInEx 5 для Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) и [следуйте инструкции](../../README.ru.md#первая-установка-на-windows).
2. Скачайте [BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip) и перетащите папку `BetterUI` из архива в `BepInEx/plugins/`.
   Если вы скачали отдельные DLL из таблицы, создайте папку `BepInEx/plugins/BetterUI/` и положите в неё только выбранные файлы. Весь архив в этом случае не нужен.
3. Запустите игру. Для русского языка установите [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Для обновления замените DLL при закрытой игре. Для удаления уберите папку `BetterUI` из `plugins`. Чтобы отключить один модуль, уберите только его DLL. Проверьте, что в других папках нет старых копий.

## Как читать подсказки

- **С этим предметом** показывает итоговые характеристики после замены снаряжения. Например, при выборе двуручного оружия из расчёта исключается и щит.
- **Восстановление маны** указано в единицах за секунду. В карточке предмета показана его прибавка, в окне персонажа — общая скорость.
- **Время применения** показывает, сколько занимает сама способность. **Длительность** показывает, как долго действует её эффект.
- Урон указан за обычное попадание. Критические удары и защита цели могут изменить результат. Для лечения показана сила эффекта, даже если у персонажа полное здоровье.

## Настройки

После первого запуска закройте игру и откройте нужный файл в `BepInEx/config/`. Настройки обоих модулей находятся в разделе `[Layout]`.

- **WiderTooltips** — в файле `cursebreaker.widertooltips.cfg` задайте `WidthPercent` от 100 до 150. По умолчанию стоит 120. Значение 100 возвращает исходную ширину.
- **BetterHUD** — в файле `cursebreaker.betterhud.cfg` можно менять размеры и отступы. Отступы указаны в единицах интерфейса.

| Параметр | По умолчанию | Диапазон | Что меняет |
|---|---:|---:|---|
| BuffScalePercent | 85 | 50–125 | Масштаб значков эффектов в процентах |
| CastScalePercent | 75 | 30–125 | Общий масштаб полосы, названия и таймера в процентах |
| PanelGap | 22 | 0–100 | Отступ от верхнего края панели до значков |
| CastGap | 6 | 0–100 | Отступ от значков до нижней границы свечения полосы |
| AutoCastLift | 40 | 0–100 | Подъём значка автокаста от исходной позиции. При 0 остаётся игровая высота |

С [BuffsReworked](../BuffsReworked/README.ru.md) подсказки способностей и черт учитывают новую длительность усилений. Сам BetterUI не меняет боевую механику.

---

**anfimka** разработал и протестировал этот мод с помощью ChatGPT **Astra 6.3**.
