import re
import subprocess
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
REFERENCES = re.compile(
    r"""(?:Loc\.GetString|_loc\.GetString|_localization\.GetString)\(\s*"([a-zA-Z][\w-]*)"\s*[,)]"""
    r"""|\{Loc\s+['"]([a-zA-Z][\w-]*)['"]"""
)
MESSAGES = re.compile(r"(?m)^([a-zA-Z][\w-]*)\s*=")


class CodeLocalizationTest(unittest.TestCase):
    def test_literal_references_exist_in_both_languages(self):
        paths = subprocess.check_output(
            ["git", "ls-files", "Content.Client", "Content.Shared", "Content.Server"],
            cwd=ROOT, text=True, encoding="utf-8",
        ).splitlines()
        references = {}
        for name in paths:
            path = ROOT / name
            if path.suffix not in (".cs", ".xaml") or not path.is_file():
                continue
            for match in REFERENCES.finditer(path.read_text(encoding="utf-8-sig")):
                references.setdefault(match[1] or match[2], name)

        for language in ("en-US", "ru-RU"):
            catalog = set()
            for root in (ROOT / "Resources/Locale", ROOT / "RobustToolbox/Resources/Locale"):
                for path in (root / language).rglob("*.ftl"):
                    catalog.update(MESSAGES.findall(path.read_text(encoding="utf-8-sig")))
            missing = {key: references[key] for key in sorted(references.keys() - catalog)}
            self.assertEqual(missing, {}, language)


if __name__ == "__main__":
    unittest.main()
