#!/usr/bin/env python3
"""Rebuild SRMP+ Standalone using local Slime Rancher and .NET 4.7.2 files."""

import argparse
import json
import subprocess
import tempfile
import xml.etree.ElementTree as ET
from datetime import datetime, timedelta, timezone
from pathlib import Path

from release_checks import metadata, receipt


def next_version(current, today):
    year, month, number = map(int, current.split("."))
    period = today.year % 100, today.month
    number = number + 1 if (year, month) == period else 1
    if number > 65534:
        raise ValueError("Monthly build counter exceeds the .NET assembly limit.")
    return f"{period[0]:02d}.{period[1]}.{number}"


def version_changes(root, current, version):
    changes = {}
    for filename, marker in [
        ("SRMP/modinfo.json", f'"version": "{current}"'),
        ("SRMP/Globals.cs", f'const string DisplayVersion = "{current}"'),
        ("README.md", f"# SRMP+ {current}"),
        ("README-RU.md", f"# SRMP+ {current}"),
    ]:
        path = root / filename
        original = path.read_bytes()
        if marker.encode() not in original:
            raise ValueError(f"{filename} does not match release {current}.")
        replacement = original.replace(marker.encode(), marker.replace(current, version).encode())
        if filename.startswith("README"):
            replacement = replacement.replace(f"/download/{current}/".encode(), f"/download/{version}/".encode())
            replacement = replacement.replace(f"SRMP-Plus-{current}-".encode(), f"SRMP-Plus-{version}-".encode())
        changes[path] = original, replacement
    return changes


def build(dotnet_root, managed, framework, output, rebuild=False):
    root = Path(__file__).resolve().parent
    project_dir = root / "SRMP"
    if output.name != "SRMP.dll":
        raise ValueError("The loader requires the assembly name SRMP.dll.")
    current = metadata(root)
    today = datetime.now(timezone(timedelta(hours=3))).date()
    version = current if rebuild else next_version(current, today)
    changes = version_changes(root, current, version)
    project = ET.parse(project_dir / "SRMP.csproj")
    namespace = {"ms": "http://schemas.microsoft.com/developer/msbuild/2003"}
    compilers = list(dotnet_root.glob("sdk/*/Roslyn/bincore/csc.dll"))
    if len(compilers) != 1:
        raise SystemExit("Pass a .NET SDK directory containing exactly one SDK.")

    references = {
        framework / "mscorlib.dll",
        project_dir.parent / "Libs" / "Assembly-CSharp_publicized.dll",
    }
    for item in project.findall(".//ms:Reference", namespace):
        name = item.get("Include").split(",", 1)[0]
        if name in {"Assembly-CSharp_publicized", "SRML"}:
            continue
        game_reference = managed / f"{name}.dll"
        references.add(game_reference if item.find("ms:HintPath", namespace) is not None
                       else framework / f"{name}.dll")
    references.update(managed.glob("UnityEngine.*Module.dll"))
    references.update((framework / "Facades").glob("*.dll"))

    missing = [str(path) for path in sorted(references) if not path.is_file()]
    if missing:
        raise SystemExit("Missing reference assemblies:\n" + "\n".join(missing))

    args = [
        "/noconfig", "/nologo", "/nostdlib+", "/target:library", "/unsafe+",
        "/deterministic+", "/optimize+", "/langversion:latest",
        "/define:__CONSTRAINED__;Standalone",
        f'/pathmap:"{root}"=.',
    ]
    args += [f'/reference:"{path}"' for path in sorted(references)]
    for item in project.findall(".//ms:Compile", namespace):
        pattern = item.get("Include").replace("\\", "/")
        for path in sorted(project_dir.glob(pattern)):
            if not set(path.relative_to(project_dir).parts) & {"obj", "bin"}:
                args.append(f'"{path}"')
    for item in project.findall(".//ms:EmbeddedResource", namespace):
        resource = item.get("Include").replace("\\", "/")
        resource_name = resource.replace("/", ".")
        args.append(f'/resource:"{project_dir / resource}",SRMultiplayer.{resource_name}')

    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output.parent) as temp_dir:
        staged = Path(temp_dir) / output.name
        args.append(f'/out:"{staged}"')
        response = Path(temp_dir) / "compile.rsp"
        response.write_text("\n".join(args[1:]) + "\n", encoding="utf-8")
        try:
            if not rebuild:
                for path, (_, updated) in changes.items():
                    path.write_bytes(updated)
            subprocess.run(
                [str(dotnet_root / "dotnet"), str(compilers[0]), args[0], f"@{response}"],
                check=True,
            )
            record = Path(temp_dir) / "SRMP.build.json"
            record.write_text(json.dumps(receipt(root, staged.read_bytes()), indent=2) + "\n", encoding="utf-8")
            record.replace(output.with_suffix(".build.json"))
            staged.replace(output)
        except BaseException:
            if not rebuild:
                for path, (original, _) in changes.items():
                    path.write_bytes(original)
            raise
    print(f"Built SRMP+ {version}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rebuild", action="store_true", help="Reproduce this build without incrementing its version.")
    parser.add_argument("dotnet_root", type=Path)
    parser.add_argument("game_managed", type=Path)
    parser.add_argument("framework_472", type=Path)
    parser.add_argument("output", type=Path, help="Output path ending in SRMP.dll")
    arguments = parser.parse_args()
    build(
        arguments.dotnet_root.resolve(), arguments.game_managed.resolve(),
        arguments.framework_472.resolve(), arguments.output.resolve(), rebuild=arguments.rebuild,
    )
