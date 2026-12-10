# Unreal Engine PAK, IoStore and localization support

## Implemented foundation

The Core project uses CUE4Parse to inspect Unreal Engine package containers. From the Windows UI, after selecting and scanning a game executable, the user can choose **استخراج متن PAK** and export supported resources to a folder outside the game directory.

Current read-only behavior:
- Inspects PAK and IoStore containers discovered by CUE4Parse.
- Exports readable TXT, JSON, INI, CFG, CSV, TSV, XML, YAML, PO/POT, RPY, STRINGS and HTML resources.
- Parses supported Unreal `.locres` resources and exports namespace/key/localized-text rows as UTF-8 TSV.
- Enforces file-count, per-file and total-output limits.
- Rejects unsafe virtual paths, avoids overwriting collisions, and never modifies original archives.

## Persian text tools

The Core library includes deterministic Persian typography normalization, a local glossary, approved-translation memory, and a localization quality validator for placeholders and markup. These tools do not translate English sentences into Persian by themselves; semantic translation and the review/edit workflow are not yet integrated into the Windows UI.

## Not implemented yet

- Editing exported TSV rows and compiling translations back into valid `.locres`.
- Rebuilding PAK/IoStore containers or updating signatures and hashes.
- Game-specific load-order validation and in-game regression testing.
- Guaranteed RTL rendering, shaping, or font injection.
- Compatibility testing against a real Hacker Simulator installation.

Encrypted containers require a legitimate key supplied by the game/developer. The application does not bypass encryption or bundle game keys. Some compression codecs, custom engine forks and per-title package layouts may require additional compatibility work.

## Hacker Simulator target

Hacker Simulator is an Unreal Engine target, but the exact engine build and its package layout must be verified against the installed game files. Until a real game fixture is tested, compatibility must be treated as unverified. The current extractor is a non-destructive inspection/export stage, not a complete Persian patcher.

## Validation before write-back

1. Build and test both Windows architectures.
2. Run against known unencrypted UE4 PAK and IoStore fixtures containing text and `.locres`.
3. Compare exported localization keys and source strings with the original resources.
4. Verify original archive hashes remain unchanged.
5. Test encrypted archives without a key and confirm a safe, clear failure.
6. Implement and test a format-specific writer/repacker before enabling game-file changes.

## Dependency

CUE4Parse is distributed under Apache License 2.0. Review its upstream license and include required notices in redistributed builds.
