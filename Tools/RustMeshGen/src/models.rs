//! The complete Castaway low-poly model set.

use crate::mesh::{ColliderDesc, Mesh, Model, Vec3};
use crate::shapes::{
    bounds, cone, crystal, cuboid, cylinder, hash_range, leaf, plank, rock, sail, sphere,
};

fn v(x: f32, y: f32, z: f32) -> Vec3 {
    Vec3::new(x, y, z)
}

fn post(center: Vec3, radius: f32, height: f32, segments: usize) -> Mesh {
    cylinder(radius, radius * 0.92, height, segments).translated(center)
}

/// Horizontal log lying along X (or Z when `along_z` is true).
fn log(center: Vec3, radius: f32, length: f32, along_z: bool, segments: usize) -> Mesh {
    let base = cylinder(radius, radius * 0.94, length, segments)
        .translated(v(0.0, -length * 0.5, 0.0));
    let rotated = if along_z {
        base.rotated_x(std::f32::consts::FRAC_PI_2)
    } else {
        base.rotated_z(std::f32::consts::FRAC_PI_2)
    };
    rotated.translated(center)
}

fn raft_floor() -> Model {
    let mut wood = Mesh::new();
    for i in 0..5 {
        let x = -0.8 + i as f32 * 0.4;
        wood.merge(&plank(
            v(x, -0.06, 0.0),
            v(0.37, 0.12, 2.0),
            0.0,
        ));
    }
    for z in [-0.75_f32, 0.75] {
        wood.merge(&plank(v(0.0, -0.17, z), v(1.9, 0.1, 0.16), 0.0));
    }
    // Rope lashing at the corners.
    for x in [-0.85_f32, 0.85] {
        for z in [-0.85_f32, 0.85] {
            wood.merge(&cuboid(v(x, -0.18, z), v(0.12, 0.06, 0.12)));
        }
    }
    Model::new(
        "raft_floor",
        ColliderDesc::boxed(v(0.0, -0.08, 0.0), v(2.0, 0.16, 2.0)),
    )
    .with_part("wood", "wood", wood)
}

fn wall() -> Model {
    let mut wood = Mesh::new();
    for i in 0..5 {
        let x = -0.66 + i as f32 * 0.33;
        wood.merge(&plank(v(x, 0.78, 0.0), v(0.3, 1.45, 0.1), 0.0));
    }
    for y in [0.32_f32, 1.36] {
        wood.merge(&plank(v(0.0, y, 0.02), v(1.86, 0.13, 0.11), 0.0));
    }
    for x in [-0.93_f32, 0.93] {
        wood.merge(&plank(v(x, 0.9, 0.0), v(0.12, 1.8, 0.14), 0.0));
    }
    // Diagonal brace.
    wood.merge(
        &cuboid(Vec3::new(0.0, 0.0, 0.0), v(0.1, 1.55, 0.07))
            .rotated_z(0.62)
            .translated(v(0.0, 0.82, 0.03)),
    );
    Model::new(
        "wall",
        ColliderDesc::boxed(v(0.0, 0.9, 0.0), v(2.0, 1.8, 0.24)),
    )
    .with_part("wood", "wood", wood)
}

fn campfire() -> Model {
    let mut stones = Mesh::new();
    for i in 0..9 {
        let angle = i as f32 / 9.0 * std::f32::consts::TAU;
        let r = hash_range(11, i, 0.4, 0.52);
        stones.merge(
            &rock(0.14, 40 + i, 0.28)
                .rotated_y(angle)
                .translated(v(angle.cos() * r, -0.02, angle.sin() * r)),
        );
    }
    let mut logs = Mesh::new();
    for i in 0..3 {
        let angle = i as f32 / 3.0 * std::f32::consts::PI;
        logs.merge(
            &log(v(0.0, 0.16, 0.0), 0.09, 0.72, false, 6)
                .rotated_y(angle),
        );
    }
    let mut embers = Mesh::new();
    for i in 0..3 {
        let angle = i as f32 * 2.1;
        embers.merge(
            &cone(0.16 - i as f32 * 0.03, 0.38 + i as f32 * 0.08, 5)
                .translated(v(angle.cos() * 0.08, 0.14, angle.sin() * 0.08)),
        );
    }
    Model::new(
        "campfire",
        ColliderDesc::boxed(v(0.0, 0.25, 0.0), v(1.1, 0.5, 1.1)),
    )
    .with_part("stones", "stone", stones)
    .with_part("logs", "wood_dark", logs)
    .with_part("embers", "ember", embers)
}

fn workbench() -> Model {
    let mut wood = Mesh::new();
    for i in 0..3 {
        wood.merge(&plank(
            v(0.0, 0.86, -0.28 + i as f32 * 0.28),
            v(1.5, 0.09, 0.25),
            0.0,
        ));
    }
    for x in [-0.63_f32, 0.63] {
        for z in [-0.34_f32, 0.34] {
            wood.merge(&plank(v(x, 0.42, z), v(0.11, 0.84, 0.11), 0.0));
        }
    }
    wood.merge(&plank(v(0.0, 0.24, 0.0), v(1.32, 0.07, 0.62), 0.0));
    // Small shelf supports.
    for x in [-0.63_f32, 0.63] {
        wood.merge(&plank(v(x, 0.55, 0.0), v(0.08, 0.5, 0.08), 0.0));
    }

    let mut metal = Mesh::new();
    // Saw blade + handle.
    metal.merge(&cuboid(v(-0.25, 0.94, 0.05), v(0.62, 0.03, 0.13)));
    metal.merge(&cuboid(v(0.12, 0.97, 0.05), v(0.18, 0.08, 0.08)));
    // Hammer head.
    metal.merge(&cuboid(v(0.42, 0.95, -0.18), v(0.2, 0.1, 0.1)));
    metal.merge(&cuboid(v(0.42, 0.97, -0.18), v(0.06, 0.16, 0.06)));
    Model::new(
        "workbench",
        ColliderDesc::boxed(v(0.0, 0.48, 0.0), v(1.55, 0.95, 0.75)),
    )
    .with_part("wood", "wood", wood)
    .with_part("tools", "metal", metal)
}

fn chest() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&cuboid(v(0.0, 0.24, 0.0), v(0.9, 0.44, 0.6)));
    wood.merge(&cuboid(v(0.0, 0.52, 0.0), v(0.94, 0.16, 0.64)));
    wood.merge(&plank(v(0.0, 0.62, 0.0), v(0.9, 0.05, 0.6), 0.0));
    let mut metal = Mesh::new();
    for x in [-0.32_f32, 0.32] {
        metal.merge(&cuboid(v(x, 0.34, 0.0), v(0.08, 0.6, 0.65)));
    }
    metal.merge(&cuboid(v(0.0, 0.5, 0.32), v(0.16, 0.18, 0.06)));
    metal.merge(&cuboid(v(0.0, 0.36, 0.33), v(0.1, 0.08, 0.04)));
    Model::new(
        "chest",
        ColliderDesc::boxed(v(0.0, 0.33, 0.0), v(0.95, 0.66, 0.65)),
    )
    .with_part("wood", "wood", wood)
    .with_part("metal", "metal", metal)
}

fn net() -> Model {
    let mut wood = Mesh::new();
    for x in [-0.62_f32, 0.62] {
        wood.merge(&plank(v(x, 0.8, 0.0), v(0.09, 1.6, 0.09), 0.0));
        wood.merge(&plank(v(x, 1.55, 0.0), v(0.13, 0.1, 0.13), 0.0));
    }
    wood.merge(&plank(v(0.0, 1.58, 0.0), v(1.3, 0.08, 0.08), 0.0));
    wood.merge(&plank(v(0.0, 0.1, 0.0), v(1.34, 0.08, 0.12), 0.0));

    let mut cloth = Mesh::new();
    for i in 0..7 {
        let x = -0.55 + i as f32 * 0.183;
        cloth.merge(&cuboid(v(x, 0.82, 0.0), v(0.025, 1.5, 0.025)));
    }
    for i in 0..8 {
        let y = 0.14 + i as f32 * 0.195;
        cloth.merge(&cuboid(v(0.0, y, 0.0), v(1.2, 0.025, 0.025)));
    }
    Model::new(
        "net",
        ColliderDesc::boxed(v(0.0, 0.8, 0.0), v(1.35, 1.65, 0.25)),
    )
    .with_part("frame", "wood", wood)
    .with_part("net", "cloth", cloth)
}

fn sail_model() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&post(v(0.0, 0.0, 0.0), 0.09, 3.3, 7));
    wood.merge(&log(v(0.0, 2.75, 0.0), 0.07, 2.0, false, 6));
    wood.merge(&log(v(0.0, 0.85, 0.0), 0.06, 2.0, false, 6));
    wood.merge(&plank(v(0.0, 0.15, 0.22), v(0.5, 0.2, 0.5), 0.0));
    let cloth = sail(1.85, 1.8, 0.28, 5, 6)
        .rotated_y(std::f32::consts::FRAC_PI_2)
        .translated(v(0.0, 0.95, 0.0));
    Model::new(
        "sail",
        ColliderDesc::boxed(v(0.0, 1.65, 0.0), v(0.4, 3.3, 2.0)),
    )
    .with_part("mast", "wood", wood)
    .with_part("cloth", "cloth", cloth)
}

fn helm() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&plank(v(0.0, 0.45, 0.0), v(0.26, 0.9, 0.26), 0.0));
    wood.merge(&plank(v(0.0, 0.9, 0.12), v(0.4, 0.12, 0.35), 0.0));
    let center = v(0.0, 1.1, 0.26);
    for i in 0..8 {
        let angle = i as f32 / 8.0 * std::f32::consts::TAU;
        wood.merge(
            &cuboid(Vec3::new(0.0, 0.0, 0.0), v(0.055, 0.92, 0.055))
                .rotated_z(angle)
                .translated(center),
        );
        wood.merge(
            &sphere(0.055, 3, 5).translated(v(
                center.x - angle.sin() * 0.46,
                center.y + angle.cos() * 0.46,
                center.z,
            )),
        );
    }
    for i in 0..12 {
        let angle = i as f32 / 12.0 * std::f32::consts::TAU;
        wood.merge(
            &cuboid(Vec3::new(0.0, 0.0, 0.0), v(0.06, 0.2, 0.06))
                .rotated_z(angle)
                .translated(v(
                    center.x - angle.sin() * 0.44,
                    center.y + angle.cos() * 0.44,
                    center.z,
                )),
        );
    }
    wood.merge(&cylinder(0.09, 0.09, 0.16, 8).rotated_x(std::f32::consts::FRAC_PI_2).translated(center));
    Model::new(
        "helm",
        ColliderDesc::boxed(v(0.0, 0.7, 0.0), v(0.8, 1.4, 0.6)),
    )
    .with_part("wood", "wood", wood)
}

fn palm_tree() -> Model {
    let mut trunk = Mesh::new();
    let mut pos = v(0.0, 0.0, 0.0);
    let mut tilt = 0.0_f32;
    for i in 0..6 {
        let radius = 0.18 - i as f32 * 0.014;
        trunk.merge(
            &cylinder(radius, radius * 0.9, 0.86, 7)
                .rotated_z(tilt)
                .translated(pos),
        );
        pos = v(
            pos.x - tilt.sin() * 0.84,
            pos.y + tilt.cos() * 0.84,
            pos.z,
        );
        tilt += 0.055;
    }

    let mut leaves = Mesh::new();
    for layer in 0..2 {
        let count = if layer == 0 { 7 } else { 5 };
        let length = if layer == 0 { 2.3 } else { 1.6 };
        for i in 0..count {
            let angle = i as f32 / count as f32 * std::f32::consts::TAU
                + layer as f32 * 0.45;
            leaves.merge(
                &leaf(length, 0.55, 0.8 + layer as f32 * 0.25, 4)
                    .rotated_z(0.28 + layer as f32 * 0.2)
                    .rotated_y(angle)
                    .translated(pos),
            );
        }
    }
    // Coconuts.
    for i in 0..3 {
        let angle = i as f32 * 2.1;
        leaves.merge(
            &sphere(0.11, 3, 5)
                .translated(v(pos.x + angle.cos() * 0.16, pos.y - 0.1, pos.z + angle.sin() * 0.16)),
        );
    }

    Model::new(
        "palm_tree",
        ColliderDesc::capsule(v(0.0, 2.2, 0.0), 0.35, 4.4),
    )
    .with_part("trunk", "wood", trunk)
    .with_part("leaves", "leaf", leaves)
}

fn pine_tree() -> Model {
    let mut trunk = Mesh::new();
    trunk.merge(&cylinder(0.15, 0.11, 2.6, 7));
    let mut leaves = Mesh::new();
    leaves.merge(&cone(1.15, 1.7, 8).translated(v(0.0, 0.9, 0.0)));
    leaves.merge(&cone(0.9, 1.45, 8).translated(v(0.0, 1.75, 0.0)));
    leaves.merge(&cone(0.6, 1.2, 8).translated(v(0.0, 2.55, 0.0)));
    Model::new(
        "pine_tree",
        ColliderDesc::capsule(v(0.0, 1.75, 0.0), 0.3, 3.5),
    )
    .with_part("trunk", "wood_dark", trunk)
    .with_part("leaves", "leaf_dark", leaves)
}

fn rock_model() -> Model {
    let mut stone = rock(0.62, 7, 0.26);
    stone.merge(&rock(0.28, 19, 0.3).translated(v(0.5, 0.0, 0.25)));
    Model::new(
        "rock",
        ColliderDesc::boxed(v(0.15, 0.4, 0.1), v(1.3, 0.8, 1.0)),
    )
    .with_part("stone", "stone", stone)
}

fn ore_model() -> Model {
    let base = rock(0.62, 23, 0.3);
    let mut ore = Mesh::new();
    for i in 0..6 {
        let angle = i as f32 * 1.7;
        let r = 0.2 + hash_range(5, i, 0.0, 0.28);
        ore.merge(
            &crystal(0.11 + hash_range(9, i, 0.0, 0.05), 0.4 + hash_range(13, i, 0.0, 0.35))
                .rotated_z(hash_range(17, i, -0.35, 0.35))
                .rotated_y(angle)
                .translated(v(angle.cos() * r, 0.45, angle.sin() * r)),
        );
    }
    Model::new(
        "ore_rock",
        ColliderDesc::boxed(v(0.0, 0.45, 0.0), v(1.25, 0.9, 1.1)),
    )
    .with_part("stone", "stone", base)
    .with_part("ore", "ore", ore)
}

fn loot_crate() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&cuboid(v(0.0, 0.32, 0.0), v(0.8, 0.6, 0.8)));
    for x in [-0.32_f32, 0.32] {
        for z in [-0.32_f32, 0.32] {
            wood.merge(&cuboid(v(x, 0.32, z), v(0.1, 0.64, 0.1)));
        }
    }
    wood.merge(&cuboid(v(0.0, 0.64, 0.0), v(0.84, 0.08, 0.84)));
    let mut metal = Mesh::new();
    metal.merge(&cuboid(v(0.0, 0.48, 0.0), v(0.86, 0.07, 0.86)));
    metal.merge(&cuboid(v(0.0, 0.2, 0.0), v(0.86, 0.07, 0.86)));
    metal.merge(&cuboid(v(0.0, 0.38, 0.42), v(0.14, 0.16, 0.05)));
    Model::new(
        "loot_crate",
        ColliderDesc::boxed(v(0.0, 0.34, 0.0), v(0.88, 0.72, 0.88)),
    )
    .with_part("wood", "wood", wood)
    .with_part("metal", "metal", metal)
}

fn player() -> Model {
    let mut cloth = Mesh::new();
    // Legs.
    for x in [-0.14_f32, 0.14] {
        cloth.merge(&cuboid(v(x, 0.38, 0.0), v(0.19, 0.76, 0.23)));
        cloth.merge(&cuboid(v(x, 0.06, 0.04), v(0.21, 0.12, 0.3)));
    }
    // Torso.
    cloth.merge(&cuboid(v(0.0, 1.06, 0.0), v(0.52, 0.62, 0.29)));
    cloth.merge(&cuboid(v(0.0, 0.76, 0.0), v(0.56, 0.1, 0.32)));
    // Scarf.
    cloth.merge(&cuboid(v(0.0, 1.36, 0.0), v(0.42, 0.1, 0.3)));

    let mut skin = Mesh::new();
    for x in [-0.35_f32, 0.35] {
        skin.merge(&cuboid(v(x, 1.06, 0.0), v(0.14, 0.58, 0.18)));
        skin.merge(&cuboid(v(x, 0.76, 0.02), v(0.15, 0.14, 0.2)));
    }
    skin.merge(&sphere(0.22, 4, 6).translated(v(0.0, 1.62, 0.0)));
    // Nose gives a readable facing direction from the isometric camera.
    skin.merge(&cuboid(v(0.0, 1.6, 0.21), v(0.07, 0.08, 0.08)));

    let hair = sphere(0.225, 3, 6)
        .scaled(v(1.0, 0.62, 1.0))
        .translated(v(0.0, 1.72, -0.02));

    Model::new(
        "player",
        ColliderDesc::capsule(v(0.0, 0.9, 0.0), 0.32, 1.8),
    )
    .with_part("cloth", "player_cloth", cloth)
    .with_part("skin", "skin", skin)
    .with_part("hair", "hair", hair)
}

fn shadow_enemy() -> Model {
    let mut shadow = Mesh::new();
    shadow.merge(&cone(0.55, 1.35, 7).translated(v(0.0, 0.0, 0.0)));
    shadow.merge(&sphere(0.36, 4, 7).scaled(v(1.0, 0.9, 1.0)).translated(v(0.0, 1.18, 0.0)));
    shadow.merge(&cone(0.3, 0.6, 7).translated(v(0.0, 1.1, 0.0)));
    // Wispy arms.
    for side in [-1.0_f32, 1.0] {
        shadow.merge(
            &cone(0.11, 0.8, 5)
                .rotated_z(side * 1.05)
                .translated(v(side * 0.28, 1.0, 0.0)),
        );
    }
    // Tendrils at the base.
    for i in 0..4 {
        let angle = i as f32 / 4.0 * std::f32::consts::TAU;
        shadow.merge(
            &cone(0.08, 0.45, 4)
                .rotated_z(0.9)
                .rotated_y(angle)
                .translated(v(angle.cos() * 0.4, 0.0, angle.sin() * 0.4)),
        );
    }

    let mut eyes = Mesh::new();
    for x in [-0.11_f32, 0.11] {
        eyes.merge(&sphere(0.055, 3, 5).translated(v(x, 1.22, 0.29)));
    }

    Model::new(
        "shadow_enemy",
        ColliderDesc::capsule(v(0.0, 0.8, 0.0), 0.4, 1.6),
    )
    .with_part("shadow", "shadow", shadow)
    .with_part("eyes", "eye", eyes)
}

fn barrel() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&cylinder(0.33, 0.3, 0.72, 10));
    wood.merge(&cylinder(0.3, 0.32, 0.06, 10).translated(v(0.0, 0.68, 0.0)));
    let mut metal = Mesh::new();
    for y in [0.14_f32, 0.52] {
        metal.merge(&cylinder(0.345, 0.345, 0.055, 10).translated(v(0.0, y, 0.0)));
    }
    Model::new(
        "barrel",
        ColliderDesc::boxed(v(0.0, 0.38, 0.0), v(0.72, 0.76, 0.72)),
    )
    .with_part("wood", "wood", wood)
    .with_part("metal", "metal", metal)
}

fn debris_plank() -> Model {
    let mut wood = Mesh::new();
    wood.merge(&plank(v(0.0, 0.05, 0.0), v(0.3, 0.1, 1.5), 0.2));
    wood.merge(&plank(v(0.22, 0.03, 0.2), v(0.24, 0.08, 1.1), -0.35));
    Model::new(
        "debris_plank",
        ColliderDesc::boxed(v(0.0, 0.05, 0.0), v(0.6, 0.12, 1.6)),
    )
    .with_part("wood", "wood", wood)
}

fn raft_hull() -> Model {
    let mut wood = Mesh::new();
    // Chunky underside that gives the starting 3x3 raft a boat-like silhouette.
    wood.merge(&bounds(v(-3.0, -0.9, -2.4), v(3.0, -0.18, 2.4)));
    for x in [-2.6_f32, 0.0, 2.6] {
        wood.merge(&plank(v(x, -0.65, 0.0), v(0.5, 0.55, 5.2), 0.0));
    }
    // Bow wedge.
    wood.merge(
        &cuboid(v(0.0, -0.55, 2.9), v(4.2, 0.6, 1.2))
            .rotated_x(-0.18),
    );
    Model::new("raft_hull", ColliderDesc::none()).with_part("wood", "wood_dark", wood)
}

/// Every model generated into Assets/Models.
pub fn build_all() -> Vec<Model> {
    vec![
        raft_floor(),
        raft_hull(),
        wall(),
        campfire(),
        workbench(),
        chest(),
        net(),
        sail_model(),
        helm(),
        palm_tree(),
        pine_tree(),
        rock_model(),
        ore_model(),
        loot_crate(),
        player(),
        shadow_enemy(),
        barrel(),
        debris_plank(),
    ]
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn all_models_have_valid_geometry() {
        let all = build_all();
        assert_eq!(all.len(), 18);
        for model in &all {
            assert!(!model.parts.is_empty(), "{} has no parts", model.name);
            for part in &model.parts {
                let mesh = &part.mesh;
                assert!(!mesh.is_empty(), "{} {} is empty", model.name, part.name);
                assert_eq!(mesh.positions.len(), mesh.normals.len());
                assert_eq!(mesh.positions.len(), mesh.uvs.len());
                let vertex_count = mesh.positions.len() as u32;
                for triangle in &mesh.triangles {
                    for &index in triangle {
                        assert!(index < vertex_count, "{} {} has an out-of-range index", model.name, part.name);
                    }
                }
                for normal in &mesh.normals {
                    assert!((normal.length() - 1.0).abs() < 0.01, "{} {} normal is not unit length", model.name, part.name);
                }
            }
        }
    }

    #[test]
    fn model_names_and_parts_are_unique() {
        let all = build_all();
        let mut names = std::collections::HashSet::new();
        for model in &all {
            assert!(names.insert(model.name.clone()), "duplicate model name {}", model.name);
            let mut parts = std::collections::HashSet::new();
            for part in &model.parts {
                assert!(parts.insert(part.name.clone()), "duplicate part {} in {}", part.name, model.name);
            }
        }
    }
}
