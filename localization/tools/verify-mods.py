"""Check the source tree against the dictionaries before packaging."""
import argparse
import json
import re
from collections import Counter
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--export", type=Path, help="write English templates to a new directory")
parser.add_argument("--check", type=Path, help="check a translated Mods folder")
args = parser.parse_args()
root = Path(__file__).resolve().parents[2]
package = root / "localization/templates"
catalogs = {}
for path in sorted(package.glob("*.json")):
    entries = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=list)
    catalog = dict(entries)
    if len(catalog) != len(entries) or not all(isinstance(s, str) and s.strip() for s in catalog.values()):
        raise ValueError(f"{path}: duplicate or empty translation")
    catalogs[path.stem] = catalog

common = catalogs["Common"]
used = {name: set() for name in catalogs}
english = {}
calls = re.compile(r'Loc\.(Get|Format)\("(\w+)",\s*("(?:[^"\\]|\\.)*")')
tokens = re.compile(r'\{\d+(?:[^}]*)\}|</?[^>]+>|\n')
clients = set()
for project in sorted((root / "mods").iterdir()):
    if not project.is_dir():
        continue
    for path in project.glob("modules/*/*.cs"):
        text = path.read_text(encoding="utf-8-sig")
        if path.name == "Loc.cs":
            clients.add(text.replace('Table("' + project.name + '")', 'Table("MOD")'))
        if path.name != "LegacyConfig.cs" and re.search(r'[А-Яа-яЁё]', text):
            raise ValueError(f"{path}: unexpected Cyrillic text")
        found = calls.findall(text)
        if len(found) != len(re.findall(r'Loc\.(Get|Format)\(', text)):
            raise ValueError(f"{path}: use literal localization keys and defaults")
        for method, key, literal in found:
            group = "Common" if key in common else project.name
            en = json.loads(literal)
            reference = catalogs[group].get(key, en) if args.export else catalogs[group][key]
            if english.setdefault((group, key), en) != en:
                raise ValueError(f"{path}: conflicting fallback for {key}")
            if Counter(tokens.findall(en)) != Counter(tokens.findall(reference)):
                raise ValueError(f"{path}: placeholders, tags or line breaks differ for {key}")
            if method == "Format":
                reference.format(*range(16))
            used[group].add(key)
if len(clients) != 1:
    raise ValueError("Localization clients differ")
for group, values in catalogs.items():
    unused = values.keys() - used[group]
    if unused and not args.export:
        raise ValueError(f"{group}: unused keys {sorted(unused)}")
    print(f"{group}: {len(values)}")
print(f"Verified {len(english)} translation keys")

templates = root / "localization/templates"
if args.export:
    args.export.mkdir(parents=True, exist_ok=False)
    (args.export / "Culture.txt").write_text("en-US\n", encoding="utf-8")
if args.check:
    code = (args.check / "Culture.txt").read_text(encoding="utf-8-sig").strip()
    if not re.fullmatch(r"[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8})*", code):
        raise ValueError(f"Invalid Culture.txt: {code}")
    extra = {path.stem for path in args.check.glob("*.json")} - catalogs.keys()
    if extra:
        raise ValueError(f"Unknown catalogs: {extra}")
for group in catalogs:
    source = {key: en for (name, key), en in english.items() if name == group}
    file = group + ".json"
    if args.export:
        (args.export / file).write_text(json.dumps(source, ensure_ascii=False, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    else:
        if json.loads((templates / file).read_text(encoding="utf-8")) != source:
            raise ValueError(f"{file}: regenerate English templates with --export")
    if args.check:
        entries = json.loads((args.check / file).read_text(encoding="utf-8-sig"), object_pairs_hook=list)
        target = dict(entries)
        if len(entries) != len(target) or target.keys() != source.keys():
            raise ValueError(f"{file}: duplicate or mismatched keys {target.keys() ^ source.keys()}")
        for key, en in source.items():
            value = target[key]
            if not isinstance(value, str) or not value.strip() or Counter(tokens.findall(value)) != Counter(tokens.findall(en)):
                raise ValueError(f"{file}: invalid value, formatting or placeholders at {key}")
            value.format(*range(16))
if args.check:
    print(f"Validated {code}: {len(english)} keys")
