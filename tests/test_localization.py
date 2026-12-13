"""Check the menu, system messages, command help and localized transport errors."""
import re
import unittest
from pathlib import Path
from string import Formatter

source = Path(__file__).resolve().parents[1] / "SRMP"
catalog = source / "Custom UI" / "Localization.cs"
entries = re.findall(r'^\s*\{ "([^"]+)", "([^"]+)" \},$', catalog.read_text(encoding="utf-8-sig"), re.M)


class LanguageTests(unittest.TestCase):
    def test_dictionary(self):
        self.assertEqual(len(entries), len(dict(entries)))
        self.assertGreater(len(entries), 100)
        def fields(text):
            return sorted(key for _, key, _, _ in Formatter().parse(text) if key is not None)
        for ru, en in entries:
            with self.subTest(key=ru):
                self.assertNotRegex(en, '[А-Яа-яЁё]')
                self.assertEqual(fields(ru), fields(en))

    def test_keys(self):
        known = dict(entries)
        for path in source.rglob('*.cs'):
            if path == catalog or path.name == 'ChatFont.cs':
                continue
            for text in re.findall(r'"([^"\n]*[А-Яа-яЁё][^"\n]*)"', path.read_text(encoding="utf-8-sig")):
                if text == 'Русский' or text.startswith('{username} открыл запись'):
                    continue
                self.assertIn(text, known, str(path))

    def test_switches(self):
        menu = (source / "Custom UI" / "MultiplayerUI.cs").read_text(encoding="utf-8-sig")
        for code in ('auto', 'ru', 'en'):
            self.assertIn('LanguageButton("' + code + '",', menu)


if __name__ == '__main__':
    unittest.main()
