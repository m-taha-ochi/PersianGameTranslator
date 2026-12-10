# Game Compatibility Test Queue

This is a curated PC game test matrix, not a compatibility guarantee. Every title starts as **Candidate / Not tested**. Engine labels are research leads and must be confirmed against the installed build where possible.

## Popular PC test candidates

| Priority | Game | Store / App ID | Engine family | Coverage target | Status |
|---:|---|---:|---|---|---|
| 1 | The Last of Us Part I | 1888930 | Naughty Dog proprietary engine | AAA custom engine, localization assets, UI text | Candidate |
| 2 | Raft | 648800 | Unity | Survival, crafting, dialogue/UI | Candidate |
| 3 | Rust | 252490 | Unity | Multiplayer survival, UI, item names, update/mod conflicts | Candidate |
| 4 | Red Dead Redemption 2 | 1174180 | Rockstar RAGE | AAA custom engine, large localization set | Candidate |
| 5 | Grand Theft Auto V | 271590 | Rockstar RAGE | Open-world UI, subtitles, protected/online boundaries | Candidate |
| 6 | Cyberpunk 2077 | 1091500 | REDengine 4 | Dense dialogue, quests, terminology, fonts | Candidate |
| 7 | Elden Ring | 1245620 | FromSoftware proprietary | Action RPG terminology, item descriptions, UI | Candidate |
| 8 | Hogwarts Legacy | 990080 | Unreal Engine 4 | Unreal localization and packaged assets | Candidate |
| 9 | PUBG: BATTLEGROUNDS | 578080 | Unreal Engine | Multiplayer UI and anti-cheat-safe read-only scan | Candidate |
| 10 | Satisfactory | 526870 | Unreal Engine | Crafting/building UI, large terminology set | Candidate |
| 11 | Palworld | 1623730 | Unreal Engine | Survival/crafting, packaged assets | Candidate |
| 12 | Deep Rock Galactic | 548430 | Unreal Engine | Co-op UI, mission and item terminology | Candidate |
| 13 | The Forest | 242760 | Unity | Survival, notes, inventory and UI | Candidate |
| 14 | Subnautica | 264710 | Unity | Exploration, logs, inventory and UI | Candidate |
| 15 | Valheim | 892970 | Unity | Survival/crafting, item and world terminology | Candidate |
| 16 | Phasmophobia | 739630 | Unity | Co-op UI, equipment and mission terminology | Candidate |
| 17 | Lethal Company | 1966720 | Unity | Text-heavy UI, terminal commands and mixed-language strings | Candidate |
| 18 | Among Us | 945360 | Unity | Short UI strings, chat and RTL layout | Candidate |
| 19 | Risk of Rain 2 | 632360 | Unity | Items, descriptions and UI | Candidate |
| 20 | Hacker Simulator | 1754840 | Unreal Engine (reported) | Terminal-like UI, commands/placeholders, technical vocabulary | Candidate |

## Why these games?

The matrix intentionally spans multiple engine families and text/UI patterns:
- **Unity:** Raft, Rust, The Forest, Subnautica, Valheim, Phasmophobia, Lethal Company, Among Us and Risk of Rain 2.
- **Unreal Engine:** Hogwarts Legacy, PUBG: BATTLEGROUNDS, Satisfactory, Palworld, Deep Rock Galactic and Hacker Simulator (engine lead to verify).
- **Proprietary engines:** The Last of Us Part I (Naughty Dog), Red Dead Redemption 2 and Grand Theft Auto V (RAGE), Cyberpunk 2077 (REDengine 4), and Elden Ring (FromSoftware).

The Last of Us Part I is **not** an Unreal title: Naughty Dog identifies its own engine in its PC-release technical article. Raft and Rust are Unity test candidates. Engine assignments in third-party game catalogs are useful leads, not proof for every patch or storefront build.

## Safe test sequence

1. Ask the user to select the installed game directory; never assume a Steam library path.
2. Run read-only discovery first. Record executable, directory layout, likely engine/version indicators and candidate localization assets.
3. Identify whether text appears in loose files, engine localization resources, or packaged containers such as PAK/IoStore. Detection is not extraction or modification.
4. Produce a report with confidence levels and evidence. Do not claim a file is editable merely because its extension is recognized.
5. Create and verify a backup before any authorized write. Never alter saves, anti-cheat components, DRM, online integrity systems or protected files.
6. Prefer a copied/staged game folder. Keep the original untouched and provide rollback.
7. Validate Persian shaping, RTL, mixed Persian/Latin strings, placeholders, commands, punctuation, font fallback and UI clipping.
8. For online/multiplayer titles, keep initial testing strictly read-only and do not modify files used by anti-cheat or integrity checks.

## Required test evidence

- Exact game edition, build/version and distribution platform.
- Windows version and process architecture.
- Detected engine/version evidence and confidence.
- Candidate text assets and their formats.
- Read-only scan log.
- Backup manifest and SHA-256 verification before modification.
- Before/after screenshots and rollback result for any approved modification.

## Status vocabulary

- **Candidate:** selected for a future test.
- **Scanned:** read-only discovery completed.
- **Format identified:** text resource format is understood.
- **Safe to prototype:** a reversible test path has been established.
- **Verified:** the exact game build passed the documented test suite.

Do not use “supported” or “verified” until evidence for the exact game build exists.

## Research references

- Naughty Dog technical article for The Last of Us Part I PC: https://www.naughtydog.com/blog/celebrating_the_release_of_the_last_of_us_part_i_on_pc
- PC gaming engine catalog (engine/game cross-check leads): https://www.whatistheengine.com/games
- Steam game engine overview and notable titles: https://gamechosis.com/en/charts/tech/
- Video Game Insights, The Big Game Engines Report 2025: https://vginsights.com/assets/reports/The_Big_Game_Engines_Report_of_2025.pdf
- Hacker Simulator Steam page: https://store.steampowered.com/app/1754840/
- Hacker Simulator SteamDB technology listing (verify against local build): https://steamdb.info/app/1754840/


## Expanded popular-game coverage

These additional candidates broaden the test matrix beyond the first 20 titles. They are **not tested**; engine families are provisional research labels and must be confirmed from the exact installed edition.

| Priority | Game | Store / App ID | Engine family (verify locally) | Coverage target | Status |
|---:|---|---:|---|---|---|
| 21 | Grand Theft Auto IV: The Complete Edition | 12210 | Rockstar RAGE | Legacy archive formats, subtitles and UI | Candidate |
| 22 | Grand Theft Auto: The Trilogy – The Definitive Edition | 1547000 | Unreal Engine 4 | Remaster assets, UI and subtitle rendering | Candidate |
| 23 | The Last of Us Part II Remastered | 2531310 | Naughty Dog proprietary engine | Large narrative localization, UI and fonts | Candidate |
| 24 | God of War | 1593500 | Proprietary engine | Cinematic subtitles, dialogue and UI | Candidate |
| 25 | Marvel's Spider-Man Remastered | 1817070 | Insomniac proprietary engine | Open-world text, mission UI and localization | Candidate |
| 26 | The Witcher 3: Wild Hunt | 292030 | REDengine 3 | Extensive dialogue, quests, glossary and fonts | Candidate |
| 27 | The Elder Scrolls V: Skyrim Special Edition | 489830 | Creation Engine | Plugin-based text, mods and load-order conflicts | Candidate |
| 28 | Baldur's Gate 3 | 1086940 | Larian proprietary engine (Divinity 4.0) | Branching dialogue, item text and markup tokens | Candidate |
| 29 | Dying Light 2 Stay Human | 534380 | C-Engine (Techland) | Dialogue, quest text and UI | Candidate |
| 30 | Minecraft: Java & Bedrock Edition | Microsoft Store / launcher | Java edition: Java-based; Bedrock: proprietary C++ engine | Resource packs, language files and edition separation | Candidate |

### GTA and The Last of Us test boundaries

- **GTA V and GTA IV:** begin with read-only inventory and localization-file discovery. Do not modify GTA Online, anti-cheat, DRM, launcher, or integrity-sensitive files. Any later prototype must be limited to a separately staged offline copy and a documented rollback path.
- **GTA Trilogy Definitive Edition:** treat it as a separate Unreal-based remaster target; do not assume its file formats match GTA V or GTA IV.
- **The Last of Us Part I / Part II Remastered:** these use Naughty Dog technology, not Unreal Engine. Treat each PC release as a separate build target.
- **Minecraft:** keep Java and Bedrock as separate adapters; their resource and packaging systems are not interchangeable.

### Recommended first test wave

1. **Raft** — Unity survival-game baseline.
2. **Hogwarts Legacy** — Unreal Engine packaged-content baseline.
3. **The Last of Us Part I** — proprietary AAA engine and narrative text.
4. **GTA V** — large open-world title with strict online-safety boundaries.
5. **Rust** — Unity multiplayer title; read-only only at first.
6. **The Witcher 3** — large RPG glossary and dialogue test.

The priority is test value and engine diversity, not a claim that these are a measured global popularity ranking.
