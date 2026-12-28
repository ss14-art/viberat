"""Check localized guide pages without treating SS14 markup as strict XML."""

import re
from collections import Counter
from pathlib import Path


def markup(text):
    tags = re.findall(r"<[^>]+>|\[[^\]]+\]", text)
    return [re.sub(r'(\b(?:Caption|Text|textlink)=")[^"]*"', r'\1"', tag) for tag in tags]


def check(root):
    original = root / "Guidebook"
    russian = root / "_Rat/ru-RU/Guidebook"
    pages = {p.relative_to(original) for p in original.rglob("*.xml")}
    translated = {p.relative_to(russian) for p in russian.rglob("*.xml")}
    for path in sorted(pages - translated):
        yield f"{path}: missing Russian page"
    for path in sorted(translated - pages):
        yield f"{path}: no corresponding English page"
    for path in sorted(pages & translated):
        source = (original / path).read_text(encoding="utf-8-sig")
        target = (russian / path).read_text(encoding="utf-8-sig")
        if not re.search("[А-Яа-яЁё]", target):
            yield f"{path}: no Russian text"
        before, after = markup(source), markup(target)
        if before != after:
            yield f"{path}: markup differs, missing {Counter(before) - Counter(after)}, added {Counter(after) - Counter(before)}"


if __name__ == "__main__":
    errors = list(check(Path("Resources/ServerInfo")))
    for error in errors:
        print(error)
    raise SystemExit(bool(errors))
