🎮 PersianGameTranslator

Native-first Persian Localization Toolkit for PC Games

Making PC games feel native in Persian.

PersianGameTranslator is a Windows application under active development designed to localize PC games into natural, grammatically correct Persian (Farsi) using deterministic Persian language processing, translation memory, glossaries, and game-specific localization adapters. An optional OpenAI-compatible semantic translation provider is available for exported Unreal LOCRES tables; no cloud API is mandatory for the core application.

Our goal is to create a powerful, safe, and user-friendly Persian localization platform that understands both the technical structure of games and the linguistic complexity of Persian.

---

🔬 Engine Forensics

A version-family research matrix covering engine generations, localization resources, archive/container formats, compatibility traps, undocumented/private formats, Persian RTL requirements, and implementation status is maintained in [docs/ENGINE_FORENSICS.md](docs/ENGINE_FORENSICS.md). Detection, read, write, and in-game validation are tracked as separate capabilities; a detected engine is not automatically a supported translator.

---

✨ Project Vision

We aim to build a comprehensive localization solution that:

- Translates game content into natural and fluent Persian.
- Understands Persian grammar, syntax, sentence structure, and writing conventions.
- Works offline without requiring a permanent internet connection.
- Supports multiple game engines and PC game launchers.
- Preserves original game files and provides reliable recovery.
- Uses available computer hardware efficiently without unnecessary system load.

---

🚀 Planned Features

Feature| Description
🧠 Persian Language Intelligence| Natural Persian sentence generation and grammatical validation.
🤖 Translation Providers| Optional translation providers; the core must remain usable without a mandatory model server or API key.
📚 Game-Specific Glossary| Consistent character names, terminology, and expressions.
🔄 RTL Support| Persian right-to-left text handling and mixed-language correction.
🧪 Translation Quality Lab| Detection of incomplete, incorrect, and unnatural translations.
🧠 Translation Memory| Reuse of previously approved translations.
📊 Localization Reports| Detailed translation progress and status reports.
🧩 Mod Compatibility Detection| Detection of possible conflicts with mods and game updates.
🔤 Font and Text Optimization| Detection of text overflow, spacing, and display issues.
💾 Backup and Recovery| Automatic backups, integrity verification, and restoration.
⚙️ Smart Hardware Utilization| Intelligent CPU, GPU, RAM, VRAM, and storage management.
🛡️ Game Safety| Validation and safe installation procedures.

---

🌍 Planned Game Engine Support

The architecture is intended to support the following engines:

1. Unity
2. Unreal Engine
3. Godot
4. GameMaker
5. CryEngine
6. RPG Maker
7. Ren'Py
8. Cocos Creator
9. Defold
10. Construct 3

Support will be implemented through engine-specific adapters and compatibility testing.

Actual compatibility may vary depending on game versions, file formats, encryption, and technical restrictions.

The version-by-version implementation order, acceptance gates, and planned release targets are tracked in [Engine Compatibility Roadmap](docs/ENGINE_COMPATIBILITY_ROADMAP.md). The detailed research matrix is available in [Engine Forensics](docs/ENGINE_FORENSICS.md). A planned engine is not considered supported until its parser, writer, regression fixtures, and game validation meet the documented gates.

---

🎯 Planned Launcher Compatibility

- Steam
- Epic Games Store
- Rockstar Games Launcher
- Ubisoft Connect
- EA app
- GOG Galaxy

Launcher detection and game management are planned without modifying launcher security mechanisms.

---

📝 Persian Language Technology

PersianGameTranslator is designed to go beyond word-for-word translation.

Its planned Persian language system will consider:

- Subject, object, predicate, and sentence structure.
- Verb conjugation, tense, person, and number.
- Formal and informal writing styles.
- Natural Persian word order.
- Correct half-spaces (ZWNJ).
- Persian punctuation and typography.
- Context, character personality, and narrative tone.
- Consistent terminology throughout each game.

The objective is to produce Persian that feels naturally written, not mechanically translated.

---

💻 Hardware and Performance

PersianGameTranslator is planned to use available hardware intelligently.

Component| Planned Usage
CPU| Text analysis, file processing, and parallel workloads.
GPU| AI acceleration when supported.
RAM| Model and translation data management.
VRAM| GPU-based model execution.
SSD| Fast model loading and file operations.
Storage| Translation memory, glossaries, and backups.

Smart Performance Manager

Three planned performance profiles:

- Balanced: Recommended everyday mode.
- Performance: Faster processing using available resources within safe limits.
- Low Resource: Reduced resource usage for weaker computers.

The application will prioritize system responsiveness, sensible memory usage, and thermal safety rather than unnecessary maximum hardware utilization.

---

🪟 Platform Support

Platform| Architecture
Windows 10| x86 / x64
Windows 11| x86 / x64

Primary target: Windows x64.

The x86 edition may require reduced functionality because of memory and local AI model limitations.

Exact Windows build compatibility and feature availability will be validated during development.

---

🔐 Safety and Reliability

Game Safety First is a core design principle.

Planned safeguards include:

- Automatic backups before modifications.
- SHA-256 integrity verification.
- Transaction-based installation.
- Rollback and restoration mechanisms.
- Validation before modifying game files.
- Protection against accidental modification of save files.
- Avoiding unauthorized DRM or anti-cheat bypasses.
- Stopping operations when a safe modification cannot be established.

Compatibility with every game cannot be guaranteed.

---

🎨 User Interface

The planned interface will feature:

- Persian-first user experience.
- Right-to-left layout.
- Modern dark gaming aesthetic.
- Subtle gradients and glass-inspired elements.
- Clean typography using Vazirmatn.
- Lucide-based icons.
- Simple navigation and clear progress indicators.

---

📦 Distribution

The planned distribution format is a Windows installer:

"Setup.exe"

Separate x86 and x64 builds are planned, subject to technical compatibility.

Local AI models may be distributed separately to keep the main installer reasonably sized.

---

📌 Project Status

Current Stage: Windows application core and safe localization tooling

Implemented and exposed in the Windows app:
- [x] Read-only game scan and engine detection profiles.
- [x] Unreal PAK/IoStore read-only text extraction, original LOCRES sidecar preservation, and TSV export.
- [x] Persian typography normalization in the UI, including protected placeholders and URLs.
- [x] Localization QA for placeholders and markup before saving approved translations.
- [x] Local glossary and approved translation memory.
- [x] SHA-256 verified backup and recovery foundation.
- [x] x86/x64 build workflow and self-contained Setup.exe packaging workflow configured.

Still under development:
- [x] OpenAI-compatible semantic translation of exported Unreal LOCRES TSV rows when an API key is configured.
- [x] LOCRES v0-v3 binary write-back with hash preservation and read-after-write verification.
- [x] repak-based separate patch PAK creation with source version/mount-point checks and archive listing verification.
- [x] retoc raw-chunk IoStore full-container rebuild helper with manifest/path checks and output verification.
- [ ] Real-game fixture validation, in-game load-order checks, and safe deployment/rollback for each supported game.
- [ ] Full RTL shaping/font integration and in-game regression testing.
- [ ] Compatibility verification against a real Hacker Simulator installation.

Engine adapter source files beyond the currently integrated Unreal extraction foundation remain prototypes. A configured installer pipeline is not the same as a verified release: Setup.exe availability will be confirmed only after the latest CI packaging run succeeds.

This is a development preview. Compatibility and translation are not yet complete.

---

⚖️ Ownership and License

Proprietary Software — All Rights Reserved.

PersianGameTranslator is a proprietary project.

Public repository visibility does not grant permission to copy, modify, redistribute, or commercially use the software or its source code.

All rights are reserved by the project owner unless explicitly authorized in writing.

---

⚠️ Disclaimer

PersianGameTranslator is an independent project and is not affiliated with, endorsed by, or sponsored by Unity, Epic Games, Valve, Microsoft, or any other game engine, launcher, or game publisher.

All trademarks and product names belong to their respective owners.

---

🎮 PersianGameTranslator

Breaking language barriers, one game at a time.
