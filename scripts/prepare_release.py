"""Chuẩn bị release: cập nhật và trích release-notes.md. Phiên bản nằm ở release-notes.md."""

from __future__ import annotations

import argparse
import re
import sys
from datetime import date
from pathlib import Path
from typing import Literal

RELEASE_NOTES_FILE = Path("release-notes.md")
RELEASE_NOTES_HEADER = "# Release Notes\n\n"
LATEST_CHANGES_HEADER = "## Latest Changes"
VERSION_HEADING_PATTERN = re.compile(r"(?m)^## (\d+\.\d+\.\d+)(?: \([^)]+\))?$")
BumpType = Literal["major", "minor", "patch"]


def parse_version(version: str) -> tuple[int, int, int]:
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        raise ValueError(f"Invalid version: {version!r}. Expected format: X.Y.Z")
    major, minor, patch = version.split(".")
    return int(major), int(minor), int(patch)


def get_current_version(content: str, release_notes_file: Path) -> str:
    match = VERSION_HEADING_PATTERN.search(content)
    if not match:
        raise RuntimeError(f"Could not find a version section in {release_notes_file}")
    return match.group(1)


def bump_version(version: str, bump: BumpType) -> str:
    major, minor, patch = parse_version(version)
    if bump == "major":
        return f"{major + 1}.0.0"
    if bump == "minor":
        return f"{major}.{minor + 1}.0"
    return f"{major}.{minor}.{patch + 1}"


def update_release_notes(content: str, version: str, release_date: date, release_notes_file: Path) -> str:
    latest_header = f"{RELEASE_NOTES_HEADER}{LATEST_CHANGES_HEADER}\n"
    if not content.startswith(latest_header):
        raise RuntimeError(f"{release_notes_file} must start with {latest_header!r}")
    if re.search(rf"^## {re.escape(version)}(?: \([^)]+\))?$", content, re.M):
        raise RuntimeError(f"Release notes already contain a section for {version}")

    current_version = get_current_version(content, release_notes_file)
    if parse_version(version) <= parse_version(current_version):
        raise RuntimeError(f"New version {version} must be greater than current version {current_version}")

    current_match = VERSION_HEADING_PATTERN.search(content)
    assert current_match is not None
    latest_changes = content[len(latest_header) : current_match.start()].strip()
    if not latest_changes:
        raise RuntimeError("The Latest Changes section is empty")

    release_header = f"## {version} ({release_date.isoformat()})"
    return content.replace(
        latest_header,
        f"{RELEASE_NOTES_HEADER}{LATEST_CHANGES_HEADER}\n\n{release_header}\n",
        1,
    )


def get_release_notes_body(content: str, version: str, release_notes_file: Path) -> str:
    version_heading = re.compile(rf"(?m)^## {re.escape(version)}(?: \([^)]+\))?$")
    match = version_heading.search(content)
    if not match:
        raise RuntimeError(f"Could not find release notes section for {version} in {release_notes_file}")

    next_match = VERSION_HEADING_PATTERN.search(content, match.end())
    end = next_match.start() if next_match else len(content)
    body = content[match.end() : end].strip()
    if not body:
        raise RuntimeError(f"Release notes section for {version} in {release_notes_file} is empty")
    return f"{body}\n"


def prepare_release(bump: BumpType, release_date: date, release_notes_file: Path) -> str:
    content = release_notes_file.read_text(encoding="utf-8")
    version = bump_version(get_current_version(content, release_notes_file), bump)
    # Tính xong bản mới rồi mới ghi, nên lỗi giữa chừng không để file ở trạng thái nửa vời.
    release_notes_file.write_text(update_release_notes(content, version, release_date, release_notes_file), encoding="utf-8")
    return version


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--release-notes-file", type=Path, default=RELEASE_NOTES_FILE)
    sub = parser.add_subparsers(dest="command", required=True)
    prepare = sub.add_parser("prepare", help="Chuyển Latest Changes thành một phiên bản mới")
    prepare.add_argument("bump", choices=["major", "minor", "patch"])
    prepare.add_argument("--date", default="", help="YYYY-MM-DD, mặc định hôm nay")
    sub.add_parser("current-version", help="In phiên bản hiện tại")
    sub.add_parser("release-notes", help="In nội dung release notes của phiên bản hiện tại")
    args = parser.parse_args(argv)

    path: Path = args.release_notes_file
    try:
        if args.command == "prepare":
            release_date = date.fromisoformat(args.date or date.today().isoformat())
            version = prepare_release(args.bump, release_date, path)
            print(f"Prepared release {version} ({release_date.isoformat()})")
        elif args.command == "current-version":
            print(get_current_version(path.read_text(encoding="utf-8"), path))
        else:
            content = path.read_text(encoding="utf-8")
            version = get_current_version(content, path)
            print(get_release_notes_body(content, version, path), end="")
    except (RuntimeError, ValueError) as e:
        print(f"error: {e}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
