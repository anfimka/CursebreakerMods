# Translate the mods

[Русский](TRANSLATING.ru.md) · [Project](../README.md)

ModLocalization 1.1 reads one language pack at startup. The mods have English defaults. You can translate the interface and setting descriptions without recompiling. Game text, names supplied by the game, configuration keys and logs are separate.

## Make a pack

1. Copy [templates](templates/) to a new folder called `Mods`. Set `Culture.txt` to a .NET culture such as `de-DE` or `pl-PL`. This controls number formatting. The translated text comes from the JSON files. Omitting the file selects the legacy Russian number format.
2. Translate the values on the right. Start with `Common.json` for shared terms and units. Then edit BetterUI, BuffsReworked and GatheringSpeed. KeepInventory has no interface strings.
3. Save as UTF-8. Keep file names, key case, leading and trailing spaces, escaped line breaks, markup and numbered placeholders. You may reorder placeholders. Some values are parts of a sentence. Check their neighbours in [the source](../mods/).

For example, the English entry in BetterUI.json is

```json
"HealthPool": "Health {0} of {1}"
```

A German translation could be

```json
"HealthPool": "Gesundheit {0} von {1}"
```

## Check and install

Run this from the repository root with Python 3.10+ and the path to your copy.

```powershell
python -X utf8 localization/tools/verify-mods.py --check ./Mods
```

The check requires all four JSON files, including entries you left in English. It compares keys, placeholders, line breaks and tags. To export updated defaults after source changes, use `--export ./NewTemplates` with a new directory.

Close the game. Create `BepInEx/plugins/ModLocalization/` and place [ModLocalization.dll](dist/ModLocalization/ModLocalization.dll) and your entire `Mods/` folder inside it. Install the desired mod separately. Use only one copy of the provider. If you have CursebreakerRu, back up its Mods folder outside plugins and replace that folder instead. Its game translation remains Russian while the original plugin is installed.

Restart and check item comparisons, Left Shift details and decimal numbers. Missing or empty entries use English defaults. Inspect BepInEx/LogOutput.log for dictionary errors. To return to built-in English, remove the provider DLL while the game is closed. For a pack you distribute, include the [license](../LICENSE) and omit the game dictionary and original Russian plugin.
