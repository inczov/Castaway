# Castaway - Rust mesh generator

Procedural low-poly 3D asset generator for the Castaway Unity prototype,
written in Rust.

## What it does

- Builds the full model set (raft, buildings, trees, rocks, player, enemy...)
  from parametric primitives (`src/shapes.rs`, `src/models.rs`).
- Writes flat-shaded, hard-normal Wavefront **OBJ** parts into `Assets/Models/`
  (Unity imports OBJ natively), one file per material part.
- Optionally exports binary glTF (**GLB**) copies through the open-source
  [`mesh-tools`](https://github.com/NoAuxCordAudi/mesh-tools) crate (MIT).
- Writes `Assets/Models/model_manifest.json`, which the Unity editor builder
  reads to assemble prefabs (part files, materials, collider descriptors).

## Run

From the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File Tools/build_models.ps1
```

or directly, with the `windows-gnu` toolchain configured:

```powershell
cd Tools/RustMeshGen
cargo run --release
```

Options: `--out <dir>` (default `Assets/Models`), `--glb <dir>`,
`--no-glb`.

## Tests

```powershell
cd Tools/RustMeshGen
cargo test --release
```

The unit tests validate every generated model: non-empty parts, in-range
triangle indices, unit-length normals and unique model/part names.

## Note about this machine

The default `x86_64-pc-windows-msvc` target cannot link here because no MSVC
linker is installed. The build script uses the `stable-x86_64-pc-windows-gnu`
toolchain with `rust-lld` and the `Tools/DllToolShim` helper, which replaces the
missing MinGW `dlltool` for `raw-dylib` imports. On a machine with Visual Studio
Build Tools you can simply run `cargo run --release` with the default toolchain.
