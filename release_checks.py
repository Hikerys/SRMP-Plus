"""Bind a release artifact to its exact source inputs and canonical version."""
import json
import re
from hashlib import sha256


def metadata(root):
    data = json.loads((root / "SRMP/modinfo.json").read_text(encoding="utf-8-sig"))
    version = data["version"]
    if (not re.fullmatch(r"[0-9]{2}\.([1-9]|1[0-2])\.[1-9][0-9]{0,4}", version)
            or int(version.split(".")[-1]) > 65534):
        raise ValueError(f"Expected YY.M.N, got {version}.")
    if data["name"] != "SRMP+" or data["author"] != "Hikerys":
        raise ValueError("Check mod name and author.")
    return version


def receipt(root, dll):
    inputs = [root / "build-standalone.py", root / "SRMP/SRMP.csproj", root / "SRMP/modinfo.json"]
    for path in (root / "SRMP").rglob("*.cs"):
        if not {"bin", "obj"}.intersection(path.relative_to(root).parts):
            inputs.append(path)
    digest = sha256()
    for path in sorted(inputs, key=lambda p: p.relative_to(root).as_posix()):
        digest.update(path.relative_to(root).as_posix().encode() + b"\0")
        digest.update(sha256(path.read_bytes()).digest())
    return {"version": metadata(root), "dll": sha256(dll).hexdigest(), "inputs": digest.hexdigest()}


def validate(root, dll):
    info = receipt(root, dll)
    record = json.loads((root / "output/SRMP.build.json").read_text(encoding="utf-8"))
    if info != record or (root / "SRMP/modinfo.json").read_bytes() not in dll:
        raise ValueError("Stale assembly or changed source files. Rebuild and test before packaging.")
    version = info["version"]
    for doc in ("README.md", "README-RU.md"):
        if (root / doc).read_text(encoding="utf-8").splitlines()[0] != f"# SRMP+ {version}":
            raise ValueError(f"Version mismatch in {doc}.")
    report = (root / "TESTS.md").read_text(encoding="utf-8")
    if report.splitlines()[0] != f"# SRMP+ test report {version}" or info["dll"] not in report:
        raise ValueError("Test report does not match the assembly version and hash.")
    return info
