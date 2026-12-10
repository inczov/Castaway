//! Low-poly primitive shapes used by the Castaway model set.

use crate::mesh::{Mesh, Vec3};

/// Axis-aligned box centered at `center`.
pub fn cuboid(center: Vec3, size: Vec3) -> Mesh {
    let hx = size.x * 0.5;
    let hy = size.y * 0.5;
    let hz = size.z * 0.5;
    let (cx, cy, cz) = (center.x, center.y, center.z);
    let mut mesh = Mesh::new();

    // +X
    mesh.add_quad(
        Vec3::new(cx + hx, cy - hy, cz - hz),
        Vec3::new(cx + hx, cy + hy, cz - hz),
        Vec3::new(cx + hx, cy + hy, cz + hz),
        Vec3::new(cx + hx, cy - hy, cz + hz),
    );
    // -X
    mesh.add_quad(
        Vec3::new(cx - hx, cy - hy, cz + hz),
        Vec3::new(cx - hx, cy + hy, cz + hz),
        Vec3::new(cx - hx, cy + hy, cz - hz),
        Vec3::new(cx - hx, cy - hy, cz - hz),
    );
    // +Y
    mesh.add_quad(
        Vec3::new(cx - hx, cy + hy, cz - hz),
        Vec3::new(cx - hx, cy + hy, cz + hz),
        Vec3::new(cx + hx, cy + hy, cz + hz),
        Vec3::new(cx + hx, cy + hy, cz - hz),
    );
    // -Y
    mesh.add_quad(
        Vec3::new(cx - hx, cy - hy, cz + hz),
        Vec3::new(cx - hx, cy - hy, cz - hz),
        Vec3::new(cx + hx, cy - hy, cz - hz),
        Vec3::new(cx + hx, cy - hy, cz + hz),
    );
    // +Z
    mesh.add_quad(
        Vec3::new(cx - hx, cy - hy, cz + hz),
        Vec3::new(cx + hx, cy - hy, cz + hz),
        Vec3::new(cx + hx, cy + hy, cz + hz),
        Vec3::new(cx - hx, cy + hy, cz + hz),
    );
    // -Z
    mesh.add_quad(
        Vec3::new(cx + hx, cy - hy, cz - hz),
        Vec3::new(cx - hx, cy - hy, cz - hz),
        Vec3::new(cx - hx, cy + hy, cz - hz),
        Vec3::new(cx + hx, cy + hy, cz - hz),
    );
    mesh
}

/// Box from min/max corners.
pub fn bounds(min: Vec3, max: Vec3) -> Mesh {
    let center = Vec3::new(
        (min.x + max.x) * 0.5,
        (min.y + max.y) * 0.5,
        (min.z + max.z) * 0.5,
    );
    let size = Vec3::new(max.x - min.x, max.y - min.y, max.z - min.z);
    cuboid(center, size)
}

/// A wooden plank: a box, optionally rotated around Y.
pub fn plank(center: Vec3, size: Vec3, yaw: f32) -> Mesh {
    let mesh = cuboid(center, size);
    if yaw.abs() > f32::EPSILON {
        mesh.translated(Vec3::new(-center.x, 0.0, -center.z))
            .rotated_y(yaw)
            .translated(Vec3::new(center.x, 0.0, center.z))
    } else {
        mesh
    }
}

/// Cylinder (or truncated cone) along +Y, base at y=0.
pub fn cylinder(bottom_radius: f32, top_radius: f32, height: f32, segments: usize) -> Mesh {
    let segments = segments.max(3);
    let mut mesh = Mesh::new();
    let step = std::f32::consts::TAU / segments as f32;

    for i in 0..segments {
        let a0 = i as f32 * step;
        let a1 = (i + 1) as f32 * step;
        let b0 = Vec3::new(bottom_radius * a0.cos(), 0.0, bottom_radius * a0.sin());
        let b1 = Vec3::new(bottom_radius * a1.cos(), 0.0, bottom_radius * a1.sin());
        let t0 = Vec3::new(top_radius * a0.cos(), height, top_radius * a0.sin());
        let t1 = Vec3::new(top_radius * a1.cos(), height, top_radius * a1.sin());

        if top_radius <= f32::EPSILON {
            mesh.add_triangle(b0, t0, b1);
        } else if bottom_radius <= f32::EPSILON {
            mesh.add_triangle(b0, t0, t1);
        } else {
            mesh.add_quad(b0, t0, t1, b1);
        }

        if top_radius > f32::EPSILON {
            let center = Vec3::new(0.0, height, 0.0);
            mesh.add_triangle(center, t1, t0);
        }
        if bottom_radius > f32::EPSILON {
            let center = Vec3::new(0.0, 0.0, 0.0);
            mesh.add_triangle(center, b0, b1);
        }
    }
    mesh
}

pub fn cone(radius: f32, height: f32, segments: usize) -> Mesh {
    cylinder(radius, 0.0, height, segments)
}

/// Flat-shaded UV sphere centered at the origin.
pub fn sphere(radius: f32, rings: usize, segments: usize) -> Mesh {
    let rings = rings.max(3);
    let segments = segments.max(4);
    let mut mesh = Mesh::new();
    let ring_step = std::f32::consts::PI / rings as f32;
    let seg_step = std::f32::consts::TAU / segments as f32;

    let point = |ring: usize, seg: usize| -> Vec3 {
        let theta = ring as f32 * ring_step;
        let phi = seg as f32 * seg_step;
        Vec3::new(
            radius * theta.sin() * phi.cos(),
            radius * theta.cos(),
            radius * theta.sin() * phi.sin(),
        )
    };

    for ring in 0..rings {
        for seg in 0..segments {
            let upper0 = point(ring, seg);
            let upper1 = point(ring, seg + 1);
            let lower0 = point(ring + 1, seg);
            let lower1 = point(ring + 1, seg + 1);

            if ring == 0 {
                mesh.add_triangle(lower0, lower1, upper0);
            } else if ring + 1 == rings {
                mesh.add_triangle(lower0, upper1, upper0);
            } else {
                mesh.add_quad(lower0, lower1, upper1, upper0);
            }
        }
    }
    mesh
}

/// Icosphere with deterministic radial displacement - used for rocks.
pub fn rock(radius: f32, seed: u32, irregularity: f32) -> Mesh {
    let phi = (1.0 + 5.0_f32.sqrt()) * 0.5;
    let mut verts = vec![
        Vec3::new(-1.0, phi, 0.0),
        Vec3::new(1.0, phi, 0.0),
        Vec3::new(-1.0, -phi, 0.0),
        Vec3::new(1.0, -phi, 0.0),
        Vec3::new(0.0, -1.0, phi),
        Vec3::new(0.0, 1.0, phi),
        Vec3::new(0.0, -1.0, -phi),
        Vec3::new(0.0, 1.0, -phi),
        Vec3::new(phi, 0.0, -1.0),
        Vec3::new(phi, 0.0, 1.0),
        Vec3::new(-phi, 0.0, -1.0),
        Vec3::new(-phi, 0.0, 1.0),
    ];
    let faces: [[usize; 3]; 20] = [
        [0, 11, 5],
        [0, 5, 1],
        [0, 1, 7],
        [0, 7, 10],
        [0, 10, 11],
        [1, 5, 9],
        [5, 11, 4],
        [11, 10, 2],
        [10, 7, 6],
        [7, 1, 8],
        [3, 9, 4],
        [3, 4, 2],
        [3, 2, 6],
        [3, 6, 8],
        [3, 8, 9],
        [4, 9, 5],
        [2, 4, 11],
        [6, 2, 10],
        [8, 6, 7],
        [9, 8, 1],
    ];

    for (i, v) in verts.iter_mut().enumerate() {
        let noise = hash_unit(seed, i as u32) * 2.0 - 1.0;
        let scale = radius * (1.0 + noise * irregularity);
        *v = v.normalized().mul(scale);
        // Squash a little so rocks sit naturally on the ground.
        v.y *= 0.72;
    }

    let mut mesh = Mesh::new();
    for face in faces {
        let a = verts[face[0]];
        let b = verts[face[1]];
        let c = verts[face[2]];
        // Guarantee outward winding for the convex shape.
        let normal = b.sub(a).cross(c.sub(a));
        let centroid = Vec3::new(
            (a.x + b.x + c.x) / 3.0,
            (a.y + b.y + c.y) / 3.0,
            (a.z + b.z + c.z) / 3.0,
        );
        if normal.x * centroid.x + normal.y * centroid.y + normal.z * centroid.z >= 0.0 {
            mesh.add_triangle(a, b, c);
        } else {
            mesh.add_triangle(a, c, b);
        }
    }
    mesh.translated(Vec3::new(0.0, radius * 0.55, 0.0))
}

/// Faceted crystal (hexagonal prism + point), base at y=0.
pub fn crystal(radius: f32, height: f32) -> Mesh {
    let body = height * 0.62;
    let mut mesh = cylinder(radius, radius * 0.82, body, 6);
    mesh.merge(&cone(radius * 0.82, height - body, 6).translated(Vec3::new(0.0, body, 0.0)));
    mesh
}

/// A stylised palm/fern leaf lying along +X, width along Z, drooping in Y.
pub fn leaf(length: f32, width: f32, droop: f32, segments: usize) -> Mesh {
    let segments = segments.max(2);
    let mut mesh = Mesh::new();
    let mut prev_left = Vec3::new(0.0, 0.0, 0.0);
    let mut prev_right = Vec3::new(0.0, 0.0, 0.0);
    for i in 0..=segments {
        let t = i as f32 / segments as f32;
        let x = length * t;
        let y = -droop * t * t;
        let half = width * 0.5 * (1.0 - t) * (0.25 + 0.75 * (t * std::f32::consts::PI).sin());
        let left = Vec3::new(x, y, -half);
        let right = Vec3::new(x, y, half);
        if i > 0 {
            mesh.add_quad(prev_left, left, right, prev_right);
        }
        prev_left = left;
        prev_right = right;
    }
    mesh
}

/// A gently curved cloth panel in the XY plane, bulging along +Z.
pub fn sail(width: f32, height: f32, bulge: f32, columns: usize, rows: usize) -> Mesh {
    let columns = columns.max(1);
    let rows = rows.max(1);
    let mut mesh = Mesh::new();
    let point = |c: usize, r: usize| -> Vec3 {
        let u = c as f32 / columns as f32;
        let v = r as f32 / rows as f32;
        let x = (u - 0.5) * width;
        let y = v * height;
        let z = (u * std::f32::consts::PI).sin() * (v * std::f32::consts::PI).sin() * bulge;
        Vec3::new(x, y, z)
    };
    for c in 0..columns {
        for r in 0..rows {
            let a = point(c, r);
            let b = point(c, r + 1);
            let cc = point(c + 1, r + 1);
            let d = point(c + 1, r);
            mesh.add_quad(a, b, cc, d);
        }
    }
    mesh
}

/// Deterministic pseudo-random in [0, 1].
pub fn hash_unit(seed: u32, index: u32) -> f32 {
    let mut x = seed.wrapping_mul(0x9E37_79B9) ^ index.wrapping_mul(0x85EB_CA6B);
    x ^= x >> 16;
    x = x.wrapping_mul(0x7FEB_352D);
    x ^= x >> 15;
    x = x.wrapping_mul(0x846C_A68B);
    x ^= x >> 16;
    (x & 0x00FF_FFFF) as f32 / 16_777_215.0
}

/// Deterministic range helper.
pub fn hash_range(seed: u32, index: u32, min: f32, max: f32) -> f32 {
    min + (max - min) * hash_unit(seed, index)
}
