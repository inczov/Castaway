# Changelog

## Cleanup and fixes (2026-12-10)

### Gameplay fixes
- **Enemies now spawn around the raft.** They used a ring around the world
  origin, but the raft sails through a fixed world, so after a minute or two
  the fog shadows spawned far behind it and rarely reached it.
- **Loading a save on the death screen no longer gets undone.** The pending
  3-second auto-respawn used to fire afterwards and overwrite the restored
  health and hunger. It is now cancelled by any respawn or load.
- **Saving while dead is blocked.** It used to write a 0-health save.

### Robustness
- **Atomic saves with backup.** The save is written to a temp file, the
  previous save is kept as `castaway_save.json.bak`, and `Load()` falls back to
  it when the main file is corrupt. `Delete()` removes all three files.
- `GameManager` restores `Time.timeScale = 1` and clears its singleton when it
  is destroyed, so a scene reload while paused cannot leave the game frozen.
- `IslandSpawner` no longer throws if `WorldMover` is already gone when an
  island is despawned.

### Repository hygiene
- Removed build artefacts and scratch files from the project folder:
  `Library/`, `Logs/`, `UserSettings/`, Rust `target/`, `bin/` and `obj/`
  folders, `Tools/Downloads/` (scraper scripts and downloaded asset packs),
  loose preview and debug PNGs, logs, and `pirate_files.txt`.
- `.gitignore` extended to keep those out for good; added `.gitattributes`
  and `.editorconfig`.
- Screenshot moved to `docs/`; README corrected (the raft moves, it is not a
  floating origin) and a *Known limitations* section added.
- Stale doc comment in `RaftController` fixed.

### Not changed on purpose
- No scene, prefab, material or asset was touched.
- No serialized field was added or renamed, so the generated `MainScene` stays
  valid.
