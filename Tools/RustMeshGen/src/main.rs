//! Castaway procedural mesh generator.
//!
//! Generates Unity-ready Wavefront OBJ parts plus a manifest consumed by
//! `Assets/Editor/ProjectAutoBuilder.cs`. GLB copies are exported through the
//! open-source `mesh-tools` crate.

mod mesh;
mod models;
mod shapes;

use std::error::Error;
use std::fs;
use std::path::{Path, PathBuf};

use mesh::Model;
use mesh_tools::compat::{point3_new, vector3_new};
use mesh_tools::{GltfBuilder, Triangle};

fn main() -> Result<(), Box<dyn Error>> {
    let mut out_dir = PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("../../Assets/Models");
    let mut glb_dir: Option<PathBuf> = None;

    let args: Vec<String> = std::env::args().skip(1).collect();
    let mut i = 0;
    while i < args.len() {
        match args[i].as_str() {
            "--out" => {
                i += 1;
                out_dir = PathBuf::from(args.get(i).ok_or("--out requires a path")?);
            }
            "--glb" => {
                i += 1;
                glb_dir = Some(PathBuf::from(args.get(i).ok_or("--glb requires a path")?));
            }
            "--no-glb" => glb_dir = None,
            "--help" | "-h" => {
                println!("castaway-meshgen [--out <dir>] [--glb <dir>] [--no-glb]");
                return Ok(());
            }
            other => return Err(format!("unknown argument: {other}").into()),
        }
        i += 1;
    }

    // GLB goes next to the OBJ files unless explicitly disabled.
    let glb_dir = glb_dir.or_else(|| Some(out_dir.join("GLB")));

    fs::create_dir_all(&out_dir)?;
    let all_models = models::build_all();
    let mut manifest = String::new();
    manifest.push_str("{\n  \"models\": [\n");

    let mut total_triangles = 0usize;
    for (model_index, model) in all_models.iter().enumerate() {
        total_triangles += model.triangle_count();
        for part in &model.parts {
            let file_name = format!("{}_{}.obj", model.name, part.name);
            part.mesh.write_obj(&out_dir.join(&file_name))?;
        }

        if let Some(dir) = &glb_dir {
            fs::create_dir_all(dir)?;
            export_glb(model, &dir.join(format!("{}.glb", model.name)))?;
        }

        manifest.push_str("    {\n");
        manifest.push_str(&format!("      \"name\": \"{}\",\n", model.name));
        manifest.push_str(&format!(
            "      \"collider\": \"{}\",\n",
            model.collider.kind_name()
        ));
        manifest.push_str(&format!(
            "      \"colliderCenter\": {{ \"x\": {:.4}, \"y\": {:.4}, \"z\": {:.4} }},\n",
            model.collider.center.x, model.collider.center.y, model.collider.center.z
        ));
        manifest.push_str(&format!(
            "      \"colliderSize\": {{ \"x\": {:.4}, \"y\": {:.4}, \"z\": {:.4} }},\n",
            model.collider.size.x, model.collider.size.y, model.collider.size.z
        ));
        manifest.push_str("      \"parts\": [\n");
        for (part_index, part) in model.parts.iter().enumerate() {
            manifest.push_str(&format!(
                "        {{ \"file\": \"{}_{}.obj\", \"material\": \"{}\" }}{}\n",
                model.name,
                part.name,
                part.material,
                if part_index + 1 < model.parts.len() {
                    ","
                } else {
                    ""
                }
            ));
        }
        manifest.push_str("      ]\n    }");
        if model_index + 1 < all_models.len() {
            manifest.push(',');
        }
        manifest.push('\n');
    }
    manifest.push_str("  ]\n}\n");
    fs::write(out_dir.join("model_manifest.json"), manifest)?;

    println!(
        "Generated {} models ({} triangles) into {}",
        all_models.len(),
        total_triangles,
        out_dir.display()
    );
    if let Some(dir) = &glb_dir {
        println!("GLB copies exported to {}", dir.display());
    }
    Ok(())
}

fn export_glb(model: &Model, path: &Path) -> Result<(), Box<dyn Error>> {
    let mut builder = GltfBuilder::new();
    let mut nodes = Vec::new();

    for part in &model.parts {
        let material = builder.create_basic_material(
            Some(format!("{}_{}", model.name, part.material)),
            mesh::palette_color(&part.material),
        );

        let positions: Vec<_> = part
            .mesh
            .positions
            .iter()
            .map(|p| point3_new(p.x, p.y, p.z))
            .collect();
        let normals: Vec<_> = part
            .mesh
            .normals
            .iter()
            .map(|n| vector3_new(n.x, n.y, n.z))
            .collect();
        let texcoords: Vec<_> = part
            .mesh
            .uvs
            .iter()
            .map(|uv| mesh_tools::compat::vector2_new(uv[0], uv[1]))
            .collect();
        let triangles: Vec<Triangle> = part
            .mesh
            .triangles
            .iter()
            .map(|t| Triangle::new(t[0], t[1], t[2]))
            .collect();

        let mesh_index = builder.create_simple_mesh(
            Some(part.name.clone()),
            &positions,
            &triangles,
            Some(normals),
            Some(texcoords),
            Some(material),
        );
        let node = builder.add_node(
            Some(part.name.clone()),
            Some(mesh_index),
            Some([0.0, 0.0, 0.0]),
            None,
            None,
        );
        nodes.push(node);
    }

    builder.add_scene(Some(model.name.clone()), Some(nodes));
    let path_str = path
        .to_str()
        .ok_or_else(|| format!("invalid GLB path: {}", path.display()))?;
    builder.export_glb(path_str)?;
    Ok(())
}
