# Unreal Engine PAK and IoStore support

## Current implementation

The Core project now references [CUE4Parse](https://github.com/FabianFG/CUE4Parse), an Apache-2.0 .NET library for Unreal Engine 4/5 archive and package parsing. The WPF application exposes **استخراج متن PAK** after a game executable has been scanned.

The extraction service:
- Reads Unreal PAK and IoStore containers through CUE4Parse.
- Extracts text-oriented files: TXT, JSON, INI, CFG, CSV, TSV, XML, YAML, PO/POT, RPY, STRINGS and HTML.
- Parses Unreal `.locres` resources with CUE4Parse and exports namespace/key/localized-text rows as UTF-8 TSV files (`.locres.tsv`) for review or translation.
- Writes extracted resources to a user-selected folder outside the game installation.
- Applies per-file (20 MiB), total (1 GiB) and file-count (100,000) limits.
- Rejects traversal paths and never writes to or repacks the original game archives.
- Reports collisions and unreadable entries instead of silently overwriting files.

## Important limitations

- This is an extraction stage, not yet a full PAK localization/repacking pipeline.
- Encrypted archives require the legitimate AES key supplied by the game/developer. The app does not bypass encryption or bundle game keys.
- Oodle or other optional compression codecs may require their compatible runtime support.
- `.locres` is parsed and exported to TSV, but editing translations and rebuilding a valid `.locres` binary are not implemented yet.
- Repacking, signature/hash validation after repacking, and game-specific load-order testing are not implemented in this stage.
- Some games use custom Unreal forks, IoStore layouts, or per-title mappings; those need compatibility fixtures and explicit testing.

## Validation checklist

1. Build both Windows architectures in GitHub Actions.
2. Run the extractor against an unencrypted sample PAK containing TXT/JSON and `.locres` resources.
3. Confirm ordinary text exports match source bytes and `.locres.tsv` rows match the parsed namespace/key/value entries.
4. Confirm the original PAK/UTOC/UCAS files have unchanged hashes.
5. Test an encrypted archive without a key and verify a clear, non-destructive error.
6. Test UE4 and UE5 IoStore samples, including games with multiple containers.
7. Only then enable translation and archive rebuilding for the tested game/version combinations.

## Dependency

CUE4Parse is distributed under Apache License 2.0. Its package currently targets .NET 10 and supports Unreal Engine 4/5 archive parsing. Review its upstream license and notices before redistributing packaged builds.
