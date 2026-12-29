"""Preview matching Russian translations. Use --apply to update existing values."""

import argparse
import json
import re
from pathlib import Path

from fluent.syntax import FluentParser, ast

from prototype_fields import parents, prototype_rows, scalar


def catalog(root):
    result = {}
    parser = FluentParser()
    for path in sorted(root.rglob("*.ftl")):
        if not path.is_file():
            continue
        if path.with_name(path.name + ".license").exists():
            continue
        text = path.read_text("utf-8-sig")
        if "SPDX-" in text:
            continue
        for node in parser.parse(text).body:
            if not isinstance(node, ast.Message):
                continue
            fields = {"": node.value}
            fields.update({"." + attr.id.name: attr.value for attr in node.attributes})
            for attr, value in fields.items():
                if value is None:
                    continue
                key = node.id.name + attr
                entry = (path.relative_to(root), value.span.start, value.span.end,
                         text[value.span.start:value.span.end])
                result[key] = entry if key not in result else None
    return result


def entities(root):
    # Ambiguous definitions and partial overrides cannot safely be imported.
    result, ambiguous = {}, set()
    for priority, path, key, fields in prototype_rows(root):
        key = "ent-" + key
        if priority is not None or key in result:
            ambiguous.add(key)
            continue
        result[key] = (path, parents(fields.get("parent")), {
            field: scalar(fields.get(field))
            for field in ("name", "description", "suffix", "localizationId")
        })
    return {key: value for key, value in result.items() if key not in ambiguous}


def acceptable(key, before, after):
    if re.search(r"(?i)адмем|salvage ruleset|матринск|�|zzzz", after):
        return False
    if key.startswith("guide-entry-rules-"):
        return False
    colors = ("красн", "зелен", "зелён", "син", "желт", "жёлт", "бел", "черн", "чёрн",
              "фиолетов", "оранжев", "розов", "сер", "коричнев")
    def color_set(text):
        text = text.lower().replace("ё", "е")
        return {stem.replace("ё", "е") for stem in colors if stem.replace("ё", "е") in text}
    old_colors, new_colors = color_set(before), color_set(after)
    if old_colors and new_colors and old_colors != new_colors:
        return False
    if key.endswith(".suffix") and re.search("[А-Яа-яЁё]", before):
        return False
    if re.search("[А-Яа-яЁё]", before) and re.search(r"\b[a-zA-Z]{5,}\b", after):
        return False
    return key not in {"ent-CrateEmergencyBurnKit", "ent-CrateEmergencyBurnKit.desc"}


def apply_report(ru, report):
    local = catalog(ru)
    changes = {}
    for row in report:
        key = row["key"]
        entry = local.get(key)
        if not entry or entry[0] != Path(row["path"]) or entry[3] != row["before"]:
            raise ValueError(f"Stale report entry: {key}")
        if not acceptable(key, row["before"], row["after"]):
            continue
        path, start, end, current = entry
        value = row["after"].replace(" — ", " - ")
        if current[:1].isspace():
            value = re.match(r"\s*", current).group() + value.lstrip()
        if value == current or any(char in value for char in "\r\n{}[]<>"):
            continue
        changes.setdefault(path, []).append((start, end, value))
    for path, replacements in changes.items():
        file = ru / path
        text = file.read_text("utf8")
        for start, end, value in sorted(replacements, reverse=True):
            text = text[:start] + value + text[end:]
        file.write_text(text, encoding="utf8", newline="\n")
    print(sum(map(len, changes.values())), "fields in", len(changes), "files")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("donor", type=Path)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--report", type=Path)
    parser.add_argument("--apply-report", type=Path)
    args = parser.parse_args()
    target = Path(__file__).resolve().parents[3] / "Resources"
    donor = args.donor / "Resources"
    ru = target / "Locale/ru-RU"
    if args.apply_report:
        apply_report(ru, json.loads(args.apply_report.read_text(encoding="utf8")))
        return
    local = catalog(ru)
    remote = catalog(donor / "Locale/ru-RU")
    english = catalog(target / "Locale/en-US")
    original = catalog(donor / "Locale/en-US")
    own = entities(target / "Prototypes")
    other = entities(donor / "Prototypes")
    changes = {}
    report = []
    for key, entry in local.items():
        candidate = remote.get(key)
        if not entry or not candidate:
            continue
        path, start, end, current = entry
        value = candidate[3]
        if current == value or not re.search("[А-Яа-яЁё]", value):
            continue
        if re.search(r"(?i)arcane|арке[йи]н|trauma|корвакс|goob|токен\d|token\d|zzzz|�|[\r\n{}\[\]<>]", value):
            continue
        if re.search(r"[\r\n{}\[\]<>]", current):
            continue
        if key.startswith("ent-"):
            entity = key.split(".")[0]
            if entity not in own or entity not in other or own[entity][1:] != other[entity][1:]:
                continue
            field = {"": "name", ".desc": "description", ".suffix": "suffix"}.get(key[len(entity):])
            if not own[entity][2].get(field):
                continue
        else:
            src = english.get(key)
            ref = original.get(key)
            if not src or not ref or src[3] != ref[3]:
                continue
        if re.findall(r"\d+", current) != re.findall(r"\d+", value):
            continue
        if not acceptable(key, current, value):
            continue
        changes.setdefault(path, []).append((start, end, value))
        report.append({"key": key, "path": str(path), "before": current, "after": value})
    if args.report:
        args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_report(ru, report)
    else:
        print(sum(map(len, changes.values())), "fields in", len(changes), "files")


if __name__ == "__main__":
    main()
