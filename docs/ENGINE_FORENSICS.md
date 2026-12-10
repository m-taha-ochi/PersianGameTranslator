# Game Engine Forensics and Compatibility Matrix

Research baseline: 2026-12-10  
Purpose: Evidence-based detection, extraction, translation, rebuild, and validation paths for PersianGameTranslator.

> This is a version-family map, not a claim that every engine/version is already supported. Compatibility must be established per file-format revision and per game.

## 1. Core rule: engine name is not a file-format version

A game can ship loose localization files, compiled localization resources, serialized object databases, proprietary containers, encrypted/signed archives, or custom engine forks. The scanner must report engine family + evidence + probable format generation + confidence, not simply "Unity supported" or "Unreal supported".

Every adapter must implement four separate capabilities:
1. Detect — identify engine/version evidence and confidence.
2. Read — enumerate and extract text/localization records without changing originals.
3. Write — serialize valid records back to the exact format revision.
4. Validate — reopen output, compare keys/placeholders/counts, verify hashes/backups, and test game loading.

Read-only support must never be displayed as full translation/write-back support.

## 2. Version-family matrix

| Engine | Major version families to identify | Typical text/localization surfaces | Container / compiled surfaces | Main compatibility traps | Current project status |
|---|---|---|---|---|---|
| Unity | Legacy 3.x–5.x; 2017–2019; 2020–2022 LTS; 2023; Unity 6 / 6000.x | JSON/CSV/PO, Localization package tables, Resources, ScriptableObjects, TextAssets | AssetBundles, Addressables, serialized assets, StreamingAssets; Mono or IL2CPP player | Serialized-file version, type trees, stripped type trees, bundle build version, Mono vs IL2CPP, encryption/obfuscation | Detection profile exists; adapter is source prototype; no production Unity asset reader/writer integrated |
| Unreal Engine | UE3; UE4.0–4.27 (including 4.25); UE5.x (5.0–5.9 families) | PO/POT source, string tables, INI/JSON, FText namespace/key/source | LOCRES/LOCMETA, PAK, IoStore UTOC/UCAS, cooked assets | custom engine/licensee version, LOCRES format, PAK version, IoStore, AES key, Oodle/codecs, chunking, signatures | CUE4Parse read-only PAK/IoStore extraction and LOCRES-to-TSV export; writer/repacker absent |
| Godot | 2.x; 3.x; 4.0–4.5; 4.6+ | CSV translation tables, PO/MO (MO from 4.0), project.godot, scripts/resources | imported compressed translation resources, PCK, embedded PCK | resource format changes, text vs binary resources, PCK encryption, embedded package offsets, export templates | Detection profile exists; adapter source prototype; no PCK/resource writer integrated |
| GameMaker | GameMaker 8.x; Studio 1.x; Studio 2.x; current Runtime 2022+ / monthly IDE-runtime generations | Included Files, string tables, scripts, JSON/CSV, GML strings | data.win, package data, YYC/native or VM runner | data.win generation, runner/runtime build, VM vs YYC, bytecode, obfuscation, platform layouts | data.win detection exists; adapter source prototype; no production data.win parser/writer integrated |
| RPG Maker 2000 / 2003 | Classic generations and updated runtimes | database/event text in native project data, scripts depending on runtime | LDB/LMT/LMU and related binary data | encoding, code page, game revision, patched runtime, binary record layout | Not supported |
| RPG Maker XP / VX / VX Ace | RGSS / RGSS2 / RGSS3 | Ruby scripts, database and map data | RGSS archives and compiled Ruby scripts | Ruby/RGSS version, Marshal serialization, archive version, scripts compiled/encrypted, custom scripts | Ruby adapter source prototype only; no binary project/archive support |
| RPG Maker MV | MV runtime family (NW.js + JavaScript) | www/data/*.json, plugins, JS, localization plugin data | www/js, www/data, deployed NW.js files | MV runtime/plugin versions, minified scripts, custom plugins, encryption | Detection profile and JavaScript adapter source; no tested full import/export |
| RPG Maker MZ | MZ runtime family (NW.js + JavaScript) | data/*.json, plugins, JS, optional I18N plugin layouts | packaged NW.js app and game data | MZ schema differences from MV, plugin APIs, encryption, plugin-defined fields | Shared RPG Maker source prototype; MZ-specific schema adapter not verified |
| Ren'Py | 6.x; 7.x (Python 2 to Python 3 transition); 8.x (Python 3) | .rpy, tl/<language> translation scripts, strings, screens/styles | .rpyc compiled scripts, RPA archives, platform distributions | RPA index/version, .rpyc compiler/runtime generation, Python ABI, script rollback/IDs, archive obfuscation | Detection profile and Python adapter source; no production RPA/.rpyc pipeline |
| CRYENGINE / CryEngine | CryEngine 2; 3.x; 5.x and branch-specific builds | Localization XML/CSV, UI text tables, language-specific fonts/glyphs | language PAK files and game PAK archives | engine branch, PAK revision/compression, language folder layout, XML schema, Flash/GFx UI, font/glyph support | Detection profile and XML adapter source; no PAK read/write adapter |
| Cocos Creator | 1.x; 2.0–2.4; 3.x | JS language dictionaries, JSON, resources, Label/Sprite localization data | asset bundles, settings/manifests, native/web builds | 2.x vs 3.x asset pipeline, JS/TS bundling, minification, asset UUID/manifest references | Detection profile and TS adapter source; no bundle reader/writer integrated |
| Defold | Legacy engine builds; current 1.x releases | JSON language resources, GUI labels, script strings | game.arci, game.arcd, game.dmanifest | archive/manifest revision, resource hashes, compression, bundle/platform build | Detection profile and Lua adapter source; no archive reader/writer integrated |
| Construct 2 | C2 project/runtime generations | event sheets, project JSON/XML and text assets depending on export | exported HTML5/JS project and media bundles | C2 project schema and export mode | Not supported |
| Construct 3 | C3 project format generations | project.c3proj, event sheets, dictionaries, JSON/text assets, Internationalization plugin | .c3p single-file project, folder projects, exported runtime | unpublished project format details, format changes, cross-file references, minified runtime | Detection profile and JS adapter source; no production .c3p parser/writer |
| MonoGame / XNA | XNA 3.x/4.x; MonoGame DesktopGL/WindowsDX/Android and versioned content pipeline | RESX, CSV/JSON, source strings, Content Pipeline localization | XNB content files, compiled assemblies, MGCB outputs | XNB reader version/platform, content pipeline processor, .NET target, compiled strings | Not implemented |
| Source / Source 2 | Source 1 branch generations; Source 2 game-specific branches | VDF/KeyValues, localization text files, resource strings | VPK, compiled resource files, game-specific pak/cache | game branch, VPK version, compiled resource schema, SteamPipe depots, localization token tables | Not implemented |
| Proprietary / in-house engines | Title-specific; no universal version taxonomy | loose assets, tables, databases, embedded strings | custom archives, encrypted containers, proprietary serialization | no public schema, legal restrictions, custom compression/crypto, frequent game patches | Per-game research only; no generic support claim |

### Version interpretation notes

- Unity: AssetBundles are not forward-compatible from a newer Unity build to an older Player; backward compatibility is conditional and depends on serialization/type-tree changes. Engine version and type-tree presence are first-class detection evidence.
- Unreal: UE4.25 is not equivalent to UE4.27 or UE5. Localization source PO files and runtime LOCRES files are distinct stages. A translated PO does not modify a packaged game until compiled and staged as runtime localization data.
- Godot: CSV and gettext are supported translation sources; Godot 4.0 introduced compiled MO support. Godot 4.6 adds CSV plural/context capabilities documented by the engine. Imported resources and PCK deployment need version-aware handling.
- Ren'Py: editable .rpy and generated .rpyc are not interchangeable. Translation files live under tl/<language>; compiled scripts and RPA packaging need separate handling.
- Cocos: Creator 2.x and 3.x must be separate adapter families. Official 3.3 docs warn that their i18n section is not maintained; 2.x documentation describes JS language maps.
- Construct: .c3p is a single-file project format. The published Construct project-format guide says there is no published formal specification and the format can change; modifying it directly is high risk.
- CRYENGINE: localization data may be language-specific PAK files or loose XML. Official docs describe a folder-layout change at 3.4.3; do not assume one path for all generations.

## 3. Public versus private / undocumented formats

"Private" is not one technical category. Classify each target as:

1. Public documented: vendor publishes schema or workflow (e.g. Unreal PO/LOCRES workflow, Godot CSV/PO, Ren'Py translation directories).
2. Public implementation, evolving format: source code is available but format is not a stable public contract (e.g. Defold archive source documentation; Construct project-format guide).
3. Reverse-engineered community format: parser exists in an independently maintained project; compatibility depends on tested game/version fixtures.
4. Undocumented proprietary: only observable through legitimate game files and runtime behavior; require per-title sample corpus and conservative read-only analysis.
5. Encrypted/signed/DRM-protected: do not bypass protections. Support only developer-provided keys, official modding hooks, or permitted plaintext assets.

For categories 3–5, store evidence and confidence per game build. Never claim universal support based on a single successful sample.

## 4. Required version fingerprint

Each scan report should persist:
- executable/product metadata and file version;
- engine signatures and weighted evidence;
- engine version string, when present;
- platform and architecture;
- container types and their header/version fields;
- compression and encryption indicators;
- localization file types and format versions;
- script runtime (Mono/IL2CPP, Python/Ren'Py, NW.js, VM/YYC, etc.);
- game build identifier and SHA-256 hashes for sampled files;
- adapter name/version and capability flags;
- warnings and unsupported features.

Suggested report status values:
- Detected — engine family inferred from signatures.
- VersionIdentified — version family supported by direct evidence.
- ReadSupported — known fixtures parsed correctly.
- WriteSupported — output reopens and passes structural validation.
- GameValidated — modified game launched and tested.
- Unsupported — format cannot be safely processed.
- NeedsKey — encrypted format needs a legitimate key.
- UnknownVersion — engine detected but format revision is unknown.

## 5. Safe processing pipeline

1. Hash and inventory files; do not write into the game directory.
2. Identify engine family and build/version evidence.
3. Detect containers and inspect headers before parsing.
4. Extract to a staging directory with path traversal and size limits.
5. Parse text records structurally; preserve IDs, namespaces, comments, placeholders, rich-text tags, escape sequences, plural rules, and line endings.
6. Export to an editable interchange format with stable record IDs.
7. Translate/review; never translate binary blobs or arbitrary script code as plain text.
8. Re-import only fields explicitly marked translatable.
9. Rebuild using a version-matched writer or the engine's official toolchain.
10. Reopen output, compare structural invariants, verify hashes/backups, and perform game launch/regression checks.
11. Roll back automatically on validation failure.

## 6. Persian-specific requirements

- Preserve format tokens such as {0}, {name}, %s, %d, ICU patterns, Unreal format arguments, and engine-specific escape sequences.
- Preserve rich text, BBCode, HTML, XML, JSON escapes, script interpolation, and plural/select syntax.
- Apply Persian normalization only to translatable text values, never keys, paths, code identifiers, or binary data.
- Support Arabic shaping and bidi controls at the rendering layer; normalizing characters alone does not provide RTL layout.
- Verify fonts contain Persian glyphs and that fallback, ligatures, diacritics, mixed Latin/Persian, numbers, punctuation, and UI alignment work in-game.
- Check text overflow, clipping, line breaks, subtitles, dialogue timing, and right-to-left menu navigation.

## 7. Current implementation audit (repository evidence)

As of this research baseline, the repository contains ten engine detection profiles and ten catalog entries. The catalog labels non-Unreal adapters as source prototypes and Unreal as a core-plus-source adapter. The Unreal extractor is read-only: it enumerates PAK/IoStore content through CUE4Parse, extracts selected text-like resources, and exports parsed LOCRES records to TSV. There is no LOCRES writer, PAK/IoStore repacker, or real Hacker Simulator fixture validation documented.

Therefore, the current status is detection + partial Unreal read/export foundation, not broad multi-engine translation support. This matrix is a research/design artifact and does not change those implementation facts.

## 8. Sources

### Official engine documentation / source
- Unreal Engine 4.27 Text Localization: https://dev.epicgames.com/documentation/en-us/unreal-engine/text-localization?application_version=4.27
- Unreal Engine 5.9 Text Localization: https://dev.epicgames.com/documentation/unreal-engine/text-localization-in-unreal-engine
- Unreal Engine 5.9 Localization Overview (PO, LOCRES, LOCMETA and packaging): https://dev.epicgames.com/documentation/unreal-engine/localization-overview-for-unreal-engine
- Unity AssetBundles and version compatibility (Unity 6): https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/assets-managing-runtime/assetbundles-section/asset-bundles-intro
- Unity Localization package (Unity 6.0.7): https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-core/com-unity-localization
- Godot 4.6 CSV localization: https://docs.godotengine.org/en/4.6/tutorials/i18n/localization_using_spreadsheets.html
- Godot gettext PO/MO: https://docs.godotengine.org/en/4.4/tutorials/i18n/localization_using_gettext.html
- Ren'Py translation: https://www.renpy.org/doc/html/translation.html
- Ren'Py script files and compilation: https://www.renpy.org/doc/html/language_basics.html
- CRYENGINE 5 localization: https://www.cryengine.com/docs/static/engines/cryengine-5/categories/23756816/pages/26873675
- CRYENGINE UI localization: https://www.cryengine.com/docs/static/engines/cryengine-5/categories/23756813/pages/23306533
- Cocos Creator 2.4 i18n: https://docs.cocos.com/creator/2.4/manual/en/extension/i18n.html
- Cocos Creator 3.3 i18n status: https://docs.cocos.com/creator/3.3/manual/en/advanced-topics/i18n.html
- Defold archive format: https://github.com/defold/defold/blob/dev/engine/docs/ARCHIVE_FORMAT.md
- Defold localization and RTL example: https://defold.com/examples/gui/localization/
- Construct 3 project format (unpublished/evolving format warning): https://www.construct.net/en/tutorials/constructs-project-format-3275
- Construct 3 Internationalization plugin: https://www.construct.net/en/make-games/manuals/construct-3/plugin-reference/internationalization
- Construct 3 project files: https://www.construct.net/en/make-games/manuals/construct-3/project-primitives/files
- GameMaker current language guide (IDE localization only; not a data.win spec): https://gamemaker.io/en/help/articles/how-to-change-your-ide-manual-language-and-even-create-your-own

### Research caveats
- This document does not claim to have reverse-engineered every commercial game's private format.
- Some engines and game-specific branches do not publish stable format specifications.
- Version families are deliberately grouped; exact patch-level compatibility requires real fixture tests.
- Community parser support must be checked for license, provenance, supported format versions, and reproducible test fixtures before bundling.
