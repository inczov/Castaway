# Castaway

![Castaway screenshot](docs/screenshot.png)

A 3D first-person survival-and-voyage prototype for **Unity (URP)**: you live on a
self-built wooden raft drifting through an endless fog, harvesting procedural
islands by day and fighting fog shadows by night.

Everything in the project is generated programmatically:

- **3D models** - a Rust CLI generator (`Tools/RustMeshGen`) exports low-poly
  OBJ parts (and GLB copies) into `Assets/Models/`.
- **Game content** - `Assets/Editor/ProjectAutoBuilder.cs` creates the
  materials, item/recipe/building ScriptableObjects, prefabs and the fully
  wired `MainScene` on first import (or from the `Castaway` menu).

## Opening the project

1. Open the folder in **Unity 6 (6000.0 LTS or newer)** with the URP template
   available. The package manifest already requests
   `com.unity.render-pipelines.universal`.
2. On first import the editor builder runs automatically. It generates
   `Assets/Settings/CastawayURP.asset`, materials, data assets, prefabs and
   `Assets/Scenes/MainScene.unity`.
3. Open `Assets/Scenes/MainScene.unity` and press **Play**.
4. Use `Castaway > Rebuild Prototype` to regenerate everything from scratch.

### CLI workflow

The project is registered in Unity Hub. With the Unity CLI bundled with Hub 4
(`unity.exe`) the same steps run headlessly:

```powershell
unity install 6000.0.64f1                                    # install the editor
unity projects add C:\path\to\Castaway                       # register in Hub
unity run Castaway -- -executeMethod Castaway.EditorTools.ProjectAutoBuilder.BuildFromCommandLine
```

The last command imports the project, compiles the scripts, generates all
assets, prefabs and the scene, then exits with code 0 on success.

## Controls

| Input | Action |
| --- | --- |
| `WASD` | Move (camera-relative) |
| Mouse | Look around (first person) |
| `V` | Idle emote / animation |
| `Left Shift` | Sprint (drains stamina) |
| `Space` (hold / tap) | Row the raft forward; jump onto a nearby island |
| `Left Mouse` | Attack / harvest with the equipped tool |
| `E` | Interact (resources, helm, campfire, workbench, chest, net, boarding) |
| `1`-`5` | Select hotbar slot |
| `F` | Use the selected consumable |
| `B` | Build mode (green/red ghost preview) |
| `Tab` | Inventory |
| `C` | Hand crafting |
| `Esc` | Pause / close window |
| `F5` / `F9` | Quick save / quick load |

## Game systems

- **Moving raft** (`WorldMover`): the raft sails through a fixed world and the
  ocean disc follows it; islands and debris stay where they were spawned.
  Enemies spawn in a ring around the raft, not around the world origin. See
  *Known limitations* for the float-precision caveat on very long voyages.
- **Raft** (`RaftController`, `RaftGridSystem`, `BuildingSystem`): a 3x3 tile
  deck (2x2 m tiles) that grows by placing floor sections, walls, campfires,
  workbenches, chests, auto-nets and a helm. The grid serialises to JSON.
- **Player** (`PlayerController`, `PlayerStats`, `PlayerInteraction`,
  `PlayerCombat`): isometric follow camera, health/hunger/stamina, tool-based
  harvesting and combat.
- **World** (`IslandSpawner`, `ProceduralIsland`, `ResourceNode`): a noisy
  island mesh with sand/grass submeshes and scattered trees, rocks, ore and
  loot crates every 45-60 seconds ahead of the raft.
- **Inventory & crafting** (`ItemData`, `RecipeData`, `InventorySystem`,
  `CraftingSystem`): 20 backpack slots, a 5-slot hotbar and ScriptableObject
  recipes (stone axe, stone pickaxe, wooden spear, rope, cooked fish).
- **Day/night** (`DayNightCycle`): 5 minute cycle (3 min day, 2 min night),
  fog density, ambient light, procedural sky tint, sun intensity and URP
  post-processing mood all animate.
- **Atmosphere**: procedural skybox, exponential-squared URP fog, animated
  ocean mesh, CC0 PBR textures (Poly Haven) and a URP Global Volume with
  Bloom, Vignette, Color Adjustments and ACES tonemapping.
- **Enemies** (`EnemySpawner`, `EnemyAI`, `HealthComponent`): fog shadows
  spawn at night, swim to the raft, break structures or attack the player, and
  are slowed inside campfire light. They dissolve at dawn.
- **UI** (`UIManager`, `HUDController`, `InventoryUI`, `BuildMenuUI`,
  `CraftingUI`, `ChestUI`, `HotbarUI`): vitals bars, clock, interaction
  prompts, notifications, hotbar and all windows. The inventory uses
  Rust-style drag-and-drop, shift-click quick moves and right-click splitting;
  the startup menu offers Singleplayer / Online and a RU/EN language toggle.

## Project layout

```
Assets/
  Editor/                 ProjectAutoBuilder (assets, prefabs, scene)
  Models/                 Rust-generated OBJ parts + GLB copies + manifest
  Scripts/
    Core/                 GameManager, DayNightCycle, ObjectPooler,
                          WorldMover, SaveSystem, RaycastUtility
    Player/               PlayerController, PlayerInteraction,
                          PlayerCombat, PlayerStats, IsometricCamera
    Raft/                 RaftController, RaftGridSystem, BuildingSystem,
                          RaftStructure, Campfire, StorageChest, AutoNet
    World/                IslandSpawner, ProceduralIsland, ResourceNode,
                          LootCrate, FloatingDebris, WaterSurface
    Crafting/             ItemData, RecipeData, InventorySystem,
                          CraftingSystem, GameDatabase
    Enemies/              EnemyAI, EnemySpawner, HealthComponent
    UI/                   UIManager, HUDController, InventoryUI,
                          BuildMenuUI, CraftingUI, HotbarUI, ChestUI
  Data/ Materials/ Prefabs/ Scenes/   (generated by the editor builder)
Tools/
  RustMeshGen/            Rust procedural mesh generator (mesh-tools)
  DllToolShim/            dlltool -> lld-link shim for this build machine
  CompileCheck/           Offline C# compile checks against Unity API stubs
  build_models.ps1        Rebuilds models
```

## Regenerating the 3D models

```powershell
powershell -ExecutionPolicy Bypass -File Tools/build_models.ps1
```

The generator uses the open-source `mesh-tools` Rust crate for GLB export and
its own OBJ writer for Unity-native output. See `Tools/RustMeshGen/README.md`.

## Verification

The project was verified in layers on the machine it was generated on:

1. **Real Unity assemblies** - Unity 6000.0.64f1 was installed locally and the
   entire codebase (runtime + editor scripts) is compiled against the actual
   `UnityEngine.*` / `UnityEditor.*` managed assemblies shipped with the
   editor, with `TreatWarningsAsErrors` enabled and **0 errors / 0 warnings**:

   ```powershell
   powershell -ExecutionPolicy Bypass -File Tools/CompileCheck/check_against_unity.ps1
   ```

2. **API stubs** - on machines without Unity, hand-written UnityEngine /
   UnityEditor stubs (`Tools/CompileCheck`) still compile-check the code:

   ```powershell
   dotnet build Tools/CompileCheck/CompileCheck.csproj
   dotnet build Tools/CompileCheck/EditorCheck/EditorCheck.csproj
   ```

3. **Rust** - the mesh generator builds with **0 warnings**, has geometry unit
   tests (`cargo test`) and generates 18 models (3036 triangles).

4. **Play Mode smoke test** - the generated scene is opened in the real editor,
   run for 8 seconds in play mode and checked for runtime errors and missing
   singletons. The verdict lands in `castaway_smoke_result.txt`
   (**PASS**: player, raft, world mover, day/night, island spawner, UI,
   inventory and enemy spawner all initialised; 9 starting raft cells,
   helm and campfire placed):

   ```powershell
   & "<UnityEditor>\Unity.exe" -batchmode -projectPath . -castawaySmoke `
       -executeMethod Castaway.EditorTools.RuntimeSmokeTest.Run
   ```

The editor itself was installed and driven through the Unity CLI
(`unity install`, `unity projects add`, `unity run`); the project is registered
in Unity Hub as **Castaway**.

## Known limitations

- **Float precision on very long trips.** The raft advances through a fixed
  world, so positions grow without bound. Visible jitter starts somewhere
  beyond ~10 km from the origin. A proper origin shift (re-centering every
  root object) has not been implemented.
- **Saves do not include the world.** Player vitals, inventory, raft, time of
  day and day count are saved; islands, enemies and crate contents are not.
- **Legacy input.** All input uses `UnityEngine.Input`; migrate to the Input
  System before adding rebinding or gamepad support.
- **Single script assembly.** There are no `.asmdef` files, so every script
  change recompiles all scripts.
- **No automated unit tests** beyond the Play Mode smoke test.

## Saving

The full game state (player vitals, inventory, raft grid with structures and
their contents, time of day) is stored as JSON in
`Application.persistentDataPath/castaway_save.json`. Saves are written
atomically (temp file, then copy) and the previous save is kept as
`castaway_save.json.bak`, which is used automatically if the main file is
unreadable. You cannot save while dead. The raft grid alone can
also be saved/loaded as standalone JSON via `RaftGridSystem.SaveToJson()` /
`LoadFromJson()`.
