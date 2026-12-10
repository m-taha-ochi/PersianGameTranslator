# Engine adapters and Persian language core

## Design goals

- Keep the Windows application self-contained; no mandatory Python, Node.js, Lua, model server, API key, or engine SDK.
- Keep game inspection read-only until a format-specific writer and validation step exist.
- Use native-language adapter source for engine-specific format knowledge, while the shipped application host remains .NET.
- Never claim an engine is fully supported solely because its adapter source exists.

## Engine matrix

| Engine | Adapter language | Current implementation status |
|---|---|---|
| Unity | C# | Detection/profile foundation; dedicated extraction adapter still required |
| Unreal Engine | C++ + C# core | CUE4Parse PAK/IoStore extraction and `.locres` TSV export in C#; native source lists loose resources |
| Godot | GDScript | Read-only `tr()` / `tr_n()` source-key extractor |
| GameMaker | GML | Initial literal extraction helper; runtime integration and parser validation pending |
| CryEngine | C++ | Read-only localization-resource file enumerator |
| RPG Maker | JavaScript + Ruby | MV/MZ JSON and legacy RGSS script extractors |
| Ren'Py | Python | Read-only `.rpy` dialogue/string extractor |
| Cocos Creator | TypeScript | Explicit localization-key extractor |
| Defold | Lua | `msg.set_text` / `gui.set_text` literal extractor |
| Construct 3 | JavaScript | Project JSON text-property collector |

The source adapters are currently development modules. They are not invoked by the Windows UI yet, and their external interpreters/compilers are not bundled. The packaged application must call equivalent managed implementations or bundle any required runtime before advertising zero-prerequisite support. This avoids silently requiring Python/Node/Lua on a tester's PC.

## Persian text processing

PersianTextProcessor provides deterministic, non-generative cleanup:
- Arabic Yeh/Kaf normalization.
- Tatweel and Arabic diacritic cleanup.
- Persian comma, semicolon, and question-mark normalization.
- Conservative ZWNJ insertion for `می/نمی` and common suffixes.
- Optional Persian digit conversion.
- Protection of common placeholders, markup, and format tokens.

It does not translate source-language text or rewrite meaning. It must be run after translation and validated against game-specific markup before installation.

## Glossary and translation memory

LocalizationMemory stores approved translations and terminology as UTF-8 JSON under the user's LocalAppData directory. Writes use temporary files and atomic replacement. No database server or third-party runtime is required.

## Important status

The project is in active development. Engine-specific source formats vary by game and engine version. Encrypted archives, custom serialization, proprietary codecs, and font limitations require game-specific validation. A safe workflow must back up originals, stage changes outside the game folder, validate outputs, and support rollback.