"""Release guards for version, source, binary and documentation consistency."""
import json
from hashlib import sha256
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import release_checks


def digest(data):
    return sha256(data).hexdigest()


class ReleaseTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        (self.root / "SRMP").mkdir()
        (self.root / "output").mkdir()
        for path in ("build-standalone.py", "SRMP/SRMP.csproj", "SRMP/Example.cs"):
            (self.root / path).touch()
        self.manifest = self.root / "SRMP/modinfo.json"
        self.version = "27.1.1"
        self.write_version(self.version)
        self.dll = b"example" + self.manifest.read_bytes()
        record = release_checks.receipt(self.root, self.dll)
        (self.root / "output/SRMP.build.json").write_text(json.dumps(record), encoding="utf-8")
        for doc in ("README.md", "README-RU.md"):
            (self.root / doc).write_text(f"# SRMP+ {self.version}\n", encoding="utf-8")
        (self.root / "TESTS.md").write_text(
            f"# SRMP+ test report {self.version}\n{digest(self.dll)}\n", encoding="utf-8")

    def write_version(self, version):
        self.manifest.write_text(json.dumps({"name": "SRMP+", "author": "Hikerys",
                                             "version": version}), encoding="utf-8")

    def test_version_format(self):
        for version in ("27.1.1", "27.12.65534", "00.2.100"):
            self.write_version(version)
            self.assertEqual(release_checks.metadata(self.root), version)
        for version in ("7.1.1", "27.01.1", "27.1.01", "27.13.1", "27.1.0", "27.1.65535"):
            self.write_version(version)
            with self.assertRaises(ValueError):
                release_checks.metadata(self.root)

    def test_reject_stale_release(self):
        self.assertEqual(release_checks.validate(self.root, self.dll)["version"], self.version)
        with self.assertRaises(ValueError):
            release_checks.validate(self.root, self.dll + b"changed")
        for name in ("SRMP/Example.cs", "README-RU.md", "TESTS.md"):
            path = self.root / name
            original = path.read_bytes()
            path.write_bytes(b"changed")
            with self.subTest(path=name), self.assertRaises(ValueError):
                release_checks.validate(self.root, self.dll)
            path.write_bytes(original)
        self.write_version("27.1.2")
        with self.assertRaises(ValueError):
            release_checks.validate(self.root, self.dll)


if __name__ == "__main__":
    unittest.main()
