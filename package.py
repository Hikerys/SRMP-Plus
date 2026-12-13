#!/usr/bin/env python3
"""Build a reproducible source archive and two graphical installers for SRMP+."""
import argparse
from hashlib import sha256
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from release_checks import validate

ROOT = Path(__file__).resolve().parent
SOURCES = ("SRMP.sln", "BASE_COMMIT.txt", "README.md", "LICENSE", "build-standalone.py",
           "release_checks.py", "package.py", ".editorconfig", ".gitattributes",
           ".gitignore", "CREDITS.md", "THIRD-PARTY.txt", "TESTS.md", "README-RU.md",
           "BUILD.md", "installer/GO-LICENSE.txt", "installer/go.mod")
SKIP = {"obj", "bin", "__pycache__", ".vs"}


def source_files(root):
    for name in SOURCES:
        yield root / name
    for folder in ("SRMP", "tests", "integration", "direct-tests", "installer"):
        for path in sorted((root / folder).rglob("*")):
            relative = path.relative_to(root)
            if SKIP.intersection(relative.parts):
                continue
            if path.is_symlink():
                raise ValueError(f"Unexpected link in source tree: {relative}")
            if (path.is_file() and (path.suffix in {".cs", ".csproj", ".md", ".py", ".go"}
                    or relative.as_posix() in {"SRMP/modinfo.json", "SRMP/Console/Console Commands.txt"})):
                yield path


def archive(path, files, executable=None):
    if len(files) != len({name.casefold() for name in files}):
        raise ValueError("Duplicate archive paths.")
    with ZipFile(path, "w") as package:
        for name, data in sorted(files.items()):
            item = ZipInfo(name)
            item.create_system = 3
            item.external_attr = (0o100755 if name == executable else 0o100644) << 16
            package.writestr(item, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(path) as package:
        if package.testzip() is not None:
            raise OSError(f"Archive verification failed: {path}")
    return sha256(path.read_bytes()).hexdigest()


def build_installers(root, stage, info, dll):
    work = stage / "go"
    work.mkdir()
    for path in [root / "installer/go.mod", *(root / "installer").glob("*.go")]:
        shutil.copyfile(path, work / path.name)
    (work / "SRMP.dll").write_bytes(dll)
    env = dict(os.environ, CGO_ENABLED="0", GOTOOLCHAIN="local", GOPROXY="off",
               GOFLAGS="-buildvcs=false", GOWORK="off")
    subprocess.run(["go", "test", "-count=1", "."], cwd=work, env=env, check=True)
    for system, filename in (("Windows", "Install-SRMP-Plus.exe"), ("Linux", "Install-SRMP-Plus")):
        flags = f"-s -w -X main.version={info['version']} -X main.modHash={info['dll']}"
        if system == "Windows":
            flags += " -H windowsgui"
        env.update(GOOS=system.lower(), GOARCH="amd64")
        subprocess.run(["go", "build", "-trimpath", "-ldflags", flags, "-o", filename, "."],
                       cwd=work, env=env, check=True)
        binary = (work / filename).read_bytes()
        if dll not in binary or info["dll"].encode("ascii") not in binary:
            raise ValueError("The installer does not contain the tested mod.")
        yield system, filename, binary


def package_release(root):
    out = root / "output"
    dll = (out / "SRMP.dll").read_bytes()
    info = validate(root, dll)
    name = "SRMP-Plus-" + info["version"]
    source = {f"{name}/{path.relative_to(root).as_posix()}": path.read_bytes()
              for path in source_files(root)}
    common = {f: (root / f).read_bytes() for f in (
        "README.md", "README-RU.md", "THIRD-PARTY.txt", "CREDITS.md", "TESTS.md")}
    common.update({
        "LICENSE.txt": (root / "LICENSE").read_bytes(),
        "GO-LICENSE.txt": (root / "installer/GO-LICENSE.txt").read_bytes(),
        "CONSOLE.txt": (root / "SRMP/Console/Console Commands.txt").read_bytes(),
    })
    with tempfile.TemporaryDirectory(dir=out) as folder:
        stage = Path(folder)
        target = stage / f"{name}-Source.zip"
        sums = [f"{archive(target, source)}  {target.name}\n"]
        for system, filename, binary in build_installers(root, stage, info, dll):
            target = stage / f"{name}-{system}.zip"
            value = archive(target, {**common, filename: binary}, executable=filename)
            sums.append(f"{value}  {target.name}\n")
        (stage / f"{name}-SHA256SUMS.txt").write_bytes("".join(sums).encode("ascii"))
        (stage / "SHA256SUMS.txt").write_bytes((info["dll"] + "  SRMP.dll\n").encode("ascii"))
        for path in sorted(stage.iterdir()):
            if path.is_file():
                path.replace(out / path.name)
    print("".join(sums), end="")


if __name__ == "__main__":
    argparse.ArgumentParser(description=__doc__).parse_args()
    package_release(ROOT)
