using System.Collections.Generic;
using System.IO;
using Castaway.Crafting;
using Castaway.Enemies;
using Castaway.Player;
using Castaway.Raft;
using Castaway.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Castaway.EditorTools
{
    public static partial class ProjectAutoBuilder
    {
        private static PrefabLibrary CreateGameplayPrefabs(
            Dictionary<string, GameObject> kit,
            Dictionary<string, ItemData> items,
            GameDatabase database,
            Dictionary<string, Material> materials)
        {
            PrefabLibrary library = new PrefabLibrary();

            library.RaftFloor = CreateDeckTilePrefab(materials["deck_wood"], materials["wood_dark"], materials["rope"]);
            library.RaftHull = null;
            library.Sail = null;
            library.MastSail = CreateMastSailPrefab(materials);

            library.Wall = CreateWallPrefab(materials);
            library.Campfire = CreateCampfirePrefab(kit, items, materials);
            library.Workbench = CreateWorkbenchPrefab(kit, materials);
            library.Chest = CreateChestPrefab(kit, materials);
            library.Net = CreateNetPrefab(items, materials);
            library.Helm = CreateHelmPrefab(materials);
            library.Player = CreatePlayerPrefab(kit, items, database, materials);
            library.Enemy = CreateEnemyPrefab(kit, materials);

            library.Palms.Clear();
            for (int i = 1; i <= 3; i++)
            {
                // The kit palm has a short, very thick trunk and a 7 m wide
                // crown that reads as a bush from the isometric camera. Build
                // a properly proportioned palm from tapered trunk segments
                // and drooping fronds instead.
                GameObject palmBase = CreateProceduralPalmBase(materials, i);
                GameObject palm = CreatePalmResourcePrefab(palmBase, items, i);
                Object.DestroyImmediate(palmBase);
                library.Palms.Add(palm);
            }
            library.PalmTree = library.Palms[0];
            library.PineTree = library.Palms[1];

            library.Rocks.Clear();
            for (int i = 1; i <= 4; i++)
            {
                GameObject rock = CreateRockResourcePrefab(kit["rock" + i], items, i);
                library.Rocks.Add(rock);
            }
            library.Rock = library.Rocks[0];
            library.Ore = CreateOreResourcePrefab(kit["rock5"], items, materials["ore_glow"]);
            library.Crate = CreateLootCratePrefab(kit["chest"], items);
            library.Barrel = CreateBarrelDebrisPrefab(kit["barrel"]);
            library.Plank = CreatePlankDebrisPrefab(materials["deck_wood"]);

            library.Cannon = kit["cannon"];
            library.Bucket = kit["bucket"];
            library.Anchor = kit["anchor"];
            library.ChestProp = kit["chest"];

            library.Cliffs.Clear();
            library.Cliffs.Add(kit["cliff1"]);
            library.Cliffs.Add(kit["cliff2"]);
            library.Cliffs.Add(kit["cliff3"]);
            library.Cliffs.Add(kit["cliff4"]);

            library.IslandDecor.Clear();
            library.IslandDecor.Add(kit["barrel"]);
            library.IslandDecor.Add(kit["bucket"]);
            library.IslandDecor.Add(kit["anchor"]);
            library.IslandDecor.Add(kit["cannon"]);
            library.IslandDecor.Add(kit["bones"]);
            library.IslandDecor.Add(kit["skulls"]);
            library.IslandDecor.Add(kit["bottle1"]);
            library.IslandDecor.Add(kit["bottle2"]);
            library.IslandDecor.Add(kit["fish1"]);
            library.IslandDecor.Add(kit["fish2"]);
            library.IslandDecor.Add(kit["chest"]);
            library.Wreck = kit["ship_small"];
            library.Dock = kit["dock_broken"];
            library.IslandDecor.Add(kit["dock_pole"]);
            library.IslandDecor.Add(kit["barrel"]);

            library.Island = CreateIslandPrefab(library, materials);
            return library;
        }

        private static GameObject CreateMastSailPrefab(Dictionary<string, Material> materials)
        {
            GameObject root = new GameObject("Mast and Sail");
            AddPart(root.transform, "Mast", PrimitiveType.Cylinder,
                new Vector3(0f, 2.2f, 0f), Quaternion.identity,
                new Vector3(0.15f, 2.2f, 0.15f), materials["deck_wood"]);
            AddPart(root.transform, "Yard", PrimitiveType.Cylinder,
                new Vector3(0f, 3.9f, 0f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.08f, 2.05f, 0.08f), materials["wood_dark"]);

            GameObject sail = new GameObject("Sail");
            sail.transform.SetParent(root.transform, false);
            sail.transform.localPosition = new Vector3(0f, 1.25f, 0.3f);
            MeshFilter filter = sail.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateClothMesh("Crafted Sail Mesh", 3.9f, 2.6f, 12, 10);
            MeshRenderer renderer = sail.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials["sail"];
            renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            renderer.receiveShadows = false;

            root.AddComponent<MastSailInstaller>();
            string path = PrefabsDir + "/Structures/MastSail.prefab";
            SavePrefab(root, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreatePlayerPrefab(
            Dictionary<string, GameObject> kit,
            Dictionary<string, ItemData> items,
            GameDatabase database,
            Dictionary<string, Material> materials)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(kit["henry"]);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            player.transform.rotation = Quaternion.identity;

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.radius = 0.3f;
            controller.height = 1.8f;
            controller.skinWidth = 0.04f;
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;

            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerInteraction>();
            player.AddComponent<PlayerCombat>();
            player.AddComponent<PlayerAnimation>();
            InventorySystem inventory = player.AddComponent<InventorySystem>();
            Wire(inventory, "starterItems", new List<InventorySystem.StarterItem>
            {
                new InventorySystem.StarterItem { item = items["wood"], amount = 8 },
                new InventorySystem.StarterItem { item = items["stone"], amount = 5 },
                new InventorySystem.StarterItem { item = items["fiber"], amount = 5 },
                new InventorySystem.StarterItem { item = items["wooden_pickaxe"], amount = 1, hotbarSlot = 0 },
                new InventorySystem.StarterItem { item = items["wooden_axe"], amount = 1, hotbarSlot = 1 },
                new InventorySystem.StarterItem { item = items["torch"], amount = 1, hotbarSlot = 2 }
            });
            GameObject torchGlow = new GameObject("Torch Light");
            torchGlow.transform.SetParent(player.transform, false);
            torchGlow.transform.localPosition = new Vector3(0f, 1.4f, 0.35f);
            Light torchLight = torchGlow.AddComponent<Light>();
            torchLight.type = LightType.Point;
            torchLight.color = new Color(1f, 0.72f, 0.38f);
            torchLight.range = 9f;
            torchLight.intensity = 2.2f;
            torchLight.shadows = LightShadows.None;
            TorchLight torch = player.AddComponent<TorchLight>();
            Wire(torch, "torchLight", torchLight);
            CraftingSystem crafting = player.AddComponent<CraftingSystem>();
            Wire(crafting, "database", database);

            GameObject shadow = CreateSoftShadowBlob(player.transform, materials["soft_shadow"]);
            shadow.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadow.transform.localScale = new Vector3(1.15f, 1f, 1.15f);

            SavePrefab(player, PrefabsDir + "/Player/Player.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Player/Player.prefab");
        }

        private static GameObject CreateEnemyPrefab(Dictionary<string, GameObject> kit, Dictionary<string, Material> materials)
        {
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(kit["barbarossa"]);
            enemy.name = "Shadow Enemy";
            enemy.transform.position = Vector3.zero;
            enemy.transform.rotation = Quaternion.identity;

            CapsuleCollider collider = enemy.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.radius = 0.34f;
            collider.height = 1.9f;

            enemy.AddComponent<EnemyAnimation>();
            HealthComponent health = enemy.AddComponent<HealthComponent>();
            health.Initialize(40f);
            enemy.AddComponent<EnemyAI>();
            GameObject shadow = CreateSoftShadowBlob(enemy.transform, materials["soft_shadow"]);
            shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shadow.transform.localScale = new Vector3(1.2f, 1f, 1.2f);

            SavePrefab(enemy, PrefabsDir + "/Enemies/ShadowEnemy.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Enemies/ShadowEnemy.prefab");
        }

        private static GameObject CreatePalmResourcePrefab(GameObject source, Dictionary<string, ItemData> items, int variant)
        {
            GameObject palm = (GameObject)Object.Instantiate(source);
            palm.name = "Palm " + variant;
            palm.transform.position = Vector3.zero;
            palm.transform.rotation = Quaternion.identity;

            ResourceNode node = palm.AddComponent<ResourceNode>();
            Wire(node, "kind", ResourceKind.Tree);
            Wire(node, "requiredTool", ToolType.Axe);
            Wire(node, "maxHealth", 30f);
            Wire(node, "drops", new List<ResourceDrop>
            {
                new ResourceDrop { item = items["wood"], minAmount = 2, maxAmount = 4, chance = 1f },
                new ResourceDrop { item = items["fiber"], minAmount = 1, maxAmount = 2, chance = 0.65f }
            });

            string path = PrefabsDir + "/Resources/Palm" + variant + ".prefab";
            SavePrefab(palm, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>
        /// Builds a palm with a slender, gently curved trunk and long drooping
        /// fronds. The kit palm model is far too broad for an 18 m island.
        /// </summary>
        private static GameObject CreateProceduralPalmBase(Dictionary<string, Material> materials, int variant)
        {
            float height = 6.2f + variant * 0.55f;
            float lean = (variant - 2) * 0.028f;
            int trunkSegments = 9;
            Material bark = materials["palm_bark"];
            Material leaf = materials["palm_leaf"];

            GameObject root = new GameObject("Procedural Palm " + variant);
            Transform trunkRoot = new GameObject("Trunk").transform;
            trunkRoot.SetParent(root.transform, false);

            for (int i = 0; i < trunkSegments; i++)
            {
                float t = (i + 0.5f) / trunkSegments;
                float radius = Mathf.Lerp(0.3f, 0.16f, t);
                GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                segment.name = "Trunk Segment";
                segment.transform.SetParent(trunkRoot, false);
                segment.transform.localPosition = new Vector3(
                    lean * t * t * height, t * height, lean * 0.65f * t * t * height);
                segment.transform.localRotation = Quaternion.Euler(lean * 22f * t, 0f, -lean * 16f * t);
                segment.transform.localScale = new Vector3(
                    radius, height / trunkSegments * 0.52f + 0.035f, radius);
                Object.DestroyImmediate(segment.GetComponent<Collider>());
                MeshRenderer segmentRenderer = segment.GetComponent<MeshRenderer>();
                segmentRenderer.sharedMaterial = bark;
                segmentRenderer.shadowCastingMode = ShadowCastingMode.On;
                segmentRenderer.receiveShadows = true;
            }

            Vector3 crown = new Vector3(lean * height, height, lean * 0.65f * height);
            int frondCount = 8 + variant;
            Mesh frondMesh = CreatePalmFrondMesh("Palm Frond", 3.3f + variant * 0.25f, 0.62f, 9);
            string meshDirectory = "Assets/Meshes";
            Directory.CreateDirectory(meshDirectory);
            string meshPath = meshDirectory + "/PalmFrond" + variant + ".asset";
            DeleteIfExists(meshPath);
            AssetDatabase.CreateAsset(frondMesh, meshPath);
            frondMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            for (int i = 0; i < frondCount; i++)
            {
                GameObject frond = new GameObject("Frond");
                frond.transform.SetParent(root.transform, false);
                frond.transform.localPosition = crown;
                frond.transform.localRotation = Quaternion.Euler(0f, i * 360f / frondCount + variant * 11f, 0f);
                MeshFilter filter = frond.AddComponent<MeshFilter>();
                filter.sharedMesh = frondMesh;
                MeshRenderer renderer = frond.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = leaf;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f * Mathf.Deg2Rad;
                GameObject coconut = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                coconut.name = "Coconut";
                coconut.transform.SetParent(root.transform, false);
                coconut.transform.localPosition = crown + new Vector3(
                    Mathf.Cos(angle) * 0.2f, -0.16f, Mathf.Sin(angle) * 0.2f);
                coconut.transform.localScale = Vector3.one * 0.27f;
                Object.DestroyImmediate(coconut.GetComponent<Collider>());
                coconut.GetComponent<MeshRenderer>().sharedMaterial = bark;
            }

            return root;
        }

        private static Mesh CreatePalmFrondMesh(string name, float length, float width, int segments)
        {
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float halfWidth = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.78f)) * width * (1f - t * 0.18f);
                float arch = Mathf.Sin(t * Mathf.PI) * length * 0.07f;
                float droop = t * t * length * 0.42f;
                vertices[i * 2] = new Vector3(-halfWidth, arch - droop, t * length);
                vertices[i * 2 + 1] = new Vector3(halfWidth, arch - droop, t * length);
                uvs[i * 2] = new Vector2(0f, t);
                uvs[i * 2 + 1] = new Vector2(1f, t);
            }
            int triangle = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i * 2;
                triangles[triangle++] = a;
                triangles[triangle++] = a + 2;
                triangles[triangle++] = a + 1;
                triangles[triangle++] = a + 1;
                triangles[triangle++] = a + 2;
                triangles[triangle++] = a + 3;
            }
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject CreateRockResourcePrefab(GameObject source, Dictionary<string, ItemData> items, int variant)
        {
            GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(source);
            rock.name = "Rock " + variant;
            rock.transform.position = Vector3.zero;
            rock.transform.rotation = Quaternion.identity;

            ResourceNode node = rock.AddComponent<ResourceNode>();
            Wire(node, "kind", ResourceKind.Rock);
            Wire(node, "requiredTool", ToolType.Pickaxe);
            Wire(node, "maxHealth", 40f);
            Wire(node, "drops", new List<ResourceDrop>
            {
                new ResourceDrop { item = items["stone"], minAmount = 2, maxAmount = 3, chance = 1f },
                new ResourceDrop { item = items["scrap"], minAmount = 1, maxAmount = 1, chance = 0.22f }
            });

            string path = PrefabsDir + "/Resources/Rock" + variant + ".prefab";
            SavePrefab(rock, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateOreResourcePrefab(GameObject source, Dictionary<string, ItemData> items, Material oreMaterial)
        {
            GameObject ore = (GameObject)PrefabUtility.InstantiatePrefab(source);
            ore.name = "Ore Rock";
            ore.transform.position = Vector3.zero;
            ore.transform.rotation = Quaternion.identity;
            Renderer[] renderers = ore.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = oreMaterial;
            }

            ResourceNode node = ore.AddComponent<ResourceNode>();
            Wire(node, "kind", ResourceKind.Ore);
            Wire(node, "requiredTool", ToolType.Pickaxe);
            Wire(node, "maxHealth", 55f);
            Wire(node, "drops", new List<ResourceDrop>
            {
                new ResourceDrop { item = items["stone"], minAmount = 1, maxAmount = 2, chance = 1f },
                new ResourceDrop { item = items["scrap"], minAmount = 1, maxAmount = 2, chance = 0.8f }
            });

            string path = PrefabsDir + "/Resources/OreRock.prefab";
            SavePrefab(ore, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateLootCratePrefab(GameObject source, Dictionary<string, ItemData> items)
        {
            GameObject crate = (GameObject)PrefabUtility.InstantiatePrefab(source);
            crate.name = "Loot Crate";
            crate.transform.position = Vector3.zero;
            crate.transform.rotation = Quaternion.identity;

            LootCrate loot = crate.AddComponent<LootCrate>();
            Wire(loot, "loot", new List<ResourceDrop>
            {
                new ResourceDrop { item = items["cloth"], minAmount = 1, maxAmount = 3, chance = 1f },
                new ResourceDrop { item = items["scrap"], minAmount = 1, maxAmount = 2, chance = 0.8f },
                new ResourceDrop { item = items["raw_fish"], minAmount = 1, maxAmount = 2, chance = 0.5f },
                new ResourceDrop { item = items["rope"], minAmount = 1, maxAmount = 1, chance = 0.45f }
            });

            string path = PrefabsDir + "/Resources/LootCrate.prefab";
            SavePrefab(crate, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateBarrelDebrisPrefab(GameObject source)
        {
            GameObject barrel = (GameObject)PrefabUtility.InstantiatePrefab(source);
            barrel.name = "Debris Barrel";
            barrel.transform.position = Vector3.zero;
            barrel.transform.rotation = Quaternion.identity;
            barrel.AddComponent<FloatingDebris>();

            string path = PrefabsDir + "/World/DebrisBarrel.prefab";
            SavePrefab(barrel, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreatePlankDebrisPrefab(Material wood)
        {
            GameObject plank = new GameObject("Debris Plank");
            GameObject board = AddPart(plank.transform, "Board", PrimitiveType.Cube, Vector3.zero, Quaternion.identity, new Vector3(1.65f, 0.12f, 0.42f), wood);
            board.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            GameObject splinter = AddPart(plank.transform, "Splinter", PrimitiveType.Cube, new Vector3(0.55f, 0.08f, 0.12f), Quaternion.Euler(0f, 18f, 0f), new Vector3(0.5f, 0.1f, 0.16f), wood);
            splinter.transform.localPosition = new Vector3(0.7f, 0.02f, 0.18f);
            BoxCollider collider = plank.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(1.7f, 0.16f, 0.48f);
            plank.AddComponent<FloatingDebris>();

            string path = PrefabsDir + "/World/DebrisPlank.prefab";
            SavePrefab(plank, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateDeckTilePrefab(Material wood, Material darkWood, Material rope)
        {
            GameObject tile = new GameObject("Raft Section");
            for (int i = 0; i < 5; i++)
            {
                float x = -0.8f + i * 0.4f;
                Material material = i % 2 == 0 ? wood : darkWood;
                AddPart(tile.transform, "Plank " + i, PrimitiveType.Cube,
                    new Vector3(x, -0.05f, 0f), Quaternion.identity,
                    new Vector3(0.37f, 0.1f, 1.94f), material);
            }
            AddPart(tile.transform, "Beam Front", PrimitiveType.Cube,
                new Vector3(0f, -0.16f, 0.72f), Quaternion.identity,
                new Vector3(1.92f, 0.14f, 0.18f), darkWood);
            AddPart(tile.transform, "Beam Back", PrimitiveType.Cube,
                new Vector3(0f, -0.16f, -0.72f), Quaternion.identity,
                new Vector3(1.92f, 0.14f, 0.18f), darkWood);
            AddPart(tile.transform, "Rope Left", PrimitiveType.Cube,
                new Vector3(-0.91f, 0.012f, 0f), Quaternion.identity,
                new Vector3(0.05f, 0.025f, 1.9f), rope);
            AddPart(tile.transform, "Rope Right", PrimitiveType.Cube,
                new Vector3(0.91f, 0.012f, 0f), Quaternion.identity,
                new Vector3(0.05f, 0.025f, 1.9f), rope);
            AddPart(tile.transform, "Rope Front", PrimitiveType.Cube,
                new Vector3(0f, 0.014f, 0.91f), Quaternion.identity,
                new Vector3(1.9f, 0.025f, 0.05f), rope);
            AddPart(tile.transform, "Rope Back", PrimitiveType.Cube,
                new Vector3(0f, 0.014f, -0.91f), Quaternion.identity,
                new Vector3(1.9f, 0.025f, 0.05f), rope);

            BoxCollider collider = tile.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, -0.05f, 0f);
            collider.size = new Vector3(2f, 0.1f, 2f);

            string path = PrefabsDir + "/Structures/RaftSection.prefab";
            SavePrefab(tile, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateWallPrefab(Dictionary<string, Material> materials)
        {
            GameObject wall = new GameObject("Wall");
            Material wood = materials["deck_wood"];
            Material dark = materials["wood_dark"];
            Material rope = materials["rope"];
            AddPart(wall.transform, "Post Left", PrimitiveType.Cube, new Vector3(-0.9f, 0.5f, 0f), Quaternion.identity, new Vector3(0.14f, 1f, 0.14f), dark);
            AddPart(wall.transform, "Post Right", PrimitiveType.Cube, new Vector3(0.9f, 0.5f, 0f), Quaternion.identity, new Vector3(0.14f, 1f, 0.14f), dark);
            AddPart(wall.transform, "Rail Top", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0f), Quaternion.identity, new Vector3(1.9f, 0.12f, 0.1f), wood);
            AddPart(wall.transform, "Rail Mid", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), Quaternion.identity, new Vector3(1.9f, 0.1f, 0.08f), wood);
            AddPart(wall.transform, "Lashing Left", PrimitiveType.Cube, new Vector3(-0.9f, 0.72f, 0f), Quaternion.identity, new Vector3(0.2f, 0.05f, 0.18f), rope);
            AddPart(wall.transform, "Lashing Right", PrimitiveType.Cube, new Vector3(0.9f, 0.72f, 0f), Quaternion.identity, new Vector3(0.2f, 0.05f, 0.18f), rope);

            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.5f, 0f);
            collider.size = new Vector3(2f, 1f, 0.2f);
            HealthComponent health = wall.AddComponent<HealthComponent>();
            health.Initialize(150f);
            wall.AddComponent<RaftStructure>();

            SavePrefab(wall, PrefabsDir + "/Structures/Wall.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Wall.prefab");
        }

        private static GameObject CreateCampfirePrefab(
            Dictionary<string, GameObject> kit,
            Dictionary<string, ItemData> items,
            Dictionary<string, Material> materials)
        {
            GameObject campfire = new GameObject("Campfire");
            Material wood = materials["deck_wood"];
            Material dark = materials["wood_dark"];

            for (int i = 0; i < 9; i++)
            {
                float angle = i / 9f * Mathf.PI * 2f;
                GameObject stone = (GameObject)PrefabUtility.InstantiatePrefab(kit["rock1"]);
                stone.name = "Stone " + i;
                stone.transform.SetParent(campfire.transform, false);
                stone.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.58f, 0.04f, Mathf.Sin(angle) * 0.58f);
                stone.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                stone.transform.localScale = Vector3.one * 0.22f;
                Collider[] colliders = stone.GetComponentsInChildren<Collider>();
                for (int c = 0; c < colliders.Length; c++)
                {
                    Object.DestroyImmediate(colliders[c]);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                GameObject log = AddPart(campfire.transform, "Log " + i, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.13f, 0f), Quaternion.Euler(90f, i * 45f, 0f),
                    new Vector3(0.14f, 0.44f, 0.14f), wood);
                log.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            }
            AddPart(campfire.transform, "Embers", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), Quaternion.identity, new Vector3(0.5f, 0.02f, 0.5f), dark);

            Texture2D flameTexture = EnsureFlameTexture();
            Material flameMaterial = CreateParticleMaterial("flame_particles", flameTexture, new Color(1f, 0.95f, 0.85f));
            Material smokeMaterial = CreateParticleMaterial("smoke_particles", flameTexture, new Color(0.55f, 0.55f, 0.55f));

            GameObject flameObject = new GameObject("Flame");
            flameObject.transform.SetParent(campfire.transform, false);
            flameObject.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            ParticleSystem flame = flameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule flameMain = flame.main;
            flameMain.loop = true;
            flameMain.playOnAwake = true;
            flameMain.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.15f);
            flameMain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            flameMain.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.72f);
            flameMain.startColor = new ParticleSystem.MinMaxGradient(new Color(2.2f, 1.2f, 0.35f, 1f), new Color(1.4f, 0.35f, 0.05f, 0.7f));
            flameMain.maxParticles = 90;
            flameMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule flameEmission = flame.emission;
            flameEmission.rateOverTime = 26f;
            ParticleSystem.ShapeModule flameShape = flame.shape;
            flameShape.shapeType = ParticleSystemShapeType.Cone;
            flameShape.angle = 13f;
            flameShape.radius = 0.18f;
            ParticleSystem.ColorOverLifetimeModule flameColor = flame.colorOverLifetime;
            flameColor.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.55f), new GradientColorKey(new Color(0.5f, 0.1f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            flameColor.color = gradient;
            ParticleSystem.SizeOverLifetimeModule flameSize = flame.sizeOverLifetime;
            flameSize.enabled = true;
            flameSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 0.05f));
            ParticleSystemRenderer flameRenderer = flameObject.GetComponent<ParticleSystemRenderer>();
            flameRenderer.sharedMaterial = flameMaterial;
            flameRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flameRenderer.receiveShadows = false;

            GameObject smokeObject = new GameObject("Smoke");
            smokeObject.transform.SetParent(campfire.transform, false);
            smokeObject.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            ParticleSystem smoke = smokeObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule smokeMain = smoke.main;
            smokeMain.loop = true;
            smokeMain.playOnAwake = true;
            smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            smokeMain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.5f);
            smokeMain.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            smokeMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.45f, 0.48f, 0.4f), new Color(0.22f, 0.22f, 0.25f, 0.18f));
            smokeMain.maxParticles = 40;
            smokeMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule smokeEmission = smoke.emission;
            smokeEmission.rateOverTime = 6f;
            ParticleSystem.ShapeModule smokeShape = smoke.shape;
            smokeShape.shapeType = ParticleSystemShapeType.Cone;
            smokeShape.angle = 8f;
            smokeShape.radius = 0.12f;
            ParticleSystemRenderer smokeRenderer = smokeObject.GetComponent<ParticleSystemRenderer>();
            smokeRenderer.sharedMaterial = smokeMaterial;
            smokeRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            smokeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            smokeRenderer.receiveShadows = false;

            GameObject lightObject = new GameObject("Fire Light");
            lightObject.transform.SetParent(campfire.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            Light fireLight = lightObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.55f, 0.2f);
            fireLight.range = 7f;
            fireLight.intensity = 2f;
            fireLight.shadows = LightShadows.None;

            Campfire fire = campfire.AddComponent<Campfire>();
            Wire(fire, "fireLight", fireLight);
            Wire(fire, "flameParticles", flame);
            Wire(fire, "fuelItem", items["wood"]);
            HealthComponent health = campfire.AddComponent<HealthComponent>();
            health.Initialize(100f);
            campfire.AddComponent<RaftStructure>();
            BoxCollider collider = campfire.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.4f, 0f);
            collider.size = new Vector3(1.25f, 0.8f, 1.25f);

            SavePrefab(campfire, PrefabsDir + "/Structures/Campfire.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Campfire.prefab");
        }

        private static GameObject CreateWorkbenchPrefab(Dictionary<string, GameObject> kit, Dictionary<string, Material> materials)
        {
            GameObject bench = new GameObject("Workbench");
            Material wood = materials["deck_wood"];
            Material dark = materials["wood_dark"];
            AddPart(bench.transform, "Top 1", PrimitiveType.Cube, new Vector3(0f, 0.86f, -0.2f), Quaternion.identity, new Vector3(1.8f, 0.1f, 0.36f), wood);
            AddPart(bench.transform, "Top 2", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.2f), Quaternion.identity, new Vector3(1.8f, 0.1f, 0.36f), wood);
            AddPart(bench.transform, "Leg FL", PrimitiveType.Cube, new Vector3(-0.78f, 0.42f, -0.32f), Quaternion.identity, new Vector3(0.12f, 0.82f, 0.12f), dark);
            AddPart(bench.transform, "Leg FR", PrimitiveType.Cube, new Vector3(0.78f, 0.42f, -0.32f), Quaternion.identity, new Vector3(0.12f, 0.82f, 0.12f), dark);
            AddPart(bench.transform, "Leg BL", PrimitiveType.Cube, new Vector3(-0.78f, 0.42f, 0.32f), Quaternion.identity, new Vector3(0.12f, 0.82f, 0.12f), dark);
            AddPart(bench.transform, "Leg BR", PrimitiveType.Cube, new Vector3(0.78f, 0.42f, 0.32f), Quaternion.identity, new Vector3(0.12f, 0.82f, 0.12f), dark);
            AddPart(bench.transform, "Shelf", PrimitiveType.Cube, new Vector3(0f, 0.2f, 0f), Quaternion.identity, new Vector3(1.6f, 0.08f, 0.7f), wood);

            GameObject axe = (GameObject)PrefabUtility.InstantiatePrefab(kit["axe"]);
            axe.transform.SetParent(bench.transform, false);
            axe.transform.localPosition = new Vector3(-0.35f, 0.94f, 0.05f);
            axe.transform.localRotation = Quaternion.Euler(0f, 25f, 90f);
            axe.transform.localScale = Vector3.one * 0.8f;

            GameObject cutlass = (GameObject)PrefabUtility.InstantiatePrefab(kit["cutlass"]);
            cutlass.transform.SetParent(bench.transform, false);
            cutlass.transform.localPosition = new Vector3(0.42f, 0.93f, 0.02f);
            cutlass.transform.localRotation = Quaternion.Euler(0f, -20f, 90f);
            cutlass.transform.localScale = Vector3.one * 0.8f;

            BoxCollider collider = bench.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.45f, 0f);
            collider.size = new Vector3(1.9f, 0.95f, 0.9f);
            HealthComponent health = bench.AddComponent<HealthComponent>();
            health.Initialize(120f);
            bench.AddComponent<RaftStructure>();
            bench.AddComponent<CraftingStationObject>();

            SavePrefab(bench, PrefabsDir + "/Structures/Workbench.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Workbench.prefab");
        }

        private static GameObject CreateChestPrefab(Dictionary<string, GameObject> kit, Dictionary<string, Material> materials)
        {
            GameObject chest = (GameObject)PrefabUtility.InstantiatePrefab(kit["chest"]);
            chest.name = "Chest";
            chest.transform.position = Vector3.zero;
            chest.transform.rotation = Quaternion.identity;

            HealthComponent health = chest.AddComponent<HealthComponent>();
            health.Initialize(100f);
            chest.AddComponent<RaftStructure>();
            chest.AddComponent<StorageChest>();
            GameObject shadow = CreateSoftShadowBlob(chest.transform, materials["soft_shadow"]);
            shadow.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            shadow.transform.localScale = new Vector3(1.3f, 1f, 1.1f);

            SavePrefab(chest, PrefabsDir + "/Structures/Chest.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Chest.prefab");
        }

        private static GameObject CreateNetPrefab(Dictionary<string, ItemData> items, Dictionary<string, Material> materials)
        {
            GameObject net = new GameObject("Net");
            Material wood = materials["deck_wood"];
            Material rope = materials["rope"];
            AddPart(net.transform, "Pole Left", PrimitiveType.Cylinder, new Vector3(-0.95f, 0.7f, 0f), Quaternion.identity, new Vector3(0.12f, 0.7f, 0.12f), wood);
            AddPart(net.transform, "Pole Right", PrimitiveType.Cylinder, new Vector3(0.95f, 0.7f, 0f), Quaternion.identity, new Vector3(0.12f, 0.7f, 0.12f), wood);
            AddPart(net.transform, "Pole Top", PrimitiveType.Cylinder, new Vector3(0f, 1.35f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.09f, 0.95f, 0.09f), wood);

            for (int i = 0; i < 7; i++)
            {
                float x = -0.78f + i * 0.26f;
                AddPart(net.transform, "Net V " + i, PrimitiveType.Cube, new Vector3(x, 0.7f, 0f), Quaternion.identity, new Vector3(0.025f, 1.3f, 0.025f), rope);
            }
            for (int i = 0; i < 5; i++)
            {
                float y = 0.16f + i * 0.27f;
                AddPart(net.transform, "Net H " + i, PrimitiveType.Cube, new Vector3(0f, y, 0f), Quaternion.identity, new Vector3(1.75f, 0.025f, 0.025f), rope);
            }

            BoxCollider collider = net.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.7f, 0f);
            collider.size = new Vector3(1.9f, 1.45f, 0.22f);
            HealthComponent health = net.AddComponent<HealthComponent>();
            health.Initialize(80f);
            net.AddComponent<RaftStructure>();
            AutoNet autoNet = net.AddComponent<AutoNet>();
            Wire(autoNet, "catchableItems", new List<ItemData>
            {
                items["scrap"], items["wood"], items["cloth"], items["fiber"]
            });

            SavePrefab(net, PrefabsDir + "/Structures/Net.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Net.prefab");
        }

        private static GameObject CreateHelmPrefab(Dictionary<string, Material> materials)
        {
            GameObject helm = new GameObject("Helm");
            Material wood = materials["deck_wood"];
            Material dark = materials["wood_dark"];
            Material rope = materials["rope"];

            AddPart(helm.transform, "Post", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), Quaternion.identity, new Vector3(0.13f, 0.55f, 0.13f), dark);
            AddPart(helm.transform, "Brace", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), Quaternion.identity, new Vector3(0.6f, 0.12f, 0.5f), wood);
            AddPart(helm.transform, "Hub", PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.16f, 0.07f, 0.16f), dark);

            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                float radians = angle * Mathf.Deg2Rad;
                GameObject rim = AddPart(helm.transform, "Rim " + i, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(radians) * 0.45f, 1.15f + Mathf.Sin(radians) * 0.45f, 0f),
                    Quaternion.Euler(0f, 0f, angle + 90f),
                    new Vector3(0.2f, 0.08f, 0.08f), wood);
                rim.transform.localPosition = new Vector3(Mathf.Cos(radians) * 0.45f, 1.15f + Mathf.Sin(radians) * 0.45f, 0f);
            }
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                float radians = angle * Mathf.Deg2Rad;
                GameObject spoke = AddPart(helm.transform, "Spoke " + i, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(radians) * 0.22f, 1.15f + Mathf.Sin(radians) * 0.22f, 0f),
                    Quaternion.Euler(0f, 0f, angle),
                    new Vector3(0.44f, 0.035f, 0.035f), wood);
                spoke.transform.localPosition = new Vector3(Mathf.Cos(radians) * 0.22f, 1.15f + Mathf.Sin(radians) * 0.22f, 0f);
                AddPart(helm.transform, "Handle " + i, PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(radians) * 0.52f, 1.15f + Mathf.Sin(radians) * 0.52f, 0f),
                    Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(0.055f, 0.08f, 0.055f), dark);
            }
            AddPart(helm.transform, "Rope Wrap", PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), Quaternion.identity, new Vector3(0.17f, 0.05f, 0.17f), rope);

            BoxCollider collider = helm.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.75f, 0f);
            collider.size = new Vector3(1.15f, 1.5f, 0.35f);
            HealthComponent health = helm.AddComponent<HealthComponent>();
            health.Initialize(150f);
            helm.AddComponent<RaftStructure>();
            helm.AddComponent<HelmInteractable>();

            SavePrefab(helm, PrefabsDir + "/Structures/Helm.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Structures/Helm.prefab");
        }

        private static GameObject CreateIslandPrefab(PrefabLibrary library, Dictionary<string, Material> materials)
        {
            GameObject island = new GameObject("Island");
            island.AddComponent<MeshFilter>();
            MeshRenderer renderer = island.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials["terrain"];
            island.AddComponent<MeshCollider>();
            ProceduralIsland procedural = island.AddComponent<ProceduralIsland>();
            Wire(procedural, "terrainMaterial", materials["terrain"]);
            Wire(procedural, "palmPrefabs", library.Palms);
            Wire(procedural, "palmCount", 12);
            Wire(procedural, "rockPrefabs", library.Rocks);
            Wire(procedural, "rockCount", 10);
            Wire(procedural, "cliffPrefabs", library.Cliffs);
            Wire(procedural, "cliffCount", 9);
            Wire(procedural, "dockPrefab", library.Dock);
            Wire(procedural, "decorPrefabs", library.IslandDecor);
            Wire(procedural, "decorCount", 12);
            Wire(procedural, "wreckPrefab", library.Wreck);
            Wire(procedural, "cratePrefab", library.Crate);

            SavePrefab(island, PrefabsDir + "/World/Island.prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/World/Island.prefab");
        }

        private static GameObject AddPart(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            return part;
        }

        private static GameObject CreateSoftShadowBlob(Transform parent, Material material)
        {
            GameObject blob = new GameObject("Soft Shadow");
            blob.transform.SetParent(parent, false);
            MeshFilter filter = blob.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateBlobMesh();
            MeshRenderer renderer = blob.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return blob;
        }

        private static Mesh CreateBlobMesh()
        {
            const int segments = 24;
            Vector3[] vertices = new Vector3[segments + 1];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float radius = 0.5f + Mathf.PerlinNoise(Mathf.Cos(angle) * 2f + 5f, Mathf.Sin(angle) * 2f + 5f) * 0.12f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                uvs[i + 1] = new Vector2(Mathf.Cos(angle) * 0.5f + 0.5f, Mathf.Sin(angle) * 0.5f + 0.5f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % segments + 1;
            }
            Mesh mesh = new Mesh { name = "Soft Shadow Blob" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D EnsureFlameTexture()
        {
            string path = "Assets/Textures/fx/flame.png";
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * 2f - 1f;
                    float v = (float)y / size * 2f - 1f;
                    float distance = Mathf.Sqrt(u * u + v * v);
                    float noise = Mathf.PerlinNoise(u * 4.1f + 9.7f, v * 4.1f + 3.1f);
                    float alpha = Mathf.Clamp01(1f - distance) * (0.7f + noise * 0.3f);
                    alpha = Mathf.Pow(alpha, 1.4f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material CreateParticleMaterial(string name, Texture2D texture, Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            Material material = new Material(shader);
            material.name = name;
            material.mainTexture = texture;
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            material.renderQueue = 3000;
            string path = MaterialsDir + "/" + name + ".mat";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
