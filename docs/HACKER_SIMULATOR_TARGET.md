# Hacker Simulator — Persian Localization Target

Status: **Target identified; installed-build forensics and write-back are not yet validated.**

## Exact target

| Field | Value |
|---|---|
| Game | Hacker Simulator |
| Developer / publisher | Save All Studio |
| Steam App ID | 1754840 |
| Platform | Windows |
| Engine family | Unreal Engine |
| Gameplay code | Developer states the project is entirely Blueprint-based |
| Steam store | https://store.steampowered.com/app/1754840/ |

The free trial is a separate Steam app (1828100). Do not mix its files or test results with the full game.

## Technical implications

Treat this as a game-specific Unreal target, not generic all-version support. The exact packaged build, PAK/IoStore layout, localization format revision, encryption state, compression codecs, and language selection behavior must be learned from the installed copy.

The Blueprint statement does not identify the Unreal Engine version and does not prove that all visible text is stored in LOCRES. UI text may be distributed across localization resources, cooked assets, data tables, or Blueprint-authored content.

## Safe investigation sequence

1. User selects the full game's actual executable from the installed Steam game. Record executable version, file size, SHA-256, and install root.
2. Inventory relevant files and record hashes. Identify PAK, UTOC, UCAS, LOCRES, LOCMETA, loose localization files, and their sizes.
3. Inspect PAK footer/index metadata and IoStore headers read-only. An unencrypted PAK index does not prove all entries are extractable.
4. Attempt CUE4Parse read-only enumeration against a copy or read-only access to the installed game. If a legitimate AES key is required and unavailable, stop and report NeedsKey; do not attempt to obtain or bypass it.
5. Export supported LOCRES records with stable namespace/key/localized values and preserve the original binary plus metadata required by the writer. Export other text resources only when encoding and structure are identified.
6. Build a reviewable Persian translation table. Preserve format placeholders, Blueprint/FText arguments, markup, escape sequences, IDs, and source keys. Do not translate code, identifiers, URLs, or simulated terminal syntax without context.
7. Use the version-matched LOCRES writer and the PAK/IoStore staging/rebuild path only when the source container can be inspected. Never write into the original installation during development.
8. Validate by reopening generated resources, comparing key counts and placeholders, checking archive integrity, and launching an isolated game copy. Only then consider a user-facing installer patch.

## Persian-specific acceptance checks

- Correct Persian RTL rendering, shaping, glyph coverage, and mixed Latin/number/command display.
- Preserve terminal commands, IP addresses, paths, usernames, filenames, code fragments, and keyboard prompts.
- Keep gameplay vocabulary consistent (contracts, exploits, scripts, reputation, hardware, network tools).
- Check text clipping, line wrapping, UI alignment, subtitles, and terminal readability at common resolutions.
- Confirm the game still loads and progresses through representative missions after localization.

## Current repository capability boundary

The current application now has a LOCRES v0-v3 binary writer that preserves original namespace/key hashes and source-string hashes, rebuilds the localized string table, and verifies the output by parsing it again. The Windows flow can create a separate patch PAK with repak when the source archive is readable, or rebuild a full IoStore container with retoc when its raw chunk manifest maps the translated resource unambiguously. These operations produce staged outputs and do not replace the installed game files. No real Hacker Simulator fixture has been supplied or validated yet. The generic loose-text writer only applies supported standalone text files; it cannot inject TSV changes into packed Unreal resources.

Do not label this game as translatable/installed until the exact build passes the acceptance checks above.

## Required test evidence to collect

- Full-game executable path and SHA-256 (path can be redacted in shared logs).
- Game build/version and Steam depot manifest/build identifier.
- Inventory of relevant container and localization files (relative paths, sizes, SHA-256).
- PAK/IoStore inspection report and CUE4Parse enumeration log.
- Sample original localization records with keys and placeholders (no proprietary asset redistribution).
- Export/re-import structural validation report.
- Before/after screenshots from the same in-game scenes and a rollback test.
