# The Black Grimoire: Cursebreaker

[English](README.md) · [Как перевести моды](localization/TRANSLATING.ru.md) · [Сборка и разработка](CONTRIBUTING.md)

Четыре независимых мода и русификатор. Устанавливайте только то, что вам нужно.

| Проект | Файлы | Что меняется |
| --- | --- | --- |
| [BetterUI](mods/BetterUI/README.ru.md) | [BetterUI](mods/BetterUI/dist/BetterUI/) | Семь отдельных модулей интерфейса. Можно оставить только нужные DLL. |
| [BuffsReworked](mods/BuffsReworked/README.ru.md) | [BuffsReworked](mods/BuffsReworked/dist/BuffsReworked/) | Длительность усилений зависит от навыков. Изменены бонусы за убийства. |
| [GatheringSpeed](mods/GatheringSpeed/README.ru.md) | [GatheringSpeed](mods/GatheringSpeed/dist/GatheringSpeed/) | Скорость добычи растёт с уровнем навыка. Коэффициенты настраиваются. |
| [KeepInventory](mods/KeepInventory/README.ru.md) | [KeepInventory](mods/KeepInventory/dist/KeepInventory/) | После смерти сохраняются инвентарь и экипировка. |

## Установка

1. Установите BepInEx 5 с HarmonyX и закройте игру.
2. В разделе [Releases](https://github.com/anfimka/CursebreakerMods/releases) → Assets скачайте нужные ZIP. Ссылки в таблице открывают папки сборок, где можно выбрать отдельную DLL и нажать **Download raw file**.
3. Распакуйте каждую выбранную папку в `BepInEx/plugins/`. Проверьте путь на примере `BepInEx/plugins/KeepInventory/KeepInventory.dll`. Удалите дубликаты старых DLL.
4. Для русского языка установите [CursebreakerRu](https://github.com/anfimka/CursebreakerRu) из отдельного репозитория. Английский встроен в моды. Для других языков есть [инструкция](localization/TRANSLATING.ru.md).

## Исходники

В каждой папке мода есть исходники в `modules/` и скрипты сборки в `tools/`. Код, документация и шаблоны распространяются по [MIT](LICENSE). [Сборка форка](CONTRIBUTING.md).
