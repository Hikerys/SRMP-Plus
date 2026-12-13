"""Calendar numbering checks independent of the current date and the game."""
from datetime import date
from pathlib import Path
import runpy
import sys
import unittest

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root))
build = runpy.run_path(str(root / "build-standalone.py"))
next_version = build["next_version"]


class VersioningTests(unittest.TestCase):
    def test_calendar(self):
        for previous, day, expected in [
            ("28.12.4", date(2028, 12, 31), "28.12.5"),
            ("28.12.5", date(2029, 1, 1), "29.1.1"),
            ("27.1.7", date(2027, 2, 1), "27.2.1"),
            ("27.2.8", date(2028, 2, 1), "28.2.1"),
            ("27.2.99", date(2027, 2, 12), "27.2.100"),
        ]:
            with self.subTest(previous=previous, day=day):
                self.assertEqual(next_version(previous, day), expected)


if __name__ == "__main__":
    unittest.main()
