# Engine Compatibility Roadmap

Status: Planned work — not implemented until a release passes its acceptance tests.  
Research basis: [ENGINE_FORENSICS.md](ENGINE_FORENSICS.md).  
Roadmap policy: release numbers are planning targets, not promises of calendar dates. Scope may move when a format cannot be safely written or tested.

## Product rule

Every engine/version is tracked independently through these capability gates:

1. **Detected** — engine family found with evidence.
2. **Version identified** — game build and relevant format generation identified.
3. **Read supported** — parser passes checked-in fixtures for that format revision.
4. **Write supported** — writer/rebuild path produces valid output that reopens successfully.
5. **Game validated** — a real game build launches and translated content is verified in-game.

The UI and README must show the exact capability level. Detection or extraction alone must never be labelled "translation supported". Encrypted formats require a legitimate developer-provided key or supported official workflow; no DRM/anti-cheat bypass.

## Planned release sequence

| Target release | Engine/version scope | Planned deliverables | Release gate |
|---|---|---|---|
| v1.1 | All currently catalogued engines; format-independent foundation | Version fingerprinting, confidence/evidence report, archive/header inventory, capability badges, safe staging, per-game fixtures and regression harness | Correctly distinguish engine detection from format support; unknown versions remain explicitly unsupported |
| v1.2 | Unreal Engine 4.25 and 4.27 first | LOCRES/LOCMETA version-aware parser and writer investigation, PO/TSV round-trip, FText/key preservation, PAK/IoStore read fixtures, safe output staging | Round-trip fixtures pass; placeholders, namespace/key/source, counts and hashes preserved; no claim of game support until real game validation |
| v1.3 | Unreal Engine 5.x, version families 5.0–5.9 | Separate format adapters for PAK/IoStore revisions, codec/plugin compatibility checks, chunk/platform awareness, LOCRES generation support | Each claimed UE5 family has its own fixtures and a tested rebuild path; unsupported codecs/keys clearly reported |
| v1.4 | Unity 2017–2019, 2020–2022 LTS, 2023, Unity 6 / 6000.x; legacy 3.x–5.x investigated separately | Serialized-file and AssetBundle version fingerprinting, type-tree handling, Mono/IL2CPP identification, Localization tables and Addressables/Resources extraction | Version-matched reader/writer tests; do not write bundles built by unknown or incompatible Unity versions |
| v1.5 | Godot 3.x, 4.0–4.5, 4.6+; Godot 2.x research | CSV/PO/MO pipelines, text and binary resource identification, PCK inventory, embedded/encrypted PCK status reporting | Translation import/export tests for each supported table format; PCK write support only after version-specific fixture validation |
| v1.6 | RPG Maker MV/MZ; XP/VX/VX Ace; 2000/2003 | Separate MV and MZ JSON/JS adapters; RGSS/RGSS2/RGSS3 Ruby and archive research; legacy database/event binary research | MV and MZ must not share assumptions without schema tests; RGSS and classic binary formats require independent fixtures |
| v1.7 | Ren'Py 6.x/7.x/8.x; GameMaker 8.x, Studio 1.x/2.x and current runtimes | RPY/TL translation workflow, RPA/RPYC version inventory; data.win and VM/YYC identification; string table and included-file support | Runtime/compiler generation identified; never rewrite compiled scripts or data.win without a matching serializer and fixture |
| v1.8 | CRYENGINE 2/3/5; Cocos Creator 1.x/2.x/3.x; Defold 1.x | XML/CSV and language PAK research; Cocos bundle/manifest adapters per major family; Defold archive/manifest parser and writer | Separate adapters per incompatible major family; test resource references, hashes and package manifests |
| v1.9 | Construct 2/3; MonoGame/XNA 3.x/4.x and MonoGame runtime families; Source 1/Source 2 | Project/export inventory, VDF/KeyValues and VPK readers, XNB/content pipeline research, Construct project handling | Evolving or unpublished formats remain read-only until stable fixture-backed writer exists |
| v2.0+ | Proprietary and in-house engines, title-specific formats | Per-game compatibility packs, documented format fingerprints, community parser evaluation, legal/licensing review, custom adapter SDK | Each game/build gets its own test corpus and explicit support statement; no universal "private engine" support claim |

## Cross-engine work required in every release

### Localization correctness
- Preserve stable IDs, namespaces, keys, comments and source metadata.
- Preserve placeholders and formatting tokens: {0}, {name}, %s, %d, ICU plural/select patterns and engine-specific arguments.
- Preserve markup, rich text, BBCode, HTML/XML tags, JSON escapes, script interpolation, newlines and encoding.
- Translate only fields marked translatable; never normalize keys, paths, identifiers, code or binary payloads.
- Keep translation memory and glossary entries scoped by game, engine, language and context.

### Persian rendering
- Apply Persian character normalization and half-space rules only to translatable values.
- Validate glyph coverage, shaping, ligatures, mixed Persian/Latin, digits, punctuation and bidi behavior.
- Check overflow, clipping, subtitle timing, line wrapping, menu alignment and right-to-left navigation in the game itself.
- Do not assume a translated string file guarantees correct RTL rendering; some games require font or UI-layer changes.

### Safety and recovery
- Inventory and hash original files before work.
- Extract into a staging directory with path traversal and size limits.
- Never overwrite originals until structural validation succeeds and the user approves apply.
- Create verified backups and transactional rollback.
- Reopen rebuilt output and compare record counts, IDs, placeholders, references and hashes.
- Stop safely when version, key, codec, writer or format confidence is insufficient.

### Testing and release evidence
Each adapter must ship with:
- Versioned fixture files and provenance/license notes.
- Positive and negative detection tests.
- Parser tests for malformed, truncated and oversized input.
- Read/write/read round-trip tests where writing is supported.
- Placeholder, markup, Unicode, Persian RTL and newline preservation tests.
- Backup/restore and rollback tests.
- At least one real-game validation record before the UI can say **Game validated**.

## Current baseline and honesty rule

The current repository has engine detection profiles and adapter prototypes for several engines, plus a partial read-only Unreal PAK/IoStore and LOCRES-to-TSV foundation. This roadmap does not convert those prototypes into working support. No engine/version is promoted to Read supported, Write supported or Game validated without reproducible test evidence.

## Reference

See [ENGINE_FORENSICS.md](ENGINE_FORENSICS.md) for the engine/version families, localization resources, archive formats, compatibility traps, public/private format categories and research sources.
