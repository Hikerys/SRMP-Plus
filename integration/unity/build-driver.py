"""Build the headless Unity test mod separately from the SRMP+ release."""
import argparse
from pathlib import Path
import subprocess


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("sdk", type=Path)
    parser.add_argument("managed", type=Path)
    parser.add_argument("framework", type=Path)
    parser.add_argument("srmp", type=Path)
    parser.add_argument("test_directory", type=Path)
    args = parser.parse_args()
    args.test_directory.mkdir(parents=True, exist_ok=True)
    compiler, = args.sdk.glob("sdk/*/Roslyn/bincore/csc.dll")
    refs = [args.framework / (name + ".dll") for name in ("mscorlib", "System", "System.Core")]
    refs.extend((args.framework / "Facades").glob("*.dll"))
    refs.extend(args.managed / (name + ".dll") for name in (
        "UnityEngine", "UnityEngine.UI", "Unity.TextMeshPro", "UnityCoreMod", "Assembly-CSharp", "Assembly-CSharp-firstpass", "0Harmony"
    ))
    refs.extend(args.managed.glob("UnityEngine.*Module.dll"))
    refs.append(args.srmp)
    subprocess.run([
        str(args.sdk / "dotnet"), str(compiler), "/nologo", "/noconfig", "/nostdlib+",
        "/target:library", "/langversion:latest", "/optimize+",
        "/out:" + str(args.test_directory / "ZIntegration.dll"),
        *("/reference:" + str(path) for path in refs),
        str(Path(__file__).with_name("SessionDriver.cs")),
    ], check=True)


if __name__ == "__main__":
    main()
