using System.Collections.Generic;
using Castaway.Raft;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Castaway.EditorTools
{
    public static partial class ProjectAutoBuilder
    {
        private static GameObject CreateRaft(
            PrefabLibrary prefabs,
            Dictionary<string, BuildingData> buildings,
            Dictionary<string, Material> materials,
            out RaftGridSystem grid,
            out BuildingSystem buildingSystem,
            out Transform respawnPoint)
        {
            Material wood = materials["deck_wood"];
            Material dark = materials["wood_dark"];
            Material rope = materials["rope"];

            GameObject raft = new GameObject("Raft");
            RaftController controller = raft.AddComponent<RaftController>();
            grid = raft.AddComponent<RaftGridSystem>();
            buildingSystem = raft.AddComponent<BuildingSystem>();

            Transform floorsRoot = CreateRaftChild(raft.transform, "Floors", Vector3.zero);
            Transform structuresRoot = CreateRaftChild(raft.transform, "Structures", Vector3.zero);
            Transform hull = CreateRaftChild(raft.transform, "Hull", Vector3.zero);
            Transform deckTrim = CreateRaftChild(raft.transform, "Deck Trim", Vector3.zero);
            Transform props = CreateRaftChild(raft.transform, "Deck Props", Vector3.zero);

            Wire(grid, "floorPrefab", prefabs.RaftFloor);
            Wire(grid, "floorsRoot", floorsRoot);
            Wire(grid, "structuresRoot", structuresRoot);
            Wire(grid, "buildingCatalog", new List<BuildingData>(buildings.Values));
            Wire(grid, "startingStructures", new List<RaftGridSystem.StartingStructure>
            {
                // The voyage starts with a wreck: a crude tiller and nothing
                // else. Campfire, workbench, storage, sails and cargo all have
                // to be earned back through scavenging and crafting.
                new RaftGridSystem.StartingStructure { building = buildings["helm"], cell = new Vector2Int(0, 1) }
            });

            // ------------------------------------------------------------------
            // Hull: seven buoyant logs, cross beams and a pointed bow.
            // ------------------------------------------------------------------
            for (int i = -3; i <= 3; i++)
            {
                AddPart(hull, "Hull Log " + i, PrimitiveType.Cylinder,
                    new Vector3(i * 0.88f, -0.42f, 0f),
                    Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(0.27f, 3.55f, 0.27f),
                    i % 2 == 0 ? wood : dark);
            }
            for (int i = -1; i <= 1; i++)
            {
                AddPart(hull, "Keel Beam " + i, PrimitiveType.Cylinder,
                    new Vector3(0f, -0.68f, i * 2.1f),
                    Quaternion.Euler(0f, 0f, 90f),
                    new Vector3(0.23f, 3.15f, 0.23f),
                    dark);
            }
            AddPart(hull, "Bow Plank Left", PrimitiveType.Cube,
                new Vector3(-1.22f, 0.01f, 3.32f), Quaternion.Euler(0f, 31f, 0f),
                new Vector3(1.95f, 0.12f, 0.44f), wood);
            AddPart(hull, "Bow Plank Right", PrimitiveType.Cube,
                new Vector3(1.22f, 0.01f, 3.32f), Quaternion.Euler(0f, -31f, 0f),
                new Vector3(1.95f, 0.12f, 0.44f), wood);
            AddPart(hull, "Bow Nose", PrimitiveType.Cube,
                new Vector3(0f, 0.02f, 3.98f), Quaternion.Euler(0f, 45f, 0f),
                new Vector3(0.62f, 0.15f, 0.62f), dark);
            AddPart(hull, "Bowsprit", PrimitiveType.Cylinder,
                new Vector3(0f, 0.2f, 3.7f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.12f, 1.05f, 0.12f), wood);
            AddPart(hull, "Bowsprit Brace", PrimitiveType.Cylinder,
                new Vector3(0f, 0.16f, 3.15f), Quaternion.Euler(58f, 0f, 0f),
                new Vector3(0.07f, 0.45f, 0.07f), dark);

            // ------------------------------------------------------------------
            // Low rim, corner posts and lashings.
            // ------------------------------------------------------------------
            AddPart(deckTrim, "Rim Port", PrimitiveType.Cylinder,
                new Vector3(-3.03f, -0.02f, 0f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.17f, 3.08f, 0.17f), dark);
            AddPart(deckTrim, "Rim Starboard", PrimitiveType.Cylinder,
                new Vector3(3.03f, -0.02f, 0f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.17f, 3.08f, 0.17f), dark);
            AddPart(deckTrim, "Rim Bow", PrimitiveType.Cylinder,
                new Vector3(0f, -0.02f, 3.03f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.17f, 3.08f, 0.17f), dark);
            AddPart(deckTrim, "Rim Stern", PrimitiveType.Cylinder,
                new Vector3(0f, -0.02f, -3.03f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.17f, 3.08f, 0.17f), dark);

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = new Vector3(x * 2.9f, 0f, z * 2.9f);
                    AddPart(deckTrim, "Corner Post", PrimitiveType.Cylinder,
                        corner + new Vector3(0f, 0.4f, 0f), Quaternion.identity,
                        new Vector3(0.11f, 0.4f, 0.11f), dark);
                    AddPart(deckTrim, "Corner Cap", PrimitiveType.Cylinder,
                        corner + new Vector3(0f, 0.82f, 0f), Quaternion.identity,
                        new Vector3(0.14f, 0.04f, 0.14f), wood);
                    AddPart(deckTrim, "Corner Lashing", PrimitiveType.Cylinder,
                        corner + new Vector3(0f, 0.58f, 0f), Quaternion.identity,
                        new Vector3(0.135f, 0.045f, 0.135f), rope);
                }
            }

            // ------------------------------------------------------------------
            // No mast at all. A single loose oar is the only propulsion:
            // hold SPACE to row until the player crafts and installs a sail.
            // ------------------------------------------------------------------
            Transform oar = CreateRaftChild(props, "Rowing Oar", new Vector3(-1.75f, 0.12f, -2.2f));
            oar.localRotation = Quaternion.Euler(0f, 28f, -12f);
            AddPart(oar, "Shaft", PrimitiveType.Cylinder,
                new Vector3(0f, 0f, 0f), Quaternion.Euler(76f, 0f, 0f),
                new Vector3(0.045f, 1.05f, 0.045f), wood);
            AddPart(oar, "Blade", PrimitiveType.Cube,
                new Vector3(0f, 0f, 1.05f), Quaternion.identity,
                new Vector3(0.16f, 0.04f, 0.42f), dark);
            AddPart(props, "Loose Plank", PrimitiveType.Cube,
                new Vector3(1.65f, 0.04f, -0.85f), Quaternion.Euler(0f, 17f, 4f),
                new Vector3(1.45f, 0.07f, 0.26f), dark);
            AddPart(props, "Rope Scrap", PrimitiveType.Cylinder,
                new Vector3(-1.5f, 0.06f, -1.65f), Quaternion.identity,
                new Vector3(0.34f, 0.035f, 0.34f), rope);

            // ------------------------------------------------------------------
            // Control points and wake.
            // ------------------------------------------------------------------
            Transform helmSeat = CreateRaftChild(raft.transform, "Helm Seat", new Vector3(0f, 0.12f, 1.25f));
            Wire(controller, "helmSeat", helmSeat);
            respawnPoint = CreateRaftChild(raft.transform, "Respawn Point", new Vector3(0f, 0.12f, -1.5f));

            GameObject wake = new GameObject("Wake");
            wake.transform.SetParent(raft.transform, false);
            wake.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            wake.AddComponent<MeshFilter>();
            MeshRenderer wakeRenderer = wake.AddComponent<MeshRenderer>();
            wakeRenderer.sharedMaterial = materials["foam"];
            wakeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            wakeRenderer.receiveShadows = false;
            RaftWake raftWake = wake.AddComponent<RaftWake>();
            Wire(raftWake, "foamMaterial", materials["foam"]);
            Wire(raftWake, "innerRadius", 3.05f);
            Wire(raftWake, "outerRadius", 4.4f);
            Wire(raftWake, "trailLength", 20f);
            Wire(raftWake, "trailWidth", 2.4f);

            return raft;
        }

        private static Transform CreateRaftChild(Transform parent, string name, Vector3 localPosition)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            return child.transform;
        }

        private static void AddRope(Transform parent, Vector3 start, Vector3 end, float radius, Material material)
        {
            Vector3 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.001f)
            {
                return;
            }
            AddPart(parent, "Rigging Rope", PrimitiveType.Cylinder,
                (start + end) * 0.5f,
                Quaternion.FromToRotation(Vector3.up, delta.normalized),
                new Vector3(radius, length * 0.5f, radius),
                material);
        }

        private static void AddBarrelProp(
            Transform parent,
            Vector3 localPosition,
            float scale,
            float yaw,
            Material wood,
            Material hoop)
        {
            Transform barrel = CreateRaftChild(parent, "Barrel", localPosition);
            barrel.localRotation = Quaternion.Euler(0f, yaw, 0f);
            AddPart(barrel, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.36f * scale, 0f), Quaternion.identity,
                new Vector3(0.3f * scale, 0.36f * scale, 0.3f * scale), wood);
            AddPart(barrel, "Hoop Lower", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f * scale, 0f), Quaternion.identity,
                new Vector3(0.315f * scale, 0.025f * scale, 0.315f * scale), hoop);
            AddPart(barrel, "Hoop Upper", PrimitiveType.Cylinder,
                new Vector3(0f, 0.6f * scale, 0f), Quaternion.identity,
                new Vector3(0.315f * scale, 0.025f * scale, 0.315f * scale), hoop);
            AddPart(barrel, "Lid", PrimitiveType.Cylinder,
                new Vector3(0f, 0.72f * scale, 0f), Quaternion.identity,
                new Vector3(0.27f * scale, 0.02f * scale, 0.27f * scale), hoop);
        }

        private static void AddCrateProp(
            Transform parent,
            Vector3 localPosition,
            float scale,
            float yaw,
            Material wood,
            Material dark)
        {
            Transform crate = CreateRaftChild(parent, "Crate", localPosition);
            crate.localRotation = Quaternion.Euler(0f, yaw, 0f);
            AddPart(crate, "Body", PrimitiveType.Cube,
                new Vector3(0f, 0.31f * scale, 0f), Quaternion.identity,
                new Vector3(0.62f, 0.62f, 0.62f) * scale, wood);
            AddPart(crate, "Edge Left", PrimitiveType.Cube,
                new Vector3(-0.3f * scale, 0.31f * scale, 0f), Quaternion.identity,
                new Vector3(0.055f, 0.64f, 0.64f) * scale, dark);
            AddPart(crate, "Edge Right", PrimitiveType.Cube,
                new Vector3(0.3f * scale, 0.31f * scale, 0f), Quaternion.identity,
                new Vector3(0.055f, 0.64f, 0.64f) * scale, dark);
            AddPart(crate, "Brace", PrimitiveType.Cube,
                new Vector3(0f, 0.31f * scale, 0.315f * scale), Quaternion.Euler(0f, 0f, 34f),
                new Vector3(0.09f, 0.78f, 0.04f) * scale, dark);
        }

        private static void AddRopeCoil(Transform parent, Vector3 localPosition, Material rope)
        {
            Transform coil = CreateRaftChild(parent, "Rope Coil", localPosition);
            AddPart(coil, "Coil A", PrimitiveType.Cylinder,
                new Vector3(0f, 0.04f, 0f), Quaternion.identity,
                new Vector3(0.3f, 0.04f, 0.3f), rope);
            AddPart(coil, "Coil B", PrimitiveType.Cylinder,
                new Vector3(0.05f, 0.09f, 0.03f), Quaternion.identity,
                new Vector3(0.26f, 0.03f, 0.26f), rope);
            AddPart(coil, "Coil C", PrimitiveType.Cylinder,
                new Vector3(-0.02f, 0.13f, 0.01f), Quaternion.identity,
                new Vector3(0.2f, 0.025f, 0.2f), rope);
        }

        private static Mesh CreateClothMesh(string name, float width, float height, int columns, int rows)
        {
            int vertexCount = (columns + 1) * (rows + 1);
            Vector3[] vertices = new Vector3[vertexCount];
            Vector2[] uvs = new Vector2[vertexCount];
            Vector3[] normals = new Vector3[vertexCount];
            Vector4[] tangents = new Vector4[vertexCount];
            int[] triangles = new int[columns * rows * 6];

            for (int y = 0; y <= rows; y++)
            {
                float v = (float)y / rows;
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns;
                    int index = y * (columns + 1) + x;
                    vertices[index] = new Vector3((u - 0.5f) * width, v * height, 0f);
                    uvs[index] = new Vector2(u, v);
                    normals[index] = new Vector3(0f, 0f, -1f);
                    tangents[index] = new Vector4(1f, 0f, 0f, -1f);
                }
            }

            int triangle = 0;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    int a = y * (columns + 1) + x;
                    int b = a + 1;
                    int c = a + columns + 1;
                    int d = c + 1;
                    triangles[triangle++] = a;
                    triangles[triangle++] = c;
                    triangles[triangle++] = b;
                    triangles[triangle++] = b;
                    triangles[triangle++] = c;
                    triangles[triangle++] = d;
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A tapered pennant: the left edge is pinned to the mast and the
        /// cloth narrows to a point so it reads as a flag, not a red card.
        /// </summary>
        private static Mesh CreatePennantMesh(string name, float length, float height, int columns, int rows)
        {
            int vertexCount = (columns + 1) * (rows + 1);
            Vector3[] vertices = new Vector3[vertexCount];
            Vector2[] uvs = new Vector2[vertexCount];
            Vector3[] normals = new Vector3[vertexCount];
            Vector4[] tangents = new Vector4[vertexCount];
            int[] triangles = new int[columns * rows * 6];

            for (int x = 0; x <= columns; x++)
            {
                float u = (float)x / columns;
                float span = Mathf.Lerp(height, height * 0.05f, u);
                float bottom = (height - span) * 0.5f;
                for (int y = 0; y <= rows; y++)
                {
                    float v = (float)y / rows;
                    int index = y * (columns + 1) + x;
                    vertices[index] = new Vector3(u * length, bottom + v * span, 0f);
                    uvs[index] = new Vector2(u, v);
                    normals[index] = new Vector3(0f, 0f, -1f);
                    tangents[index] = new Vector4(1f, 0f, 0f, -1f);
                }
            }

            int triangle = 0;
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    int a = y * (columns + 1) + x;
                    int b = a + 1;
                    int c = a + columns + 1;
                    int d = c + 1;
                    triangles[triangle++] = a;
                    triangles[triangle++] = b;
                    triangles[triangle++] = c;
                    triangles[triangle++] = b;
                    triangles[triangle++] = d;
                    triangles[triangle++] = c;
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
