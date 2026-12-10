# Unreal Engine: First Test Guide

This guide is for a read-only compatibility assessment before attempting any localization.

## What to provide

- The game's installation folder path (do not upload the entire game).
- The game title and store/launcher, if known.
- Whether the game is single-player or uses anti-cheat / online multiplayer.
- A screenshot or text listing of the top-level folders if the scan is inconclusive.

## What the scanner checks

- A top-level `.uproject` file and its `EngineAssociation` metadata, when present.
- Common Unreal executable folders under `Binaries/Win64` and `Binaries/Win32`.
- Presence of `.pak`, `.ucas`, or `.utoc` files under `Content/Paks`.

## Important limitations

- Packaged retail games commonly do not include a `.uproject` file.
- A detected Unreal folder layout is a heuristic, not proof of the exact engine version.
- Presence of PAK / IoStore files does not establish that they can be safely or legally modified.
- Do not bypass DRM, anti-cheat, encryption, or access controls.
- Do not test modifications on online or protected game installations.

## Safe test sequence

1. Run the scanner and save its report.
2. Review file formats and compatibility findings.
3. Back up only the exact files that a later approved operation would modify, to a location outside the game folder.
4. Verify backup hashes before any future write operation.
5. Stop if the target format or protection status is uncertain.

No game files are modified by the initial scanner.
