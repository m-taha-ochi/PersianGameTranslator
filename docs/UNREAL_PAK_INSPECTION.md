# Unreal PAK inspection

The executable-led scan now performs a bounded metadata check for up to 100 `.pak` files.

## How it works

- Opens the archive read-only.
- Reads at most the final 1 MiB, rather than loading a multi-gigabyte PAK into RAM.
- Searches for the Unreal `PakInfo` magic and validates the version, index offset, index size, and encrypted-index flag.
- Reports whether the PAK index is marked encrypted, not encrypted, or could not be identified.

## What the result does and does not mean

`NotEncrypted` means the footer's index-encryption flag is clear. It does **not** prove every entry is plain or extractable: individual entries may still be encrypted or compressed, and format/version compatibility still matters.

`Encrypted` means the index is marked encrypted. Reading it requires the legitimate AES key for that specific game/build. The application does not guess, crack, or bypass encryption, DRM, anti-cheat, or access controls.

This first pass does not list archive entries or extract assets. It is designed to decide which safe next step is possible without touching the original game files. A future extraction stage must write to a separate staging folder, validate output, and preserve the original archive.

## For a 4.5 GB archive

The metadata pass reads only a small tail section of the file. It does not allocate 4.5 GB of memory and does not rewrite the PAK.
