from datetime import date
from pathlib import Path

import pytest

import prepare_release as pr

NOTES = """# Release Notes

## Latest Changes

### Fixes

* 🐛 Sửa lỗi A.

## 0.1.0 (2026-12-01)

### Features

* ✨ Bản đầu.
"""


def test_bump_version_minor_resets_patch():
    assert pr.bump_version("0.1.9", "minor") == "0.2.0"


def test_bump_version_patch_and_major():
    assert pr.bump_version("0.1.9", "patch") == "0.1.10"
    assert pr.bump_version("0.1.9", "major") == "1.0.0"


def test_parse_version_rejects_non_semver():
    with pytest.raises(ValueError, match="X.Y.Z"):
        pr.parse_version("1.2")


def test_current_version_reads_first_version_heading():
    assert pr.get_current_version(NOTES, Path("release-notes.md")) == "0.1.0"


def test_prepare_release_moves_latest_changes_under_new_version(tmp_path):
    f = tmp_path / "release-notes.md"
    f.write_text(NOTES, encoding="utf-8")
    version = pr.prepare_release("minor", date(2026, 12, 16), f)
    assert version == "0.2.0"
    text = f.read_text(encoding="utf-8")
    assert text.startswith("# Release Notes\n\n## Latest Changes\n\n## 0.2.0 (2026-12-16)\n")
    assert pr.get_current_version(text, f) == "0.2.0"
    assert pr.get_release_notes_body(text, "0.2.0", f).startswith("### Fixes")


def test_prepare_release_refuses_empty_latest_changes_and_leaves_file_untouched(tmp_path):
    f = tmp_path / "release-notes.md"
    empty = NOTES.replace("### Fixes\n\n* 🐛 Sửa lỗi A.\n\n", "")
    f.write_text(empty, encoding="utf-8")
    with pytest.raises(RuntimeError, match="empty"):
        pr.prepare_release("patch", date(2026, 12, 16), f)
    assert f.read_text(encoding="utf-8") == empty


def test_release_notes_body_for_missing_version_fails():
    with pytest.raises(RuntimeError, match="9.9.9"):
        pr.get_release_notes_body(NOTES, "9.9.9", Path("release-notes.md"))
