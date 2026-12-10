# Game Compatibility Test Queue

This file records candidate games for compatibility testing. A listing here does **not** mean the game has been tested or is supported.

## Test candidates

| Priority | Game | Store ID | Reported engine | Test status |
|---|---|---:|---|---|
| 1 | Hacker Simulator (Save All Studio) | 1754840 | Unreal Engine | Not tested |
| 2 | User-selected Unreal Engine game | To be supplied | Unreal Engine | Waiting for user |

### Hacker Simulator

- Steam store: https://store.steampowered.com/app/1754840/
- Developer/publisher: Save All Studio.
- SteamDB lists Unreal Engine among detected technologies: https://steamdb.info/app/1754840/
- Steam lists 11 interface/subtitle languages, but no Persian listing in the published language table at the time this plan was written.
- This is a useful first candidate because it is an Unreal title with terminal-like UI, technical vocabulary, menus, missions, and text-heavy interactions.

### Safe test sequence

1. Ask the user to select the installed game directory; never assume a Steam library path.
2. Run read-only discovery first. Record the executable, directory layout, likely engine version indicators, and candidate localization assets.
3. Identify whether text appears in loose files, Unreal localization resources, or packaged containers such as PAK/IoStore. Detection is not extraction or modification.
4. Produce a report with confidence levels and evidence. Do not claim a file is editable merely because its extension is recognized.
5. Create and verify a backup before any authorized write. Never alter saves, anti-cheat components, DRM, or protected files.
6. Only test on a copied/staged game folder when possible. Keep the original untouched and provide rollback.
7. Validate Persian shaping, RTL, mixed Persian/Latin strings, placeholders, terminal commands, and UI clipping.

## Required test evidence

- Game build/version and distribution platform.
- Windows version and process architecture.
- Detected engine/version evidence and confidence.
- Candidate text assets and their formats.
- Read-only scan log.
- Backup manifest and SHA-256 verification before modification.
- Before/after screenshots and a rollback result for any approved modification.

## Status vocabulary

- **Candidate**: selected for a future test.
- **Scanned**: read-only discovery completed.
- **Format identified**: text resource format is understood.
- **Safe to prototype**: a reversible test path has been established.
- **Verified**: the exact game build passed the documented test suite.

Do not use “supported” or “verified” until evidence for the exact game build exists.
