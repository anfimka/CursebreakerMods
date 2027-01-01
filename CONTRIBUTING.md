# Build and contribute

[Project](README.md) · [Translation guide](localization/TRANSLATING.md) · [Перевод модов](localization/TRANSLATING.ru.md)

Fork and clone CursebreakerMods. Use Windows, PowerShell 7, Python 3.10+, the .NET Framework 4 compiler, a local copy of the game and BepInEx 5 with HarmonyX. No Russian language pack is required.

```powershell
$game = 'D:\SteamLibrary\steamapps\common\Cursebreaker'
./mods/BetterUI/tools/build.ps1 -Game $game
./tools/check-all.ps1 -Game $game -Python python
```

The first command after setting the path builds one project. The second builds all four mods and ModLocalization, checks templates and tests English defaults and translation fallback. The game directory is read only. Each project writes to its own dist folder.

Use Loc.Get for labels and Loc.Format for sentences with numbered placeholders. Keep existing keys stable. Keep the client files Loc.cs identical except for their project name. For a new shared key add the English fallback to localization/templates/Common.json. Export fresh templates to a new directory with `python localization/tools/verify-mods.py --export ./NewTemplates`. Review the changes, update localization/templates and check the result again.

Build before committing updated DLLs. Run **Actions → Prepare draft release** with a new tag. The workflow packages committed binaries into separate downloads. Check the draft before publishing. To package one mod locally run `python tools/release.py --only BetterUI --output ./release` using a new output directory.

## Сборка форка

Для сборки нужны Windows, PowerShell 7, Python 3.10 или новее, компилятор .NET Framework 4, игра и BepInEx 5 с HarmonyX. Подставьте свой путь к игре в примере выше. Первая команда сборки проверяет BetterUI, вторая — весь комплект. Русификатор для сборки не требуется.

Для выпуска сохраните собранные DLL в репозитории и запустите Prepare draft release в Actions с новым тегом. Проверьте черновик и контрольные суммы перед публикацией.


## Checks before a release

Build a single project from its folder with `./tools/build.ps1 -Game $game`. The table lists checks that benefit from an in-game pass after automated tests.

| Project | In-game checks |
| --- | --- |
| BetterUI | Try a narrow and a wide tooltip near the screen edge. Hold and release Left Shift without moving the mouse. Compare a shield with a two-handed weapon and check the trainer price. |
| BuffsReworked | Check recasts, simultaneous buffs, the level 100 infinity indicator, death and relogging. Compare duration with and without BetterUI. |
| GatheringSpeed | Compare level 1 and 100 attempts, disable one skill, and check the cap with equipment. |
| KeepInventory | Compare equipped gear and inventory across a normal death. Verify that scripted item removal still works. |

## Совместимость и проверка в игре

### Подключение мода на длительность

Мод, который меняет механику, может зарегистрировать свою функцию в `BetterAbilityTooltips.Duration.Resolver` с сигнатурой `float Resolve(Player player, AbilityHandler.Ability ability, float baseSeconds)`. Эту же функцию следует вызывать при применении и продлении эффекта в самом моде. BetterUI только запрашивает прогноз и не меняет бой. Функция должна быть без побочных эффектов и возвращать исходное значение для неподдерживаемых способностей. Ноль скрывает строку. При отключении мода нужно снять его обработчик. Без обработчика используется `Duration.BaseSeconds(abilityId)`.

### Проверка в игре

Проверь «Эгиду Тассии» до и после применения, «Исцеление Рейн» со сменой экипировки и «Возвращение домой» до выбора места. Удерживай левый Shift и проверь отступы перед описанием и ингредиентами. В журнале ожидается `Ability damage, duration and effect details enabled`.


### BuffsReworked

Запустите `./tools/build.ps1` из этой папки в PowerShell 7. Параметр `-Game` задаёт путь к игре. Скрипт использует компилятор .NET Framework и библиотеки игры, проверяет формулу, повторные применения, обработку таймеров, очередь снятия при смерти и пути вывода описания. Если установлены модули BetterUI, дополнительно сверяет их значения.

Для проверки в игре сравните обычную подсказку и подробности под Shift, примените два соседних усиления и обновите одно после перезарядки. На 100-м уровне проверьте ∞, снятие обоих эффектов после смерти и отсутствие эффектов после повторной загрузки персонажа.

### GatheringSpeed

Запустите `pwsh -File ./tools/build.ps1` из каталога проекта. Параметр `-Game` задаёт путь к игре. Скрипт компилирует DLL и запускает проверки на классах установленной версии игры. После успешной проверки он обновляет папку `dist/GatheringSpeed`.

### KeepInventory

Запустите `./tools/build.ps1` в PowerShell 7 из каталога проекта. Параметр `-Game` задаёт путь к игре. Скрипт проверяет сигнатуру `Player.DropItemsOnDeath()` и поведение префикса при отсутствующем, неактивном и активном обработчике задания.

После обновления игры проверьте, что при активном обработчике задания исходный метод по-прежнему завершается до обычного выпадения вещей. Для проверки в игре сравните инвентарь и экипировку до смерти и после возрождения в месте, где обычно выпадают вещи.

### BetterUI

Из каталога BetterUI в PowerShell 7 под Windows выполни `./tools/build.ps1`. При необходимости укажи путь к игре через `-Game`. Скрипт компилирует каждый модуль отдельно с библиотеками установленной игры, проверяет патчи без запуска игры и копирует готовые DLL в `dist/BetterUI/`. Установка вручную.

Проверь сравнение предметов у края экрана, дополнительное описание способности с левым Shift и перк с описанием длиннее пяти строк. При стандартной ширине в `BepInEx/LogOutput.log` появится `Tooltip width = 300`.

Проверь длинный заголовок, несколько ингредиентов в строке, исчезновение значков при закрытии окна и смену цвета после «Создать все» и пополнения запаса. В журнале ищи `Crafting layout and recipe highlights enabled`.

Проверь регенерацию здоровья, обновление при смене предмета и исчезновение подсказки при переходе на соседнюю вкладку. После первого открытия в журнале ожидается `Equipment stats arranged: 21`.

В файлах игры нашлись ошибки, влияющие на сами бонусы. Загрузчик пропускает 10 записей с окончаниями magic вместо magical у ID 1844, 1845, 1846, 1847, 9002 и 9003. У ID 1150, 2042 и 2043 вторая запись damagephysical заменяет первую. Модуль показывает только применённые характеристики. Он не меняет XML, расчёты персонажа и сохранения.

Для проверки в игре найди `Trait details and Left Shift formulas enabled` в журнале BepInEx. У тренера колдовства сравни три варианта до изучения. На уровне 30 ожидается +4 к урону или +0,8 ед./с к восстановлению маны. Под Shift следующий порог — уровень 40 и бонус +5 к урону или +1 ед./с к восстановлению маны. Проверь отпускание Shift без движения мыши, цену у тренера и длинную подсказку у края экрана. Как и в оригинале, прокрутки нет.

Для проверки найди `Better HUD enabled` в журнале BepInEx. Проверь применение способности с одним и несколькими эффектами, наведение на значки и смену числа рядов панели.
