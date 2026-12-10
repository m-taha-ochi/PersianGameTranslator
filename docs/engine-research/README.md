# Engine Research Database

Research snapshot: 2026-12-09.

This directory documents engine fingerprints and localization resource layouts used by PersianGameTranslator. It is a research reference, not a guarantee that every game using an engine can be safely modified.

## Evidence policy

- **Verified**: supported by an official engine/vendor source or reproducible inspection.
- **Unverified**: plausible or reported, but not yet confirmed against authoritative documentation and a real game build.
- **Planned / preview**: announced, beta, or not generally released on the snapshot date.
- Never infer an engine from one filename or extension. Combine executable metadata, directory layout, multiple file signatures, and confidence scoring.
- Separate engine version, packaging format, localization resource location, and encryption status. A container extension (for example `.pak`) does not identify whether its contents are readable or editable.
- Unknown versions must remain **Unknown**; do not silently select the nearest supported version.

## Files

- [Version and format matrix](version-matrix.md)

## Planned runtime data model

Each fingerprint should eventually carry:

- engine ID and supported version range;
- evidence patterns (path, filename, magic/signature, executable metadata);
- positive and negative indicators;
- confidence weight and minimum threshold;
- resource types and candidate localization paths;
- read/write capability and safety constraints;
- source URLs, verification date, and evidence status;
- fixture game/build and automated test result.

Detection must be read-only. Translation support should be a separate capability from engine detection, and writes must use backup, validation, and rollback.
