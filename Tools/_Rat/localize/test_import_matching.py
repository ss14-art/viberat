import tempfile
import unittest
from pathlib import Path

from import_matching import acceptable, apply_report, catalog


class ImportMatchingTest(unittest.TestCase):
    def test_rejects_suspicious_or_less_specific_values(self):
        self.assertFalse(acceptable("ent-A.suffix", "Заполнено", "Заполненный"))
        self.assertFalse(acceptable("ent-A", "Предмет", "Адмемы"))
        self.assertFalse(acceptable("ent-A", "Предмет", "Salvage Ruleset"))
        self.assertTrue(acceptable("ent-A", "Appearance", "Внешность"))

    def test_report_requires_unchanged_unique_key(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            path = root / "sample.ftl"
            path.write_text("label = Старое\n", encoding="utf8")
            row = {"key": "label", "path": "sample.ftl", "before": "Старое", "after": "Новое"}
            apply_report(root, [row])
            self.assertEqual(path.read_text(encoding="utf8"), "label = Новое\n")
            with self.assertRaises(ValueError):
                apply_report(root, [row])
            path.write_text("label = Один\nlabel = Два\n", encoding="utf8")
            self.assertIsNone(catalog(root)["label"])

    def test_preserves_indentation_for_continued_values(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            path = root / "sample.ftl"
            path.write_text("label =\n    Old text\n", encoding="utf8")
            apply_report(root, [{"key": "label", "path": "sample.ftl",
                                 "before": "    Old text", "after": "Новый текст"}])
            self.assertEqual(path.read_text(encoding="utf8"), "label =\n    Новый текст\n")


if __name__ == "__main__":
    unittest.main()
