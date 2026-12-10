using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Castaway.Crafting;
using Castaway.Enemies;
using Castaway.Player;
using Castaway.Raft;
using Castaway.UI;
using Castaway.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Castaway.EditorTools
{
    /// <summary>
    /// One-click prototype builder. Generates materials, items, recipes,
    /// buildings, prefabs and the fully wired MainScene from the Rust OBJ
    /// export. Runs automatically on first import and from the Castaway menu.
    /// </summary>
    [InitializeOnLoad]
    public static partial class ProjectAutoBuilder
    {
        private const string ModelsDir = "Assets/Models";
        private const string MaterialsDir = "Assets/Materials";
        private const string DataDir = "Assets/Data";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string ScenesDir = "Assets/Scenes";
        private const string ScenePath = ScenesDir + "/MainScene.unity";
        private const string SettingsDir = "Assets/Settings";

        private static Sprite uiPanelSprite;
        private static Sprite uiSlotSprite;
        private static Sprite uiFillSprite;
        private static Font uiFont;

        static ProjectAutoBuilder()
        {
            EditorApplication.delayCall += AutoBuildIfNeeded;
        }

        private static void AutoBuildIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoBuildIfNeeded;
                return;
            }

            string key = "Castaway.AutoBuild." + Application.dataPath.GetHashCode();
            if (EditorPrefs.GetBool(key, false))
            {
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorPrefs.SetBool(key, true);
                return;
            }
            if (BuildAll(false))
            {
                EditorPrefs.SetBool(key, true);
            }
        }

        [MenuItem("Castaway/Rebuild Prototype")]
        private static void RebuildFromMenu()
        {
            BuildAll(true);
        }

        [MenuItem("Castaway/Build Prototype (if missing)")]
        private static void BuildFromMenu()
        {
            BuildAll(false);
        }

        /// <summary>
        /// Batch-mode entry point:
        /// Unity.exe -batchmode -projectPath &lt;path&gt;
        ///   -executeMethod Castaway.EditorTools.ProjectAutoBuilder.BuildFromCommandLine
        /// </summary>
        public static void BuildFromCommandLine()
        {
            bool success = BuildAll(true);
            EditorApplication.Exit(success ? 0 : 1);
        }

        /// <summary>
        /// Opens MainScene and enters Play mode. Used to launch the prototype
        /// from the command line with a normal (non-batchmode) Editor window:
        /// -executeMethod Castaway.EditorTools.ProjectAutoBuilder.PlayGame
        /// </summary>
        public static void PlayGame()
        {
            double requestedAt = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction callback = null;
            callback = () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    return;
                }
                if (EditorApplication.timeSinceStartup - requestedAt < 2.0)
                {
                    return;
                }
                EditorApplication.update -= callback;
                if (EditorApplication.isPlaying)
                {
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath);
                EditorApplication.ExecuteMenuItem("Window/General/Game");
                EditorApplication.isPlaying = true;
            };
            EditorApplication.update += callback;
        }

        private static bool BuildAll(bool force)
        {
            try
            {
                EnsureFolders(force);
                ApplyProjectSettings();
                EnsureUrp();
                ConfigureModelImporters();

                ModelManifest manifest = LoadManifest();
                if (manifest == null || manifest.models.Count == 0)
                {
                    Debug.LogError("Castaway builder: Assets/Models/model_manifest.json is missing. Run the Rust mesh generator first.");
                    return false;
                }

                Dictionary<string, Material> materials = CreateMaterials();
                CreatePremiumMaterials(materials);
                CreateUiSprites();
                Dictionary<string, ItemData> items = CreateItems();
                Dictionary<string, RecipeData> recipes = CreateRecipes(items);
                GameDatabase database = CreateDatabase(items, recipes);
                Dictionary<string, GameObject> quaternius = BuildQuaterniusLibrary(materials);
                PrefabLibrary prefabs = CreateGameplayPrefabs(quaternius, items, database, materials);
                Dictionary<string, BuildingData> buildings = CreateBuildings(prefabs, items);
                BuildScene(database, prefabs, buildings, materials);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Castaway: prototype generated. Open Assets/Scenes/MainScene.unity and press Play.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("Castaway builder failed: " + exception);
                return false;
            }
        }

        private static void EnsureFolders(bool force)
        {
            if (force)
            {
                DeleteIfExists(DataDir);
                DeleteIfExists(PrefabsDir);
                DeleteIfExists(MaterialsDir);
                DeleteIfExists(SettingsDir);
                DeleteIfExists(ScenePath);
                DeleteIfExists(AnimationsDir);
            }

            string[] folders =
            {
                ModelsDir,
                MaterialsDir,
                DataDir,
                DataDir + "/Items",
                DataDir + "/Recipes",
                DataDir + "/Buildings",
                DataDir + "/Icons",
                DataDir + "/UI",
                PrefabsDir,
                PrefabsDir + "/Models",
                PrefabsDir + "/Structures",
                PrefabsDir + "/World",
                PrefabsDir + "/Enemies",
                PrefabsDir + "/Player",
                PrefabsDir + "/Resources",
                PrefabsDir + "/Quaternius",
                PrefabsDir + "/UI",
                AnimationsDir,
                ScenesDir,
                SettingsDir
            };
            for (int i = 0; i < folders.Length; i++)
            {
                Directory.CreateDirectory(folders[i]);
            }
            AssetDatabase.Refresh();
        }

        private static void DeleteIfExists(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null || Directory.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static void ApplyProjectSettings()
        {
            PlayerSettings.productName = "Castaway";
            PlayerSettings.companyName = "Castaway Studio";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                // Set before any asset is generated: switching color space
                // forces a project-wide texture reimport.
                PlayerSettings.colorSpace = ColorSpace.Linear;
            }
        }

        // ------------------------------------------------------------------
        // Render pipeline
        // ------------------------------------------------------------------

        private static void EnsureUrp()
        {
            Directory.CreateDirectory(SettingsDir);
            string assetPath = SettingsDir + "/CastawayURP.asset";
            RenderPipelineAsset existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(assetPath);
            if (existing != null)
            {
                AssignUrp(existing);
                return;
            }

            Type assetType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            Type rendererType = FindType("UnityEngine.Rendering.Universal.UniversalRendererData");
            if (assetType == null)
            {
                Debug.LogWarning("Castaway builder: URP runtime assembly not found, keeping the current render pipeline.");
                return;
            }

            ScriptableObject rendererData = null;
            if (rendererType != null)
            {
                rendererData = ScriptableObject.CreateInstance(rendererType);
                AssetDatabase.CreateAsset(rendererData, SettingsDir + "/CastawayURP-Renderer.asset");
            }

            MethodInfo create = assetType
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(method => method.Name == "Create" && method.GetParameters().Length <= 1);
            if (create == null)
            {
                Debug.LogWarning("Castaway builder: URP Create() not found, keeping the current render pipeline.");
                return;
            }

            object[] arguments = create.GetParameters().Length == 0
                ? Array.Empty<object>()
                : new object[] { rendererData };
            RenderPipelineAsset asset = create.Invoke(null, arguments) as RenderPipelineAsset;
            if (asset == null)
            {
                return;
            }
            AssetDatabase.CreateAsset(asset, assetPath);
            AssignUrp(asset);
        }

        private static void AssignUrp(RenderPipelineAsset asset)
        {
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            ConfigureUrpAsset(asset);
        }

        private static void ConfigureUrpAsset(RenderPipelineAsset asset)
        {
            if (asset == null)
            {
                return;
            }
            SerializedObject serialized = new SerializedObject(asset);
            SetSerializedBool(serialized, "m_RequireDepthTexture", true);
            SetSerializedBool(serialized, "m_RequireOpaqueTexture", true);
            SetSerializedBool(serialized, "m_SupportsHDR", true);
            SetSerializedBool(serialized, "m_SoftShadowsSupported", true);
            // MsaaQuality is a bit-flag enum (Disabled=1, 2x=2, 4x=4,
            // 8x=8), so enumValueIndex 1 is the 2x entry.
            SetSerializedEnumIndex(serialized, "m_MSAA", 1);
            SetSerializedFloat(serialized, "m_RenderScale", 1f);
            SetSerializedFloat(serialized, "m_ShadowDistance", 120f);
            SetSerializedInt(serialized, "m_ShadowCascadeCount", 4);

            // The ocean shader samples _CameraDepthTexture to build its shore
            // foam mask. The depth texture must be copied after opaques, or the
            // transparent ocean also lands in the texture and every pixel looks
            // like shallow water.
            SerializedProperty rendererList = serialized.FindProperty("m_RendererDataList");
            if (rendererList != null && rendererList.isArray && rendererList.arraySize > 0)
            {
                Object rendererAsset = rendererList.GetArrayElementAtIndex(0).objectReferenceValue;
                if (rendererAsset != null)
                {
                    SerializedObject rendererSerialized = new SerializedObject(rendererAsset);
                    SetSerializedEnumIndex(rendererSerialized, "m_CopyDepthMode", 0);
                    rendererSerialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rendererAsset);
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetSerializedBool(SerializedObject serialized, string name, bool value)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.propertyType == SerializedPropertyType.Boolean)
            {
                property.boolValue = value;
            }
        }

        private static void SetSerializedInt(SerializedObject serialized, string name, int value)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.propertyType == SerializedPropertyType.Integer)
            {
                property.intValue = value;
            }
        }

        private static void SetSerializedFloat(SerializedObject serialized, string name, float value)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.propertyType == SerializedPropertyType.Float)
            {
                property.floatValue = value;
            }
        }

        private static void SetSerializedEnumIndex(SerializedObject serialized, string name, int index)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null && property.propertyType == SerializedPropertyType.Enum)
            {
                property.enumValueIndex = Mathf.Clamp(index, 0, property.enumNames.Length - 1);
            }
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName);
                if (type != null)
                {
                    return type;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Model import and manifest
        // ------------------------------------------------------------------

        private static void ConfigureModelImporters()
        {
            string[] files = Directory.GetFiles(ModelsDir, "*.obj");
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }
                importer.globalScale = 1f;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationType = ModelImporterAnimationType.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        private static ModelManifest LoadManifest()
        {
            string path = ModelsDir + "/model_manifest.json";
            if (!File.Exists(path))
            {
                return null;
            }
            return JsonUtility.FromJson<ModelManifest>(File.ReadAllText(path));
        }

        private static Mesh LoadMesh(string fileName)
        {
            string path = ModelsDir + "/" + fileName;
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                Debug.LogWarning("Castaway builder: missing model " + path);
                return null;
            }
            MeshFilter filter = model.GetComponentInChildren<MeshFilter>();
            return filter != null ? filter.sharedMesh : null;
        }

        // ------------------------------------------------------------------
        // Materials
        // ------------------------------------------------------------------

        private static Dictionary<string, Material> CreateMaterials()
        {
            string[] names =
            {
                "wood", "wood_dark", "leaf", "leaf_dark", "stone", "ore", "metal",
                "cloth", "ember", "skin", "player_cloth", "hair", "shadow", "eye",
                "water", "ghost_valid", "ghost_invalid", "sand", "grass"
            };

            Dictionary<string, Texture2D> albedos = new Dictionary<string, Texture2D>();
            Dictionary<string, Texture2D> normals = new Dictionary<string, Texture2D>();
            LoadSurfaceTexture("sand", albedos, normals);
            LoadSurfaceTexture("grass", albedos, normals);
            LoadSurfaceTexture("wood", albedos, normals);
            LoadSurfaceTexture("rock", albedos, normals);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                lit = Shader.Find("Standard");
            }
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null)
            {
                unlit = lit;
            }

            Dictionary<string, Material> result = new Dictionary<string, Material>();
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                Shader shader = lit;
                if (name == "ghost_valid" || name == "ghost_invalid")
                {
                    shader = unlit;
                }
                Material material = new Material(shader);
                material.name = name;

                Texture2D albedo;
                Texture2D normal;
                GetSurfaceTextures(name, albedos, normals, out albedo, out normal);

                Color color = MaterialColor(name);
                if (albedo != null || normal != null)
                {
                    color = TexturedTint(name, color);
                }
                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", color);
                }
                else
                {
                    material.color = color;
                }
                if (material.HasProperty("_Smoothness"))
                {
                    material.SetFloat("_Smoothness", name == "water" ? 0.9f : 0.25f);
                }
                if (material.HasProperty("_Metallic"))
                {
                    material.SetFloat("_Metallic", name == "metal" || name == "ore" ? 0.7f : 0.05f);
                }

                float tiling = name == "sand" || name == "grass" ? 3f : 0.5f;
                if (albedo != null && material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", albedo);
                    material.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                }
                if (normal != null && material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                    material.EnableKeyword("_NORMALMAP");
                }

                if (name == "leaf" || name == "leaf_dark" || name == "cloth")
                {
                    material.SetFloat("_Cull", 0f);
                }
                if (name == "water" || name == "ghost_valid" || name == "ghost_invalid")
                {
                    ConfigureTransparent(material);
                }

                string path = MaterialsDir + "/" + name + ".mat";
                DeleteIfExists(path);
                AssetDatabase.CreateAsset(material, path);
                result[name] = material;
            }
            return result;
        }

        private static void LoadSurfaceTexture(string alias, Dictionary<string, Texture2D> albedos, Dictionary<string, Texture2D> normals)
        {
            string basePath = "Assets/Textures/" + alias + "/" + alias;
            Texture2D albedo = LoadTexture(basePath + "_albedo.jpg", false);
            Texture2D normal = LoadTexture(basePath + "_normal.jpg", true);
            if (albedo != null)
            {
                albedos[alias] = albedo;
            }
            if (normal != null)
            {
                normals[alias] = normal;
            }
        }

        private static Texture2D LoadTexture(string path, bool normalMap)
        {
            if (!File.Exists(path))
            {
                return null;
            }
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                TextureImporterType wanted = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != wanted)
                {
                    importer.textureType = wanted;
                    changed = true;
                }
                if (importer.anisoLevel < 4)
                {
                    importer.anisoLevel = 4;
                    changed = true;
                }
                if (importer.filterMode != FilterMode.Trilinear)
                {
                    importer.filterMode = FilterMode.Trilinear;
                    changed = true;
                }
                if (!importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = true;
                    changed = true;
                }
                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void GetSurfaceTextures(
            string materialName,
            Dictionary<string, Texture2D> albedos,
            Dictionary<string, Texture2D> normals,
            out Texture2D albedo,
            out Texture2D normal)
        {
            albedo = null;
            normal = null;
            switch (materialName)
            {
                case "wood":
                case "wood_dark":
                    albedos.TryGetValue("wood", out albedo);
                    normals.TryGetValue("wood", out normal);
                    break;
                case "stone":
                    albedos.TryGetValue("rock", out albedo);
                    normals.TryGetValue("rock", out normal);
                    break;
                case "ore":
                    normals.TryGetValue("rock", out normal);
                    break;
                case "leaf":
                case "leaf_dark":
                    albedos.TryGetValue("grass", out albedo);
                    normals.TryGetValue("grass", out normal);
                    break;
                case "sand":
                    albedos.TryGetValue("sand", out albedo);
                    normals.TryGetValue("sand", out normal);
                    break;
                case "grass":
                    albedos.TryGetValue("grass", out albedo);
                    normals.TryGetValue("grass", out normal);
                    break;
            }
        }

        private static Color TexturedTint(string name, Color fallback)
        {
            switch (name)
            {
                case "wood": return new Color(0.9f, 0.82f, 0.72f);
                case "wood_dark": return new Color(0.62f, 0.55f, 0.46f);
                case "stone": return new Color(0.88f, 0.88f, 0.9f);
                case "ore": return new Color(0.65f, 0.8f, 0.92f);
                case "leaf": return new Color(0.55f, 0.9f, 0.5f);
                case "leaf_dark": return new Color(0.42f, 0.72f, 0.4f);
                case "sand": return Color.white;
                case "grass": return Color.white;
                default: return fallback;
            }
        }

        private static void ConfigureTransparent(Material material)
        {
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
        }

        private static Color MaterialColor(string name)
        {
            switch (name)
            {
                case "wood": return new Color(0.52f, 0.34f, 0.18f);
                case "wood_dark": return new Color(0.33f, 0.21f, 0.11f);
                case "leaf": return new Color(0.20f, 0.48f, 0.23f);
                case "leaf_dark": return new Color(0.13f, 0.33f, 0.17f);
                case "stone": return new Color(0.44f, 0.44f, 0.46f);
                case "ore": return new Color(0.63f, 0.70f, 0.76f);
                case "metal": return new Color(0.55f, 0.58f, 0.62f);
                case "cloth": return new Color(0.78f, 0.70f, 0.52f);
                case "ember": return new Color(1f, 0.42f, 0.08f);
                case "skin": return new Color(0.82f, 0.63f, 0.45f);
                case "player_cloth": return new Color(0.20f, 0.36f, 0.48f);
                case "hair": return new Color(0.18f, 0.12f, 0.08f);
                case "shadow": return new Color(0.10f, 0.09f, 0.16f);
                case "eye": return new Color(0.55f, 0.95f, 1f);
                case "water": return new Color(0.08f, 0.28f, 0.36f, 0.78f);
                case "ghost_valid": return new Color(0.2f, 1f, 0.45f, 0.45f);
                case "ghost_invalid": return new Color(1f, 0.22f, 0.2f, 0.45f);
                case "sand": return new Color(0.86f, 0.8f, 0.62f);
                case "grass": return new Color(0.42f, 0.62f, 0.32f);
                default: return Color.white;
            }
        }

        // ------------------------------------------------------------------
        // Items, recipes and database
        // ------------------------------------------------------------------

        private enum Glyph
        {
            Wood, Stone, Scrap, Fiber, Cloth, Fish, CookedFish, Axe, Pickaxe, Spear, Rope, Torch
        }

        private class ItemSpec
        {
            public string Id;
            public string Name;
            public string Description;
            public ItemCategory Category;
            public ToolType Tool;
            public int MaxStack;
            public float Damage;
            public float Durability;
            public float Hunger;
            public float Health;
            public Color Color;
            public Glyph Glyph;
        }

        private static Dictionary<string, ItemData> CreateItems()
        {
            List<ItemSpec> specs = new List<ItemSpec>
            {
                new ItemSpec { Id = "wood", Name = "Wood", Description = "Driftwood and palm logs. Builds, burns and crafts.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.55f, 0.36f, 0.18f), Glyph = Glyph.Wood },
                new ItemSpec { Id = "stone", Name = "Stone", Description = "Sharp island stone.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.5f, 0.5f, 0.54f), Glyph = Glyph.Stone },
                new ItemSpec { Id = "scrap", Name = "Scrap Metal", Description = "Rusty salvage from wrecks.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.6f, 0.64f, 0.68f), Glyph = Glyph.Scrap },
                new ItemSpec { Id = "fiber", Name = "Plant Fiber", Description = "Tough island grass.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.4f, 0.62f, 0.3f), Glyph = Glyph.Fiber },
                new ItemSpec { Id = "cloth", Name = "Cloth", Description = "Woven fiber. Good for nets and sails.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.78f, 0.7f, 0.52f), Glyph = Glyph.Cloth },
                new ItemSpec { Id = "rope", Name = "Rope", Description = "Twisted fiber rope.", Category = ItemCategory.Resource, MaxStack = 99, Color = new Color(0.72f, 0.62f, 0.4f), Glyph = Glyph.Rope },
                new ItemSpec { Id = "raw_fish", Name = "Raw Fish", Description = "Cook it on a campfire.", Category = ItemCategory.Consumable, MaxStack = 20, Hunger = 12f, Color = new Color(0.45f, 0.65f, 0.78f), Glyph = Glyph.Fish },
                new ItemSpec { Id = "cooked_fish", Name = "Cooked Fish", Description = "Hot, filling and safe.", Category = ItemCategory.Consumable, MaxStack = 20, Hunger = 35f, Health = 5f, Color = new Color(0.9f, 0.6f, 0.3f), Glyph = Glyph.CookedFish },
                new ItemSpec { Id = "wooden_axe", Name = "Wooden Axe", Description = "A crude starter axe. Chops palms for wood and fiber.", Category = ItemCategory.Tool, Tool = ToolType.Axe, MaxStack = 1, Damage = 8f, Durability = 55f, Color = new Color(0.62f, 0.42f, 0.22f), Glyph = Glyph.Axe },
                new ItemSpec { Id = "wooden_pickaxe", Name = "Wooden Pickaxe", Description = "A sharpened stick that cracks stone and ore.", Category = ItemCategory.Tool, Tool = ToolType.Pickaxe, MaxStack = 1, Damage = 7f, Durability = 50f, Color = new Color(0.58f, 0.5f, 0.32f), Glyph = Glyph.Pickaxe },
                new ItemSpec { Id = "torch", Name = "Torch", Description = "A resin-soaked branch. Light for the long night.", Category = ItemCategory.Tool, MaxStack = 1, Durability = 120f, Color = new Color(0.95f, 0.62f, 0.24f), Glyph = Glyph.Torch },
                new ItemSpec { Id = "stone_axe", Name = "Stone Axe", Description = "Chops trees for wood.", Category = ItemCategory.Tool, Tool = ToolType.Axe, MaxStack = 1, Damage = 14f, Durability = 100f, Color = new Color(0.5f, 0.45f, 0.4f), Glyph = Glyph.Axe },
                new ItemSpec { Id = "stone_pickaxe", Name = "Stone Pickaxe", Description = "Breaks rocks and ore.", Category = ItemCategory.Tool, Tool = ToolType.Pickaxe, MaxStack = 1, Damage = 11f, Durability = 100f, Color = new Color(0.48f, 0.5f, 0.55f), Glyph = Glyph.Pickaxe },
                new ItemSpec { Id = "wooden_spear", Name = "Wooden Spear", Description = "Keeps the fog shadows at bay.", Category = ItemCategory.Weapon, Tool = ToolType.Spear, MaxStack = 1, Damage = 18f, Durability = 80f, Color = new Color(0.6f, 0.45f, 0.25f), Glyph = Glyph.Spear }
            };

            Dictionary<string, ItemData> result = new Dictionary<string, ItemData>();
            for (int i = 0; i < specs.Count; i++)
            {
                ItemSpec spec = specs[i];
                ItemData item = ScriptableObject.CreateInstance<ItemData>();
                item.itemId = spec.Id;
                item.displayName = spec.Name;
                item.description = spec.Description;
                item.category = spec.Category;
                item.toolType = spec.Tool;
                item.maxStack = spec.MaxStack;
                item.damage = spec.Damage;
                item.durability = spec.Durability;
                item.hungerRestore = spec.Hunger;
                item.healthRestore = spec.Health;
                item.icon = CreateItemIcon(spec.Id, spec.Color, spec.Glyph);

                string path = DataDir + "/Items/" + spec.Id + ".asset";
                DeleteIfExists(path);
                AssetDatabase.CreateAsset(item, path);
                result[spec.Id] = item;
            }
            return result;
        }

        private static Dictionary<string, RecipeData> CreateRecipes(Dictionary<string, ItemData> items)
        {
            Dictionary<string, RecipeData> result = new Dictionary<string, RecipeData>();

            RecipeData woodenAxe = CreateRecipeAsset("wooden_axe", "Wooden Axe", items["wooden_axe"], 1, CraftingStation.None);
            AddIngredient(woodenAxe, items["wood"], 3);
            AddIngredient(woodenAxe, items["fiber"], 1);
            result["wooden_axe"] = woodenAxe;

            RecipeData woodenPickaxe = CreateRecipeAsset("wooden_pickaxe", "Wooden Pickaxe", items["wooden_pickaxe"], 1, CraftingStation.None);
            AddIngredient(woodenPickaxe, items["wood"], 3);
            AddIngredient(woodenPickaxe, items["stone"], 1);
            result["wooden_pickaxe"] = woodenPickaxe;

            RecipeData torch = CreateRecipeAsset("torch", "Torch", items["torch"], 1, CraftingStation.None);
            AddIngredient(torch, items["wood"], 1);
            AddIngredient(torch, items["fiber"], 2);
            result["torch"] = torch;

            RecipeData axe = CreateRecipeAsset("stone_axe", "Stone Axe", items["stone_axe"], 1, CraftingStation.None);
            AddIngredient(axe, items["wood"], 2);
            AddIngredient(axe, items["stone"], 2);
            result["stone_axe"] = axe;

            RecipeData pickaxe = CreateRecipeAsset("stone_pickaxe", "Stone Pickaxe", items["stone_pickaxe"], 1, CraftingStation.None);
            AddIngredient(pickaxe, items["wood"], 2);
            AddIngredient(pickaxe, items["stone"], 2);
            result["stone_pickaxe"] = pickaxe;

            RecipeData spear = CreateRecipeAsset("wooden_spear", "Wooden Spear", items["wooden_spear"], 1, CraftingStation.None);
            AddIngredient(spear, items["wood"], 3);
            result["wooden_spear"] = spear;

            RecipeData rope = CreateRecipeAsset("rope", "Rope", items["rope"], 2, CraftingStation.None);
            AddIngredient(rope, items["fiber"], 3);
            result["rope"] = rope;

            RecipeData fish = CreateRecipeAsset("cooked_fish", "Cooked Fish", items["cooked_fish"], 1, CraftingStation.Campfire);
            AddIngredient(fish, items["raw_fish"], 1);
            result["cooked_fish"] = fish;

            return result;
        }

        private static RecipeData CreateRecipeAsset(string id, string displayName, ItemData output, int amount, CraftingStation station)
        {
            RecipeData recipe = ScriptableObject.CreateInstance<RecipeData>();
            recipe.recipeId = id;
            recipe.displayName = displayName;
            recipe.output = output;
            recipe.outputAmount = amount;
            recipe.requiredStation = station;
            recipe.ingredients = new List<Ingredient>();

            string path = DataDir + "/Recipes/" + id + ".asset";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(recipe, path);
            return recipe;
        }

        private static void AddIngredient(RecipeData recipe, ItemData item, int amount)
        {
            recipe.ingredients.Add(new Ingredient { item = item, amount = amount });
            EditorUtility.SetDirty(recipe);
        }

        private static GameDatabase CreateDatabase(Dictionary<string, ItemData> items, Dictionary<string, RecipeData> recipes)
        {
            GameDatabase database = ScriptableObject.CreateInstance<GameDatabase>();
            database.items = new List<ItemData>(items.Values);
            database.recipes = new List<RecipeData>(recipes.Values);

            string path = DataDir + "/GameDatabase.asset";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(database, path);
            return database;
        }

        // ------------------------------------------------------------------
        // Prefabs
        // ------------------------------------------------------------------

        [Serializable]
        private class ModelManifest
        {
            public List<ModelManifestEntry> models = new List<ModelManifestEntry>();
        }

        [Serializable]
        private class ModelManifestEntry
        {
            public string name;
            public string collider;
            public Vector3 colliderCenter;
            public Vector3 colliderSize;
            public List<ModelPartEntry> parts = new List<ModelPartEntry>();
        }

        [Serializable]
        private class ModelPartEntry
        {
            public string file;
            public string material;
        }

        private class PrefabLibrary
        {
            public GameObject RaftFloor;
            public GameObject RaftHull;
            public GameObject Wall;
            public GameObject Campfire;
            public GameObject Workbench;
            public GameObject Chest;
            public GameObject Net;
            public GameObject Helm;
            public GameObject Sail;
            public GameObject MastSail;
            public GameObject Player;
            public GameObject Enemy;
            public GameObject PalmTree;
            public GameObject PineTree;
            public GameObject Rock;
            public GameObject Ore;
            public GameObject Crate;
            public GameObject Barrel;
            public GameObject Plank;
            public GameObject Island;
            public GameObject Cannon;
            public GameObject Bucket;
            public GameObject Anchor;
            public GameObject ChestProp;
            public List<GameObject> Palms = new List<GameObject>();
            public List<GameObject> Rocks = new List<GameObject>();
            public List<GameObject> Cliffs = new List<GameObject>();
            public List<GameObject> IslandDecor = new List<GameObject>();
            public GameObject Wreck;
            public GameObject Dock;
        }

        private static Dictionary<string, GameObject> CreateModelPrefabs(ModelManifest manifest, Dictionary<string, Material> materials)
        {
            Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();
            for (int i = 0; i < manifest.models.Count; i++)
            {
                ModelManifestEntry entry = manifest.models[i];
                GameObject root = new GameObject(entry.name);

                for (int p = 0; p < entry.parts.Count; p++)
                {
                    ModelPartEntry part = entry.parts[p];
                    Mesh mesh = LoadMesh(part.file);
                    if (mesh == null)
                    {
                        continue;
                    }
                    Material material;
                    if (!materials.TryGetValue(part.material, out material))
                    {
                        material = materials["wood"];
                    }
                    GameObject child = new GameObject(Path.GetFileNameWithoutExtension(part.file));
                    child.transform.SetParent(root.transform, false);
                    MeshFilter filter = child.AddComponent<MeshFilter>();
                    filter.sharedMesh = mesh;
                    MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                }

                AddModelCollider(root, entry);
                string path = PrefabsDir + "/Models/" + entry.name + ".prefab";
                DeleteIfExists(path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                result[entry.name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return result;
        }

        private static void AddModelCollider(GameObject root, ModelManifestEntry entry)
        {
            if (entry.collider == "box")
            {
                BoxCollider box = root.AddComponent<BoxCollider>();
                box.center = entry.colliderCenter;
                box.size = entry.colliderSize;
            }
            else if (entry.collider == "capsule")
            {
                CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = entry.colliderCenter;
                capsule.radius = entry.colliderSize.x;
                capsule.height = entry.colliderSize.y;
                capsule.direction = 1;
            }
        }

        private static GameObject CloneModel(Dictionary<string, GameObject> models, string modelName, string newName)
        {
            GameObject clone = Object.Instantiate(models[modelName]);
            clone.name = newName;
            clone.transform.position = Vector3.zero;
            clone.transform.rotation = Quaternion.identity;
            return clone;
        }

        private static void SavePrefab(GameObject instance, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            DeleteIfExists(path);
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
        }

        private static Dictionary<string, BuildingData> CreateBuildings(PrefabLibrary prefabs, Dictionary<string, ItemData> items)
        {
            Dictionary<string, BuildingData> result = new Dictionary<string, BuildingData>();

            result["floor"] = CreateBuilding("floor_extension", "Raft Section", "Extend the raft with another 2x2 deck tile.",
                BuildingCategory.Structure, prefabs.RaftFloor, items["wood"], 1, 50f, true, true);
            result["wall"] = CreateBuilding("wall", "Wooden Wall", "A sturdy rail that keeps shadows out.",
                BuildingCategory.Defense, prefabs.Wall, items["wood"], 3, 150f, false, true);
            result["campfire"] = CreateBuilding("campfire", "Campfire", "Light, warmth and cooking. Slows fog shadows.",
                BuildingCategory.Utility, prefabs.Campfire, items["wood"], 5, 100f, false, true);
            result["workbench"] = CreateBuilding("workbench", "Workbench", "Unlocks advanced crafting.",
                BuildingCategory.Production, prefabs.Workbench, items["wood"], 8, 120f, false, true);
            result["chest"] = CreateBuilding("chest", "Storage Chest", "Twenty slots of storage.",
                BuildingCategory.Storage, prefabs.Chest, items["wood"], 6, 100f, false, true);
            result["net"] = CreateBuilding("net", "Auto Net", "Catches drifting debris while the raft moves.",
                BuildingCategory.Production, prefabs.Net, items["fiber"], 5, 80f, false, true);
            result["mast"] = CreateBuilding("mast_sail", "Mast & Sail", "Wind power — no more rowing. Steer and set speed at the helm.",
                BuildingCategory.Utility, prefabs.MastSail, items["cloth"], 4, 260f, false, true);
            result["helm"] = CreateBuilding("helm", "Helm", "Steers the raft.",
                BuildingCategory.Utility, prefabs.Helm, null, 0, 150f, false, false);

            return result;
        }

        private static BuildingData CreateBuilding(
            string id, string displayName, string description, BuildingCategory category,
            GameObject prefab, ItemData costItem, int costAmount, float maxHealth,
            bool isFloorExtension, bool showInMenu)
        {
            BuildingData building = ScriptableObject.CreateInstance<BuildingData>();
            building.buildingId = id;
            building.displayName = displayName;
            building.description = description;
            building.category = category;
            building.prefab = prefab;
            building.costItem = costItem;
            building.costAmount = costAmount;
            building.maxHealth = maxHealth;
            building.isFloorExtension = isFloorExtension;
            building.showInBuildMenu = showInMenu;

            string path = DataDir + "/Buildings/" + id + ".asset";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(building, path);
            return building;
        }

        // ------------------------------------------------------------------
        // Reflection wiring helper
        // ------------------------------------------------------------------

        private static void Wire(Object target, string fieldName, object value)
        {
            if (target == null)
            {
                return;
            }
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
            {
                Debug.LogWarning("Castaway builder: field '" + fieldName + "' not found on " + target.GetType().Name);
                return;
            }
            field.SetValue(target, value);
            EditorUtility.SetDirty(target);
        }

        // ------------------------------------------------------------------
        // Generated textures and icons
        // ------------------------------------------------------------------

        private static void CreateUiSprites()
        {
            uiPanelSprite = CreateRoundedSprite(DataDir + "/UI/ui_panel.png", 48, 12, new Color(1f, 1f, 1f, 1f));
            uiSlotSprite = CreateRoundedSprite(DataDir + "/UI/ui_slot.png", 40, 8, new Color(1f, 1f, 1f, 1f));
            uiFillSprite = CreateRoundedSprite(DataDir + "/UI/ui_fill.png", 16, 4, new Color(1f, 1f, 1f, 1f));
            // The built-in legacy font is guaranteed to have a UGUI font
            // material in the editor and in builds. OS dynamic fonts silently
            // rendered blank in this project's windows.
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont("Arial", 18);
            }
        }

        private static Sprite CreateRoundedSprite(string path, int size, int radius, Color color)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, x - (size - 1 - radius), 0f);
                    float dy = Mathf.Max(radius - y, y - (size - 1 - radius), 0f);
                    bool inside = dx * dx + dy * dy <= radius * radius;
                    texture.SetPixel(x, y, inside ? color : clear);
                }
            }
            texture.Apply();
            return SaveSprite(path, texture, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateItemIcon(string id, Color color, Glyph glyph)
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color background = new Color(color.r * 0.28f, color.g * 0.28f, color.b * 0.28f, 1f);
            Color border = new Color(color.r * 0.65f, color.g * 0.65f, color.b * 0.65f, 1f);
            Color foreground = new Color(
                Mathf.Clamp01(color.r + 0.25f),
                Mathf.Clamp01(color.g + 0.25f),
                Mathf.Clamp01(color.b + 0.25f),
                1f);
            Fill(texture, 0, 0, size, size, background);
            Outline(texture, 2, border);
            DrawGlyph(texture, glyph, foreground);
            texture.Apply();

            string path = DataDir + "/Icons/" + id + ".png";
            return SaveSprite(path, texture, Vector4.zero);
        }

        private static void DrawGlyph(Texture2D texture, Glyph glyph, Color color)
        {
            switch (glyph)
            {
                case Glyph.Wood:
                    Fill(texture, 12, 20, 40, 8, color);
                    Fill(texture, 16, 32, 36, 7, color);
                    Fill(texture, 12, 43, 40, 6, color);
                    break;
                case Glyph.Stone:
                    Fill(texture, 18, 18, 28, 26, color);
                    Fill(texture, 14, 26, 36, 16, color);
                    break;
                case Glyph.Scrap:
                    Fill(texture, 26, 12, 12, 40, color);
                    Fill(texture, 12, 26, 40, 12, color);
                    Fill(texture, 20, 20, 24, 24, color);
                    break;
                case Glyph.Fiber:
                    Line(texture, 18, 12, 24, 52, color, 3);
                    Line(texture, 30, 10, 32, 54, color, 3);
                    Line(texture, 44, 14, 40, 50, color, 3);
                    break;
                case Glyph.Cloth:
                    for (int i = 0; i < 4; i++)
                    {
                        Line(texture, 14, 18 + i * 10, 50, 18 + i * 10, color, 3);
                        Line(texture, 18 + i * 10, 14, 18 + i * 10, 50, color, 3);
                    }
                    break;
                case Glyph.Fish:
                    FillEllipse(texture, 32, 32, 20, 11, color);
                    Triangle(texture, 14, 32, 6, 20, 6, 44, color);
                    Fill(texture, 42, 30, 4, 4, new Color(0.05f, 0.05f, 0.08f, 1f));
                    break;
                case Glyph.CookedFish:
                    FillEllipse(texture, 32, 30, 20, 11, color);
                    Triangle(texture, 14, 30, 6, 18, 6, 42, color);
                    Line(texture, 24, 48, 28, 56, new Color(1f, 1f, 1f, 0.7f), 2);
                    Line(texture, 36, 46, 40, 54, new Color(1f, 1f, 1f, 0.7f), 2);
                    break;
                case Glyph.Axe:
                    Line(texture, 16, 14, 42, 46, color, 5);
                    Fill(texture, 34, 38, 20, 14, color);
                    Fill(texture, 44, 32, 8, 20, color);
                    break;
                case Glyph.Pickaxe:
                    Line(texture, 16, 14, 40, 46, color, 5);
                    Line(texture, 26, 46, 46, 38, color, 5);
                    Fill(texture, 22, 44, 26, 5, color);
                    break;
                case Glyph.Spear:
                    Line(texture, 14, 12, 44, 42, color, 4);
                    Triangle(texture, 44, 42, 52, 52, 34, 52, color);
                    break;
                case Glyph.Torch:
                    Line(texture, 30, 18, 30, 52, color, 6);
                    Triangle(texture, 30, 6, 20, 24, 40, 24, color);
                    break;
                case Glyph.Rope:
                    for (int i = 0; i < 3; i++)
                    {
                        Line(texture, 12, 20 + i * 10, 52, 20 + i * 10, color, 4);
                    }
                    Line(texture, 14, 16, 14, 46, color, 3);
                    Line(texture, 50, 16, 50, 46, color, 3);
                    break;
            }
        }

        private static void Fill(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int py = y; py < y + height; py++)
            {
                for (int px = x; px < x + width; px++)
                {
                    if (px >= 0 && py >= 0 && px < texture.width && py < texture.height)
                    {
                        texture.SetPixel(px, py, color);
                    }
                }
            }
        }

        private static void Outline(Texture2D texture, int thickness, Color color)
        {
            Fill(texture, 0, 0, texture.width, thickness, color);
            Fill(texture, 0, texture.height - thickness, texture.width, thickness, color);
            Fill(texture, 0, 0, thickness, texture.height, color);
            Fill(texture, texture.width - thickness, 0, thickness, texture.height, color);
        }

        private static void Line(Texture2D texture, int x0, int y0, int x1, int y1, Color color, int thickness)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int error = dx - dy;
            int x = x0;
            int y = y0;

            while (true)
            {
                Fill(texture, x - thickness / 2, y - thickness / 2, thickness, thickness, color);
                if (x == x1 && y == y1)
                {
                    break;
                }
                int doubled = error * 2;
                if (doubled > -dy)
                {
                    error -= dy;
                    x += sx;
                }
                if (doubled < dx)
                {
                    error += dx;
                    y += sy;
                }
            }
        }

        private static void FillEllipse(Texture2D texture, int cx, int cy, int rx, int ry, Color color)
        {
            for (int y = -ry; y <= ry; y++)
            {
                for (int x = -rx; x <= rx; x++)
                {
                    float normalized = (float)(x * x) / (rx * rx) + (float)(y * y) / (ry * ry);
                    if (normalized <= 1f)
                    {
                        int px = cx + x;
                        int py = cy + y;
                        if (px >= 0 && py >= 0 && px < texture.width && py < texture.height)
                        {
                            texture.SetPixel(px, py, color);
                        }
                    }
                }
            }
        }

        private static void Triangle(Texture2D texture, int x0, int y0, int x1, int y1, int x2, int y2, Color color)
        {
            int minX = Mathf.Min(x0, Mathf.Min(x1, x2));
            int maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
            int minY = Mathf.Min(y0, Mathf.Min(y1, y2));
            int maxY = Mathf.Max(y0, Mathf.Max(y1, y2));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (InsideTriangle(x, y, x0, y0, x1, y1, x2, y2))
                    {
                        if (x >= 0 && y >= 0 && x < texture.width && y < texture.height)
                        {
                            texture.SetPixel(x, y, color);
                        }
                    }
                }
            }
        }

        private static bool InsideTriangle(int px, int py, int x0, int y0, int x1, int y1, int x2, int y2)
        {
            float d1 = Sign(px, py, x0, y0, x1, y1);
            float d2 = Sign(px, py, x1, y1, x2, y2);
            float d3 = Sign(px, py, x2, y2, x0, y0);
            bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNegative && hasPositive);
        }

        private static float Sign(int px, int py, int x1, int y1, int x2, int y2)
        {
            return (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2);
        }

        private static Sprite SaveSprite(string path, Texture2D texture, Vector4 border)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
