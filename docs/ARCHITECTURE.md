# Architecture

## Current foundation

The repository starts with a Windows desktop shell built with C# and WPF on .NET 10.

- `src/PersianGameTranslator.App`: desktop application and Persian RTL dashboard.
- `.github/workflows/build.yml`: Windows CI build checks for x86 and x64.
- `PersianGameTranslator.sln`: Visual Studio solution.

## Planned modules

These are architectural targets, not implemented features yet:

1. **Core** — services, configuration, logging, and domain models.
2. **Game Detection** — safe game-folder inspection and engine identification.
3. **Localization Pipeline** — extraction, semantic translation, glossary, and translation memory.
4. **Persian Text** — RTL layout, shaping, typography, and text validation.
5. **Engine Adapters** — format-specific integrations with compatibility checks.
6. **Backup & Recovery** — external backups, SHA-256 verification, transactions, and rollback.
7. **Quality Assurance** — placeholder protection, terminology checks, and reports.

## Safety boundaries

- Validate targets and create verified backups before modifying game files.
- Never alter save files without explicit consent.
- Do not bypass DRM, anti-cheat, or access controls.
- Stop when a format cannot be handled safely and explain why.

## Performance

The planned manager will provide Balanced, Performance, and Low Resource profiles while preserving system responsiveness.

## Status

This is an early application shell. Game scanning, translation, AI inference, backup operations, and engine adapters are not implemented yet.
