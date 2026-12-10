# Engine Version and Format Matrix

Research snapshot: **2026-12-09**. This matrix is a starting point for investigation, not a claim of complete support.

Legend: ✅ verified by the supplied research or an official source linked below · ⚠️ unverified / needs a real-game fixture · 🧪 preview or planned.

| Engine | Version status on snapshot date | Main content/package formats | Candidate text/localization locations | Detection risks |
|---|---|---|---|---|
| Unity | 6.3 LTS; 6.0 LTS support ended Oct 2026. Unity 7 beta claim needs a dated official source ⚠️ | `globalgamemanagers`, `level*`, `sharedassets*`, `resources.assets`, AssetBundles / Addressables; `data.unity3d` is not universal | Serialized assets, Addressables and AssetBundles ⚠️ | Names/layouts vary by Unity version and build pipeline |
| Unreal Engine | 5.8 released Jun 23 2026 ✅; UE6 Early Access targeted for end of 2027 🧪 | `.pak`, `.utoc`, `.ucas` | `Content/Localization/{Target}/`, `.locres`, `.locmeta` | AES-encrypted containers, IoStore vs Pak, project-specific packaging |
| Godot | 4.7.2 stable released Aug 18 2026 ✅ | `.pck` ⚠️ | CSV (UTF-8) and PO are common localization workflows ✅ | PCK encryption and custom export layouts ⚠️ |
| GameMaker | LTS 2026.1 announced/released Dec 8 2026 ✅; GMRT is beta/preview 🧪 | `data.win` for relevant legacy/runtime builds ✅ | Strings may be embedded in `data.win` ⚠️ | GMRT and legacy runtime formats differ |
| RPG Maker | MV and MZ; Unite (Unity-based); U2U scheduled for Jan 28 2027 🧪 | MV: `www/data/*.json`; MZ: `data/*.json` | `System.json` and other database JSON files | Unite is Unity-based; do not apply MV/MZ paths to it |
| Ren'Py | 8.6.2 stable released Nov 26 2026 ✅ | `.rpa`, `.rpyc`, `.rpy` | `game/tl/<language>/` | Some shipped games include only compiled `.rpyc` scripts |
| CryEngine | 5.7 LTS claim needs official/version-specific confirmation ⚠️ | `.pak` | `Localization/*_XML.pak` and XML claim ⚠️ | Loose XML may exist, but package conventions vary |
| Cocos Creator | 3.8 LTS / 3.8.8 claim needs confirmation ⚠️ | Asset Bundles | Game-specific resource/config layouts ⚠️ | `.cconb` / `.bin` mapping needs version-specific fixtures |
| Defold | 1.12.x / 1.13.0 and 1.14.2 beta claims need official confirmation ⚠️ | Archive and manifest formats | Game-specific; inspect project/export metadata ⚠️ | Live Update formats and compatibility vary by release |
| Construct 3 | r488 beta claim; stable version needs dated official confirmation ⚠️ | Web export commonly includes `data.json`, runtime JS | `data.json` and sometimes script resources ⚠️ | A `.c3p` project is a ZIP container; exported games differ |

## Confirmed release notes checked for this snapshot

- Unity 6.3 LTS support information: https://unity.com/releases/unity-6/support
- Unreal Engine 5.8 release (June 23, 2026): https://www.unrealengine.com/news/unreal-engine-5-8-is-now-available
- Unreal Engine 6 Early Access target (end of 2027): https://www.unrealengine.com/news/state-of-unreal-2026-top-news-from-the-show
- Godot 4.7.2 stable (August 18, 2026): https://godotengine.org/article/maintenance-release-godot-4-7-2/
- GameMaker LTS 2026.1 / beta update (December 8, 2026): https://gamemaker.io/en/blog/lts-update-nightly-beta
- RPG Maker U2U scheduled launch (January 28, 2027): https://wpnext.rpgmakerofficial.com/en/news/2747/
- Ren'Py 8.6.2 release list (November 26, 2026): https://www.renpy.org/release_list.html

## Implementation rules

1. Treat every unverified cell as research-only; do not enable extraction or writing from it.
2. Keep detection and extraction adapters separate.
3. For each supported format, create fixture tests from legally accessible sample games or test projects.
4. Test false positives (for example, a generic `.pak` file must not imply Unreal).
5. Preserve unknown files. Never overwrite archives in place; stage output separately, validate it, and keep a restorable backup.
6. Record exact engine/build version whenever known. Do not promise support for all versions based on a single fixture.
