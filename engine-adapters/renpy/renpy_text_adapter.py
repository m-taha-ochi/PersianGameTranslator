"""Read-only Ren'Py dialogue and string extractor. Standard-library only."""
from __future__ import annotations
import re
from pathlib import Path
from typing import Iterable

_DIALOGUE = re.compile(r'^\s*(?:[A-Za-z_][\w]*\s+)?["\']((?:\\.|[^"\'])+)["\']\s*(?:#.*)?$')
_OLD = re.compile(r'^\s*old\s+["\'](.+?)["\']')
_NEW = re.compile(r'^\s*new\s+["\'](.+?)["\']')

def extract_renpy_text(project: str | Path) -> list[dict[str, str | int]]:
    root = Path(project).resolve()
    rows: list[dict[str, str | int]] = []
    for path in root.rglob("*.rpy"):
        if any(part in {".git", "cache", "game"} and part != "game" for part in path.parts):
            continue
        try:
            lines = path.read_text(encoding="utf-8-sig").splitlines()
        except (OSError, UnicodeError):
            continue
        for number, line in enumerate(lines, 1):
            match = _OLD.match(line) or _NEW.match(line) or _DIALOGUE.match(line)
            if match:
                rows.append({"file": str(path.relative_to(root)), "line": number, "text": match.group(1)})
    return rows

if __name__ == "__main__":
    import json, sys
    if len(sys.argv) != 3:
        raise SystemExit("usage: renpy_text_adapter.py <project-root> <output.json>")
    Path(sys.argv[2]).write_text(json.dumps(extract_renpy_text(sys.argv[1]), ensure_ascii=False, indent=2), encoding="utf-8")
