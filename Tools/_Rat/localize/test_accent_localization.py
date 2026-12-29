import re
import unittest
from pathlib import Path

import yaml


ROOT = Path(__file__).resolve().parents[3] / "Resources"


class AccentLocalizationTest(unittest.TestCase):
    def test_word_replacement_keys_are_localized(self):
        prototypes = yaml.safe_load(
            (ROOT / "Prototypes/Accents/word_replacements.yml").read_text(encoding="utf8")
        )
        keys = {
            key
            for prototype in prototypes
            for pair in (prototype.get("wordReplacements") or {}).items()
            for key in pair
        }
        catalogs = {}
        for language in ("en-US", "ru-RU"):
            catalog = {}
            for path in (ROOT / "Locale" / language).rglob("*.ftl"):
                if not path.is_file():
                    continue
                for match in re.finditer(r"(?m)^([a-zA-Z][\w-]*) = (.*)$", path.read_text(encoding="utf8")):
                    if match[1] in keys:
                        self.assertNotIn(match[1], catalog)
                        catalog[match[1]] = match[2]
            self.assertEqual(keys - catalog.keys(), set(), language)
            catalogs[language] = catalog

        russian = catalogs["ru-RU"]
        for prototype in prototypes:
            if prototype["id"] == "chatsanitize":
                continue  # These patterns deliberately contain regular expression syntax.
            seen = {}
            for source, target in (prototype.get("wordReplacements") or {}).items():
                with self.subTest(accent=prototype["id"], source=source):
                    word, replacement = russian[source], russian[target]
                    for value in (word, replacement):
                        self.assertRegex(value, "[А-Яа-яЁё]")
                        self.assertNotRegex(value, "[A-Za-z]")
                    self.assertNotRegex(word, r"[.\[\]{}()*+?\\|^$]")
                    self.assertEqual(seen.setdefault(word.casefold(), replacement), replacement)


if __name__ == "__main__":
    unittest.main()
