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
