# Executable-led game inspection

The desktop app now accepts a game's `.exe` as its input. It uses the executable's containing installation tree to perform a bounded, read-only inspection.

## What it reports

- Engine family: Unreal Engine, Unity, Godot, GameMaker, RPG Maker, or Ren'Py when recognizable signatures are present.
- Detection confidence and the filesystem evidence used for the guess.
- Candidate human-readable resources with relative paths, file size, detected text encoding, and a short sample.
- Warnings when the engine is unknown, the scan reaches its safety limits, or packaged archives are present.

## Safety boundaries

- The scanner never launches the selected executable.
- It never edits, extracts, renames, or deletes game files.
- It does not unpack PAK, IoStore, RPA, or other proprietary/binary archives.
- It inspects only a bounded number of files and ignores common cache/log/temp folders.
- Candidate extensions include JSON, INI/CFG, XML, CSV/TSV, TXT, PO/POT, YAML, TOML, STRINGS, Ren'Py script, and HTML.
- Large files and unreadable/binary text are skipped.

## Important limitations

This is a discovery pass, not a compatibility guarantee or translation pipeline. A game may store dialogue in encrypted, compressed, compiled, or proprietary assets that cannot be discovered as plain text. Some engines share file signatures, and a packaged game may omit editor/project metadata. Unknown or low-confidence results must be reviewed before any future write operation.

## Current workflow

1. Choose the actual game executable (not a launcher, updater, crash reporter, or anti-cheat executable).
2. The scanner infers the installation root from common engine folder layouts.
3. It reports engine evidence and candidate text resources.
4. No files are modified. Extraction, translation, backup, and installation remain separate future stages.
