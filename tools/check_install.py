#!/usr/bin/env python3
"""Checks that each package installs on its own: a blank project holding the package and only what its
package.json declares, which Unity must resolve and compile.

    python tools/check_install.py                 every package
    python tools/check_install.py quest graphsave  the packages whose name contains one of these
    python tools/check_install.py --list          the package names, as JSON (for the CI matrix)
    python tools/check_install.py --project <package> <folder>   writes the project only (CI runs Unity itself)
"""
import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
UNITY_VERSION = "6000.7.0f1"

# Packages of this publisher that live elsewhere. A package.json cannot point at git, so the project does.
_SAVE = "https://github.com/JoshuaLetessier/UnitySaveSystem.git?path=/Packages/{}#51a609a1a00b95b1c43fe5d7449342ddfcf3dc86"
EXTERNAL = {name: _SAVE.format(name) for name in ("com.faolline.savesystem.core", "com.faolline.savesystem.json")}


def read_packages():
    manifests = sorted(ROOT.glob("packages/*/*/package.json"))
    return {d["name"]: (p.parent, d) for p in manifests for d in [json.loads(p.read_text(encoding="utf-8-sig"))]}


def reference(target, start):
    """A relative path where one exists: CI runs Unity in a container that mounts the checkout elsewhere."""
    try:
        return Path(os.path.relpath(target, start)).as_posix()
    except ValueError:  # another drive on Windows
        return target.as_posix()


def write_project(folder, name, packages, extra=()):
    """The project manifest names the package and the Faolline packages it declares, directly or not."""
    wanted, pending = {}, [name]
    while pending:
        current = pending.pop()
        if current in wanted:
            continue
        if current in EXTERNAL:
            wanted[current] = EXTERNAL[current]
        elif current in packages:
            path, data = packages[current]
            wanted[current] = "file:" + reference(path, folder / "Packages")
            pending += [d for d in data.get("dependencies", {}) if d.startswith("com.faolline.")]
        else:
            sys.exit(f"{name}: depends on {current}, which is neither in this repository nor known elsewhere")
    wanted.update(extra)
    (folder / "Assets").mkdir(parents=True, exist_ok=True)
    (folder / "Packages").mkdir(exist_ok=True)
    (folder / "ProjectSettings").mkdir(exist_ok=True)
    (folder / "Packages" / "manifest.json").write_text(json.dumps({"dependencies": wanted}, indent=2))
    (folder / "ProjectSettings" / "ProjectVersion.txt").write_text(f"m_EditorVersion: {UNITY_VERSION}\n")


def write_ci_project(folder, name, packages):
    """As above, plus one empty test, so the CI test runner has something to run once it compiled."""
    write_project(folder, name, packages, extra={"com.unity.test-framework": "1.9.0"})
    tests = folder / "Assets" / "Editor"
    tests.mkdir(exist_ok=True)
    (tests / "Installed.asmdef").write_text(json.dumps(
        {"name": "Installed", "includePlatforms": ["Editor"], "optionalUnityReferences": ["TestAssemblies"]}))
    (tests / "Installed.cs").write_text(
        "public class Installed { [NUnit.Framework.Test] public void ThePackageCompiles() { } }\n")


def unity_path():
    default = Path(f"C:/Program Files/Unity/Hub/Editor/{UNITY_VERSION}/Editor/Unity.exe")
    path = Path(os.environ.get("UNITY_PATH", default))
    if not path.exists():
        sys.exit(f"Unity not found at {path}; set UNITY_PATH")
    return path


def check(name, packages, work, unity):
    folder = work / name
    write_project(folder, name, packages)
    log = folder / "unity.log"
    code = subprocess.run([str(unity), "-batchmode", "-quit", "-nographics", "-projectPath", str(folder),
                           "-logFile", str(log)], check=False).returncode
    lines = log.read_text(encoding="utf-8", errors="replace").splitlines() if log.exists() else []
    errors = sorted({line.strip() for line in lines if "error CS" in line})
    for i, line in enumerate(lines):
        if "error occurred while resolving packages" in line:
            errors += [l.strip() for l in lines[i + 1:i + 8] if l.strip()]
    if code != 0 and not errors:
        errors = [f"Unity exited with code {code}; see {log}"]
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("filters", nargs="*")
    parser.add_argument("--list", action="store_true")
    parser.add_argument("--project", nargs=2, metavar=("PACKAGE", "FOLDER"))
    args = parser.parse_args()
    packages = read_packages()
    if args.list:
        print(json.dumps(list(packages)))
        return 0
    if args.project:
        write_ci_project(Path(args.project[1]).resolve(), args.project[0], packages)
        return 0

    names = [n for n in packages if not args.filters or any(f in n for f in args.filters)]
    if not names:
        sys.exit("No package matches")
    unity = unity_path()
    work = Path(tempfile.mkdtemp(prefix="faolline-install-"))
    failed = []
    for name in names:
        errors = check(name, packages, work, unity)
        print(f"{'FAIL' if errors else 'ok  '}  {name}", flush=True)
        for error in errors[:15]:
            print(f"        {error}")
        if errors:
            failed.append(name)
    if failed:
        print(f"\n{len(failed)} of {len(names)} packages do not install alone. Projects kept in {work}")
        return 1
    shutil.rmtree(work, ignore_errors=True)
    print(f"\n{len(names)} packages install alone")
    return 0


if __name__ == "__main__":
    sys.exit(main())
