# Моды для The Black Grimoire: Cursebreaker

[English](README.md) · [Скачать BepInEx 5 для Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) · [Русификатор](https://github.com/anfimka/CursebreakerRu) · [Сообщить об ошибке](https://github.com/anfimka/CursebreakerMods/issues)

Каждый мод работает самостоятельно. Выберите ZIP в [Releases](https://github.com/anfimka/CursebreakerMods/releases/latest). Настройки описаны на странице каждого мода.

| Мод | Что меняется в игре | Скачать |
| --- | --- | --- |
| [BetterUI](mods/BetterUI/README.ru.md) | Семь модулей на выбор. Сравнивайте экипировку, смотрите параметры заклинаний и узнавайте бонусы черт до их изучения. | [BetterUI.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BetterUI.zip) |
| [BuffsReworked](mods/BuffsReworked/README.ru.md) | Длительность восьми усилений растёт вместе с навыком. С 100-го уровня они действуют до смерти или выхода из игры. | [BuffsReworked.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/BuffsReworked.zip) |
| [GatheringSpeed](mods/GatheringSpeed/README.ru.md) | Чем выше навык, тем быстрее добыча. Рубку, горное дело, рыбалку и сбор ресурсов для алхимии можно настроить отдельно. | [GatheringSpeed.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/GatheringSpeed.zip) |
| [KeepInventory](mods/KeepInventory/README.ru.md) | После смерти вещи остаются в инвентаре, а экипировка — на персонаже. | [KeepInventory.zip](https://github.com/anfimka/CursebreakerMods/releases/latest/download/KeepInventory.zip) |

## Первая установка на Windows

1. Закройте игру. В библиотеке Steam нажмите правой кнопкой на игру и выберите **Управление → Просмотреть локальные файлы**. В открывшейся папке находится `Cursebreaker.exe`.
2. Если BepInEx 5 уже установлен, переходите к следующему шагу. Иначе скачайте [BepInEx 5 для Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip), распакуйте содержимое архива в папку игры. Файл `winhttp.dll` должен лежать рядом с `Cursebreaker.exe`. Запустите игру один раз и закройте её.
3. Перетащите папку мода из ZIP в `BepInEx/plugins/`. Например, для KeepInventory получится `BepInEx/plugins/KeepInventory/KeepInventory.dll`.
4. Запустите игру. По умолчанию моды работают на английском. Для русского языка достаточно один раз установить [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

Для русского языка ModLocalization уже входит в CursebreakerRu. Отдельный архив ModLocalization нужен для переводов на другие языки.

## Обновление и удаление

Закройте игру. Для обновления замените старые DLL, для удаления уберите папку мода. Оставляйте только одну копию каждой DLL. Настройки хранятся отдельно в `BepInEx/config/`.

## Авторство

**anfimka** разработал моды и ModLocalization. ИИ-помощник проекта — **Astra 6.3**. В разработке, переводе и тестировании также помогал ChatGPT (Codex).

[Перевести моды](localization/TRANSLATING.ru.md) · [Помочь проекту](CONTRIBUTING.md) · [Лицензия MIT](LICENSE)
