# Моды для The Black Grimoire: Cursebreaker

[English](README.md) · [Скачать BepInEx 5 для Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip) · [Русификатор](https://github.com/anfimka/CursebreakerRu) · [Сообщить об ошибке](https://github.com/anfimka/CursebreakerMods/issues)

Каждый мод работает самостоятельно. Откройте страницу нужного мода, чтобы скачать файлы и посмотреть настройки.

| Мод | Что меняется в игре |
| --- | --- |
| [BetterUI](mods/BetterUI/README.ru.md) | Семь модулей на выбор. Сравнивайте экипировку, смотрите параметры заклинаний и узнавайте бонусы черт до их изучения. |
| [BuffsReworked](mods/BuffsReworked/README.ru.md) | Длительность восьми усилений растёт вместе с навыком. С 100-го уровня они действуют до смерти или выхода из игры. |
| [GatheringSpeed](mods/GatheringSpeed/README.ru.md) | Чем выше навык, тем быстрее добыча. Рубку, горное дело, рыбалку и сбор ресурсов для алхимии можно настроить отдельно. |
| [KeepInventory](mods/KeepInventory/README.ru.md) | После смерти вещи остаются в инвентаре, а экипировка — на персонаже. |

## Первая установка на Windows

1. Закройте игру. В библиотеке Steam нажмите правой кнопкой на игру и выберите **Управление → Просмотреть локальные файлы**. В открывшейся папке находится `Cursebreaker.exe`.
2. Если BepInEx 5 уже установлен, переходите к следующему шагу. Иначе скачайте [BepInEx 5 для Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip), распакуйте содержимое архива в папку игры. Файл `winhttp.dll` должен лежать рядом с `Cursebreaker.exe`. Запустите игру один раз и закройте её.
3. Скачайте DLL со страницы мода. В `BepInEx/plugins/` создайте папку с названием мода и положите туда DLL. Например, `BepInEx/plugins/KeepInventory/KeepInventory.dll`.
4. Запустите игру. По умолчанию моды работают на английском. Для русского языка достаточно один раз установить [CursebreakerRu](https://github.com/anfimka/CursebreakerRu).

**Удобнее скачать всё сразу?** Откройте [общий архив](https://github.com/anfimka/CursebreakerMods/archive/refs/heads/main.zip), перейдите в `mods`, выберите мод и скопируйте папку из его каталога `dist` в `BepInEx/plugins/`. Если скачали отдельный ZIP из [Releases](https://github.com/anfimka/CursebreakerMods/releases), папка мода лежит прямо в архиве.

## Обновление и удаление

Закройте игру. Для обновления замените старые DLL, для удаления уберите папку мода. Оставляйте только одну копию каждой DLL. Настройки хранятся отдельно в `BepInEx/config/`.

## Авторство

**anfimka** разработал моды и ModLocalization при поддержке ChatGPT (Codex). Помощь включала написание кода, тесты, перевод и документацию.

[Перевести моды](localization/TRANSLATING.ru.md) · [Помочь проекту](CONTRIBUTING.md) · [Лицензия MIT](LICENSE)
