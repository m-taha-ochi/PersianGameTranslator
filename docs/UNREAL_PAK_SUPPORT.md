# Unreal Engine PAK, IoStore and localization support

## Implemented foundation

The Core project uses CUE4Parse to inspect Unreal Engine package containers. From the Windows UI, after selecting and scanning a game executable, the user can choose **استخراج متن PAK** and export supported resources to a folder outside the game directory.

Current read-only behavior:
- Inspects PAK and IoStore containers discovered by CUE4Parse.
- Exports readable TXT, JSON, INI, CFG, CSV, TSV, XML, YAML, PO/POT, RPY, STRINGS and HTML resources.
- Parses supported Unreal `.locres` resources and exports namespace/key/localized-text rows as UTF-8 TSV.
- Preserves the exact source `.locres` binary beside the TSV for write-back.
- Enforces file-count, per-file and total-output limits.
- Rejects unsafe virtual paths, avoids overwriting collisions, and never modifies original archives.

## Persian text tools

The Core library includes deterministic Persian typography normalization, a local glossary, approved-translation memory, and a localization quality validator for placeholders and markup. The Windows UI connects an OpenAI-compatible Chat Completions provider for semantic translation of exported LOCRES TSV rows. It batches up to 30 strings, checks response count and placeholder/markup integrity, and writes a separate translated TSV. Configure `PGT_OPENAI_API_KEY`; optional `PGT_TRANSLATION_MODEL` and `PGT_TRANSLATION_ENDPOINT` select the model and compatible endpoint. Game text is sent to that provider.

`UnrealLocresBinaryRewriter` now writes translated `.locres` binaries for Unreal LOCRES versions 0-3. It reads the exact original binary, preserves namespace/key hashes and source-string hashes, rebuilds the localized-string LUT and reference counts, writes Persian strings as UTF-16, then parses the generated output again and checks that all keys/hashes/values survived. Original game files are never overwritten by this stage.

## Archive write-back and remaining validation

- `UnrealPakModBuilder` uses the bundled `repak` CLI to inspect the source PAK, require a matching staged virtual path, preserve the source PAK version and mount point, create a separate `_P.pak`, and verify its version and file listing. It never rewrites the original PAK. It currently requires a readable source archive and supported repak version.
- `UnrealIoStoreRebuilder` uses the bundled `retoc` CLI to extract raw chunks, replace only chunks whose manifest path matches a staged localization file, rebuild a complete `.utoc`/`.ucas` pair, and run `retoc verify`. This is a full container rebuild, not a small patch container. Unsupported chunk-ID manifests, ambiguous paths, missing chunks, and failed verification stop the operation and delete partial output.
- The UI tries to create a patch PAK first and falls back to a full IoStore rebuild. It does not automatically replace files in the installed game.
- Game-specific load-order validation, real Hacker Simulator fixture tests, and in-game regression testing are still outstanding.
- Guaranteed RTL rendering, shaping, or font injection.
- Compatibility testing against a real Hacker Simulator installation.

Encrypted containers require a legitimate key supplied by the game/developer. Set `PGT_UNREAL_AES_KEY` as a Windows environment variable to pass a key to the archive tools; never commit the key or paste it into chat. The application does not bypass encryption or bundle game keys. Some compression codecs, custom engine forks and per-title package layouts may require additional compatibility work.

## Hacker Simulator target

Hacker Simulator is an Unreal Engine target, but the exact engine build and its package layout must be verified against the installed game files. Until a real game fixture is tested, compatibility must be treated as unverified. The LOCRES writer and archive builders are implemented, but their output has not yet been validated against an installed Hacker Simulator build. Treat the game as unverified until real fixtures and in-game regression checks pass.

## Validation before write-back

1. Build and test both Windows architectures.
2. Run against known unencrypted UE4 PAK and IoStore fixtures containing text and `.locres`.
3. Compare exported localization keys and source strings with the original resources.
4. Verify original archive hashes remain unchanged.
5. Test encrypted archives without a key and confirm a safe, clear failure.
6. Test the LOCRES writer and both archive builders against real format fixtures, then verify the game loads the staged output before enabling deployment.

## Dependency

CUE4Parse is distributed under Apache License 2.0. Review its upstream license and include required notices in redistributed builds.
