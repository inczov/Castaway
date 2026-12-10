//! Minimal flat-shaded triangle mesh with OBJ export and optional GLB export.

use std::fs;
use std::io::{self, Write};
use std::path::Path;

#[derive(Clone, Copy, Debug)]
pub struct Vec3 {
    pub x: f32,
    pub y: f32,
    pub z: f32,
}

impl std::ops::Add for Vec3 {
    type Output = Vec3;
    fn add(self, rhs: Vec3) -> Vec3 {
        Vec3::new(self.x + rhs.x, self.y + rhs.y, self.z + rhs.z)
    }
}

impl std::ops::Sub for Vec3 {
    type Output = Vec3;
    fn sub(self, rhs: Vec3) -> Vec3 {
        Vec3::new(self.x - rhs.x, self.y - rhs.y, self.z - rhs.z)
    }
}

impl std::ops::Mul<f32> for Vec3 {
    type Output = Vec3;
    fn mul(self, rhs: f32) -> Vec3 {
        Vec3::new(self.x * rhs, self.y * rhs, self.z * rhs)
    }
}

impl Vec3 {
    pub const fn new(x: f32, y: f32, z: f32) -> Self {
        Self { x, y, z }
    }

    pub fn add(self, other: Vec3) -> Vec3 {
        Vec3::new(self.x + other.x, self.y + other.y, self.z + other.z)
    }

    pub fn sub(self, other: Vec3) -> Vec3 {
        Vec3::new(self.x - other.x, self.y - other.y, self.z - other.z)
    }

    pub fn mul(self, scalar: f32) -> Vec3 {
        Vec3::new(self.x * scalar, self.y * scalar, self.z * scalar)
    }

    pub fn cross(self, other: Vec3) -> Vec3 {
        Vec3::new(
            self.y * other.z - self.z * other.y,
            self.z * other.x - self.x * other.z,
            self.x * other.y - self.y * other.x,
        )
    }

    pub fn length(self) -> f32 {
        (self.x * self.x + self.y * self.y + self.z * self.z).sqrt()
    }

    pub fn normalized(self) -> Vec3 {
        let len = self.length();
        if len <= f32::EPSILON {
            Vec3::new(0.0, 1.0, 0.0)
        } else {
            self.mul(1.0 / len)
        }
    }
}

#[derive(Clone, Default)]
pub struct Mesh {
    pub positions: Vec<Vec3>,
    pub normals: Vec<Vec3>,
    pub uvs: Vec<[f32; 2]>,
    pub triangles: Vec<[u32; 3]>,
}

impl Mesh {
    pub fn new() -> Self {
        Self::default()
    }

    /// Adds one flat-shaded triangle. Vertices are duplicated so every face
    /// keeps a single, hard normal - the classic low-poly look. UVs use a box
    /// projection (one texture repeat per metre) so tiling PBR textures work
    /// on every model without a manual unwrap.
    pub fn add_triangle(&mut self, a: Vec3, b: Vec3, c: Vec3) {
        let normal = b.sub(a).cross(c.sub(a)).normalized();
        let base = self.positions.len() as u32;
        self.positions.extend([a, b, c]);
        self.normals.extend([normal, normal, normal]);
        self.uvs.extend([project_uv(a, normal), project_uv(b, normal), project_uv(c, normal)]);
        self.triangles.push([base, base + 1, base + 2]);
    }

    /// Adds a quad as two triangles (a, b, c, d in winding order).
    pub fn add_quad(&mut self, a: Vec3, b: Vec3, c: Vec3, d: Vec3) {
        self.add_triangle(a, b, c);
        self.add_triangle(a, c, d);
    }

    pub fn merge(&mut self, other: &Mesh) {
        let offset = self.positions.len() as u32;
        self.positions.extend_from_slice(&other.positions);
        self.normals.extend_from_slice(&other.normals);
        self.uvs.extend_from_slice(&other.uvs);
        for tri in &other.triangles {
            self.triangles
                .push([tri[0] + offset, tri[1] + offset, tri[2] + offset]);
        }
    }

    pub fn translated(mut self, offset: Vec3) -> Self {
        for p in &mut self.positions {
            *p = p.add(offset);
        }
        self
    }

    pub fn scaled(mut self, scale: Vec3) -> Self {
        for p in &mut self.positions {
            *p = Vec3::new(p.x * scale.x, p.y * scale.y, p.z * scale.z);
        }
        // Non-uniform scaling changes normals; recompute per face is not
        // possible after flat duplication, so approximate with inverse scale.
        for n in &mut self.normals {
            *n = Vec3::new(
                n.x / scale.x.max(f32::EPSILON),
                n.y / scale.y.max(f32::EPSILON),
                n.z / scale.z.max(f32::EPSILON),
            )
            .normalized();
        }
        self
    }

    pub fn rotated_y(mut self, radians: f32) -> Self {
        let (sin, cos) = radians.sin_cos();
        for p in &mut self.positions {
            *p = Vec3::new(p.x * cos + p.z * sin, p.y, -p.x * sin + p.z * cos);
        }
        for n in &mut self.normals {
            *n = Vec3::new(n.x * cos + n.z * sin, n.y, -n.x * sin + n.z * cos);
        }
        self
    }

    pub fn rotated_x(mut self, radians: f32) -> Self {
        let (sin, cos) = radians.sin_cos();
        for p in &mut self.positions {
            *p = Vec3::new(p.x, p.y * cos - p.z * sin, p.y * sin + p.z * cos);
        }
        for n in &mut self.normals {
            *n = Vec3::new(n.x, n.y * cos - n.z * sin, n.y * sin + n.z * cos);
        }
        self
    }

    pub fn rotated_z(mut self, radians: f32) -> Self {
        let (sin, cos) = radians.sin_cos();
        for p in &mut self.positions {
            *p = Vec3::new(p.x * cos - p.y * sin, p.x * sin + p.y * cos, p.z);
        }
        for n in &mut self.normals {
            *n = Vec3::new(n.x * cos - n.y * sin, n.x * sin + n.y * cos, n.z);
        }
        self
    }

    pub fn triangle_count(&self) -> usize {
        self.triangles.len()
    }

    pub fn is_empty(&self) -> bool {
        self.triangles.is_empty()
    }

    /// Writes a Wavefront OBJ file. Unity imports this format natively.
    pub fn write_obj(&self, path: &Path) -> io::Result<()> {
        if let Some(parent) = path.parent() {
            fs::create_dir_all(parent)?;
        }
        let mut file = io::BufWriter::new(fs::File::create(path)?);
        let stem = path
            .file_stem()
            .and_then(|s| s.to_str())
            .unwrap_or("mesh");
        writeln!(file, "# Castaway procedural low-poly mesh")?;
        writeln!(file, "# generated by castaway-meshgen (Rust)")?;
        writeln!(file, "o {}", stem)?;
        for p in &self.positions {
            writeln!(file, "v {:.5} {:.5} {:.5}", p.x, p.y, p.z)?;
        }
        for n in &self.normals {
            writeln!(file, "vn {:.5} {:.5} {:.5}", n.x, n.y, n.z)?;
        }
        for uv in &self.uvs {
            writeln!(file, "vt {:.5} {:.5}", uv[0], uv[1])?;
        }
        for tri in &self.triangles {
            writeln!(
                file,
                "f {0}/{0}/{0} {1}/{1}/{1} {2}/{2}/{2}",
                tri[0] + 1,
                tri[1] + 1,
                tri[2] + 1
            )?;
        }
        file.flush()
    }
}

/// Box-projected UV in metres: picks the two axes least aligned with the face
/// normal so texel density stays uniform on every side of a box.
fn project_uv(position: Vec3, normal: Vec3) -> [f32; 2] {
    let ax = normal.x.abs();
    let ay = normal.y.abs();
    let az = normal.z.abs();
    if ay >= ax && ay >= az {
        [position.x, position.z]
    } else if ax >= az {
        [position.z, position.y]
    } else {
        [position.x, position.y]
    }
}

/// A named piece of a model. Every part becomes its own OBJ file and its own
/// material slot inside the prefab generated by the Unity editor builder.
#[derive(Clone)]
pub struct Part {
    pub name: String,
    pub material: String,
    pub mesh: Mesh,
}

impl Part {
    pub fn new(name: &str, material: &str, mesh: Mesh) -> Self {
        Self {
            name: name.to_string(),
            material: material.to_string(),
            mesh,
        }
    }
}

/// One complete model made of one or more material parts.
#[derive(Clone)]
pub struct Model {
    pub name: String,
    pub parts: Vec<Part>,
    pub collider: ColliderDesc,
}

#[derive(Clone, Copy)]
pub enum ColliderKind {
    None,
    Box,
    Capsule,
}

#[derive(Clone, Copy)]
pub struct ColliderDesc {
    pub kind: ColliderKind,
    pub center: Vec3,
    pub size: Vec3,
}

impl ColliderDesc {
    pub const fn none() -> Self {
        Self {
            kind: ColliderKind::None,
            center: Vec3::new(0.0, 0.0, 0.0),
            size: Vec3::new(0.0, 0.0, 0.0),
        }
    }

    pub const fn boxed(center: Vec3, size: Vec3) -> Self {
        Self {
            kind: ColliderKind::Box,
            center,
            size,
        }
    }

    pub const fn capsule(center: Vec3, radius: f32, height: f32) -> Self {
        Self {
            kind: ColliderKind::Capsule,
            center,
            size: Vec3::new(radius, height, radius),
        }
    }

    pub fn kind_name(&self) -> &'static str {
        match self.kind {
            ColliderKind::None => "none",
            ColliderKind::Box => "box",
            ColliderKind::Capsule => "capsule",
        }
    }
}

impl Model {
    pub fn new(name: &str, collider: ColliderDesc) -> Self {
        Self {
            name: name.to_string(),
            parts: Vec::new(),
            collider,
        }
    }

    pub fn with_part(mut self, name: &str, material: &str, mesh: Mesh) -> Self {
        if !mesh.is_empty() {
            self.parts.push(Part::new(name, material, mesh));
        }
        self
    }

    pub fn triangle_count(&self) -> usize {
        self.parts.iter().map(|p| p.mesh.triangle_count()).sum()
    }
}

/// Material palette shared by the GLB exporter.
pub fn palette_color(material: &str) -> [f32; 4] {
    match material {
        "wood" => [0.52, 0.34, 0.18, 1.0],
        "wood_dark" => [0.33, 0.21, 0.11, 1.0],
        "leaf" => [0.20, 0.48, 0.23, 1.0],
        "leaf_dark" => [0.13, 0.33, 0.17, 1.0],
        "stone" => [0.44, 0.44, 0.46, 1.0],
        "ore" => [0.63, 0.70, 0.76, 1.0],
        "metal" => [0.55, 0.58, 0.62, 1.0],
        "cloth" => [0.78, 0.70, 0.52, 1.0],
        "ember" => [1.0, 0.42, 0.08, 1.0],
        "skin" => [0.82, 0.63, 0.45, 1.0],
        "player_cloth" => [0.20, 0.36, 0.48, 1.0],
        "hair" => [0.18, 0.12, 0.08, 1.0],
        "shadow" => [0.10, 0.09, 0.16, 1.0],
        "eye" => [0.55, 0.95, 1.0, 1.0],
        "sand" => [0.80, 0.70, 0.48, 1.0],
        _ => [0.75, 0.75, 0.75, 1.0],
    }
}
