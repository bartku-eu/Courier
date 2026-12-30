#!/usr/bin/env python3
"""Publish Courier for Windows x64 and keep only the newest builds in artifacts/.

Usage:
    python3 tools/publish_windows.py [--phase RC] [--keep 3]
    python3 tools/publish_windows.py --prune-only [--keep 3] [--dry-run]

The newest published directory plus up to ``keep - 1`` older directories are
kept in ``artifacts/``. Older ``build-*`` directories are removed after a
successful publish.
"""

from __future__ import annotations

import argparse
import json
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
ARTIFACTS = ROOT / "artifacts"


def build_directories() -> list[pathlib.Path]:
    if not ARTIFACTS.is_dir():
        return []
    return sorted(
        (p for p in ARTIFACTS.iterdir() if p.is_dir() and p.name.startswith("build-") and p.name[6:].isdigit()),
        key=lambda p: p.name,
    )


def prune(keep: int, dry_run: bool = False) -> list[pathlib.Path]:
    if keep < 1:
        raise ValueError("--keep must be at least 1")
    directories = build_directories()
    stale = directories[:-keep] if len(directories) > keep else []
    for directory in stale:
        if dry_run:
            print(f"would remove {directory}")
        else:
            shutil.rmtree(directory)
            print(f"removed {directory.name}")
    return stale


def allocate(phase: str) -> tuple[str, dict]:
    result = subprocess.run(
        [sys.executable, str(ROOT / "tools" / "allocate_build_id.py"), "--phase", phase, "--json"],
        check=True,
        capture_output=True,
        text=True,
    )
    state = json.loads(result.stdout)
    return state["buildId"], state


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--phase", default="RC", help="Release phase written into the assembly metadata (default: RC)")
    parser.add_argument("--keep", type=int, default=3, help="Number of artifact builds to keep, including the new one (default: 3)")
    parser.add_argument("--prune-only", action="store_true", help="Only remove old build directories; do not publish")
    parser.add_argument("--dry-run", action="store_true", help="Show which directories would be removed without deleting anything")
    args = parser.parse_args()

    if args.keep < 1:
        parser.error("--keep must be at least 1")
    if args.prune_only:
        prune(args.keep, args.dry_run)
        return 0

    build_id, _ = allocate(args.phase)
    output = ARTIFACTS / f"build-{build_id}"
    output.mkdir(parents=True, exist_ok=True)
    command = [
        "dotnet", "publish", str(ROOT / "src" / "Courier.Desktop" / "Courier.Desktop.csproj"),
        "-c", "Release", "-r", "win-x64", "--self-contained", "false",
        f"/p:BuildId={build_id}", f"/p:Phase={args.phase}", "-o", str(output),
    ]
    subprocess.run(command, cwd=ROOT, check=True)
    if not (output / "Courier.Desktop.exe").is_file():
        print(f"publish_windows: missing Courier.Desktop.exe in {output}", file=sys.stderr)
        return 1
    prune(args.keep)
    remaining = ", ".join(p.name for p in build_directories())
    print(f"published {output.relative_to(ROOT)}")
    print(f"artifacts kept: {remaining}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except subprocess.CalledProcessError as exc:
        print(f"publish_windows: command failed with exit code {exc.returncode}", file=sys.stderr)
        raise SystemExit(exc.returncode)
