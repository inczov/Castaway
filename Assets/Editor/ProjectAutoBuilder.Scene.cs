using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Castaway.Core;
using Castaway.Crafting;
using Castaway.Enemies;
using Castaway.Player;
using Castaway.Raft;
using Castaway.UI;
using Castaway.World;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Castaway.EditorTools
{
    public static partial class ProjectAutoBuilder
    {
        private static readonly Color PanelColor = new Color(0.06f, 0.08f, 0.11f, 0.94f);
        private static readonly Color SlotColor = new Color(0.13f, 0.16f, 0.21f, 0.95f);
        private static readonly Color TextColor = new Color(0.9f, 0.93f, 0.95f, 1f);
        private static readonly Color AccentColor = new Color(0.95f, 0.72f, 0.3f, 1f);
        private static readonly Color HealthColor = new Color(0.85f, 0.25f, 0.25f, 1f);
        private static readonly Color HungerColor = new Color(0.9f, 0.55f, 0.2f, 1f);
        private static readonly Color StaminaColor = new Color(0.3f, 0.8f, 0.45f, 1f);

        private static void BuildScene(
            GameDatabase database,
            PrefabLibrary prefabs,
            Dictionary<string, BuildingData> buildings,
            Dictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureEnvironment(materials);
            Light sun = CreateSun();
            RenderSettings.sun = sun;

            GameObject managers = new GameObject("--- Managers ---");
            GameManager gameManager = managers.AddComponent<GameManager>();
            managers.AddComponent<ObjectPooler>();
            managers.AddComponent<WorldMover>();
            DayNightCycle dayNight = managers.AddComponent<DayNightCycle>();
            IslandSpawner islandSpawner = managers.AddComponent<IslandSpawner>();
            EnemySpawner enemySpawner = managers.AddComponent<EnemySpawner>();
            OceanDebrisSpawner debrisSpawner = managers.AddComponent<OceanDebrisSpawner>();

            Wire(dayNight, "sun", sun);
            Wire(islandSpawner, "islandPrefab", prefabs.Island);
            Wire(enemySpawner, "enemyPrefab", prefabs.Enemy);
            Wire(debrisSpawner, "debrisPrefabs", new List<GameObject> { prefabs.Barrel, prefabs.Plank });

            GameObject raft = CreateRaft(prefabs, buildings, materials, out RaftGridSystem grid, out BuildingSystem buildingSystem, out Transform respawnPoint);
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Player);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 0.22f, -1.5f);
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            WorldMover worldMover = managers.GetComponent<WorldMover>();
            Wire(worldMover, "raft", raft.transform);
            Wire(worldMover, "player", player.transform);
            GameObject oceanObject = GameObject.Find("Ocean");
            if (oceanObject != null)
            {
                Wire(worldMover, "ocean", oceanObject.transform);
            }
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            InventorySystem inventory = player.GetComponent<InventorySystem>();
            CraftingSystem crafting = player.GetComponent<CraftingSystem>();

            IsometricCamera isometricCamera = CreateCamera(player.transform, materials);
            Camera sceneCamera = isometricCamera.GetComponent<Camera>();
            CreatePostProcessing(managers.transform, sceneCamera);
            Wire(buildingSystem, "isometricCamera", isometricCamera);
            Wire(buildingSystem, "inventory", inventory);
            Wire(buildingSystem, "raftGrid", grid);
            List<BuildingData> buildable = new List<BuildingData>();
            foreach (KeyValuePair<string, BuildingData> pair in buildings)
            {
                if (pair.Value.showInBuildMenu)
                {
                    buildable.Add(pair.Value);
                }
            }
            Wire(buildingSystem, "availableBuildings", buildable);
            Wire(buildingSystem, "ghostValidMaterial", materials["ghost_valid"]);
            Wire(buildingSystem, "ghostInvalidMaterial", materials["ghost_invalid"]);

            Wire(gameManager, "playerStats", playerStats);
            Wire(gameManager, "inventory", inventory);
            Wire(gameManager, "raftGrid", grid);
            Wire(gameManager, "dayNightCycle", dayNight);
            Wire(gameManager, "database", database);
            Wire(gameManager, "respawnPoint", respawnPoint);

            GameObject canvasObject = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            UIManager uiManager = canvasObject.AddComponent<UIManager>();

            CreateUserInterface(canvasObject.transform, uiManager, playerStats, dayNight, inventory, crafting, buildingSystem, gameManager);

            GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(managers.transform, false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void ConfigureEnvironment(Dictionary<string, Material> materials)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.76f, 0.84f);
            RenderSettings.fogDensity = 0.0038f;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.8f;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            Material skybox = CreateSkyboxMaterial();
            if (skybox != null)
            {
                RenderSettings.skybox = skybox;
            }

            GameObject water = new GameObject("Ocean");
            water.transform.position = new Vector3(0f, -0.55f, 0f);
            water.AddComponent<MeshFilter>();
            MeshRenderer waterRenderer = water.AddComponent<MeshRenderer>();
            waterRenderer.sharedMaterial = materials["ocean"];
            waterRenderer.shadowCastingMode = ShadowCastingMode.Off;
            waterRenderer.receiveShadows = false;
            water.AddComponent<WaterSurface>();

            // Sandy seabed under the shallow, translucent water. It is a child
            // of the ocean so it follows the raft automatically.
            GameObject seabed = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seabed.name = "Seabed";
            seabed.transform.SetParent(water.transform, false);
            seabed.transform.localPosition = new Vector3(0f, -5.5f, 0f);
            seabed.transform.localScale = new Vector3(420f, 0.5f, 420f);
            UnityEngine.Object.DestroyImmediate(seabed.GetComponent<Collider>());
            MeshRenderer seabedRenderer = seabed.GetComponent<MeshRenderer>();
            seabedRenderer.sharedMaterial = materials["sand"];
            seabedRenderer.shadowCastingMode = ShadowCastingMode.Off;
            seabedRenderer.receiveShadows = false;

            GameObject probeObject = new GameObject("Reflection Probe");
            probeObject.transform.position = Vector3.zero;
            ReflectionProbe probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.EveryFrame;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 512;
            probe.hdr = true;
            probe.center = new Vector3(0f, 10f, 0f);
            probe.size = new Vector3(220f, 90f, 220f);
            probe.nearClipPlane = 0.3f;
            probe.farClipPlane = 1200f;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~0;
            probe.intensity = 1.15f;
            probe.importance = 1;
            probe.boxProjection = false;

            GameObject gulls = new GameObject("Seagulls");
            gulls.AddComponent<SeagullFlock>();
        }

        private static Material CreateSkyboxMaterial()
        {
            Shader shader = Shader.Find("Castaway/Sky");
            if (shader == null)
            {
                return CreateFallbackSkyboxMaterial();
            }

            ConfigureSkyHdr("Assets/Textures/Sky/day.hdr");
            ConfigureSkyHdr("Assets/Textures/Sky/sunset.hdr");
            ConfigureSkyHdr("Assets/Textures/Sky/night.hdr");

            Texture2D day = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/day.hdr");
            Texture2D sunset = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/sunset.hdr");
            Texture2D night = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Sky/night.hdr");
            if (day == null)
            {
                return CreateFallbackSkyboxMaterial();
            }

            Material skybox = new Material(shader);
            skybox.name = "skybox";
            skybox.SetTexture("_TexDay", day);
            skybox.SetTexture("_TexSunset", sunset != null ? sunset : day);
            skybox.SetTexture("_TexNight", night != null ? night : day);
            skybox.SetFloat("_Sunset", 0f);
            skybox.SetFloat("_Night", 0f);
            skybox.SetFloat("_Exposure", 1f);
            skybox.SetFloat("_Rotation", 0.18f);
            skybox.SetColor("_Tint", Color.white);

            string path = MaterialsDir + "/skybox.mat";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(skybox, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Material CreateFallbackSkyboxMaterial()
        {
            Shader shader = Shader.Find("Skybox/Procedural");
            if (shader == null)
            {
                return null;
            }
            Material skybox = new Material(shader);
            skybox.name = "skybox";
            skybox.SetColor("_SkyTint", new Color(0.55f, 0.72f, 0.9f));
            skybox.SetColor("_GroundColor", new Color(0.38f, 0.42f, 0.4f));
            skybox.SetFloat("_AtmosphereThickness", 1.1f);
            skybox.SetFloat("_Exposure", 1.15f);
            skybox.SetFloat("_SunSize", 0.04f);

            string path = MaterialsDir + "/skybox.mat";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(skybox, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void ConfigureSkyHdr(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }
            bool changed = false;
            if (importer.textureShape != TextureImporterShape.Texture2D)
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                changed = true;
            }
            if (importer.wrapModeU != TextureWrapMode.Repeat)
            {
                importer.wrapModeU = TextureWrapMode.Repeat;
                changed = true;
            }
            if (importer.wrapModeV != TextureWrapMode.Clamp)
            {
                importer.wrapModeV = TextureWrapMode.Clamp;
                changed = true;
            }
            if (!importer.mipmapEnabled)
            {
                importer.mipmapEnabled = true;
                changed = true;
            }
            if (importer.maxTextureSize < 2048)
            {
                importer.maxTextureSize = 2048;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Trilinear)
            {
                importer.filterMode = FilterMode.Trilinear;
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static Light CreateSun()
        {
            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.8f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.98f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            return sun;
        }

        private static IsometricCamera CreateCamera(Transform target, Dictionary<string, Material> materials)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.62f, 0.76f, 0.84f);
            camera.fieldOfView = 75f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 1600f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0f, 1.6f, -1.5f);
            IsometricCamera isometric = cameraObject.AddComponent<IsometricCamera>();
            Wire(isometric, "yaw", 42f);
            Wire(isometric, "pitch", -2f);
            Wire(isometric, "lookSensitivity", 0.13f);
            Wire(isometric, "focusHeight", 1.62f);
            Wire(isometric, "oceanBob", 0.08f);
            Wire(isometric, "sway", 0.03f);
            isometric.SetTarget(target);

            GameObject view = new GameObject("First Person View");
            view.transform.SetParent(cameraObject.transform, false);
            FirstPersonHands hands = view.AddComponent<FirstPersonHands>();
            Wire(hands, "skinMaterial", materials["skin"]);
            Wire(hands, "woodMaterial", materials["deck_wood"]);
            Wire(hands, "metalMaterial", materials["metal"]);
            Wire(hands, "flameMaterial", materials["ember"]);
            return isometric;
        }

        private static void CreatePostProcessing(Transform parent, Camera camera)
        {
            try
            {
                Type volumeType = FindType("UnityEngine.Rendering.Volume");
                Type profileType = FindType("UnityEngine.Rendering.VolumeProfile");
                if (volumeType == null || profileType == null)
                {
                    return;
                }

                GameObject volumeObject = new GameObject("Global Volume");
                volumeObject.transform.SetParent(parent, false);
                Component volume = volumeObject.AddComponent(volumeType);

                string profilePath = DataDir + "/PostProcessingProfile.asset";
                DeleteIfExists(profilePath);
                ScriptableObject profile = ScriptableObject.CreateInstance(profileType);
                AssetDatabase.CreateAsset(profile, profilePath);

                AddVolumeComponent(profile, profileType, "UnityEngine.Rendering.Universal.Bloom",
                    new Dictionary<string, object> { { "threshold", 1.05f }, { "intensity", 0.45f }, { "scatter", 0.7f } });
                AddVolumeComponent(profile, profileType, "UnityEngine.Rendering.Universal.Vignette",
                    new Dictionary<string, object> { { "intensity", 0.3f }, { "smoothness", 0.48f } });
                AddVolumeComponent(profile, profileType, "UnityEngine.Rendering.Universal.ColorAdjustments",
                    new Dictionary<string, object> { { "contrast", 17f }, { "saturation", 9f }, { "postExposure", 0f } });
                AddVolumeComponent(profile, profileType, "UnityEngine.Rendering.Universal.SplitToning",
                    new Dictionary<string, object>
                    {
                        { "shadows", new Color(0.72f, 0.82f, 0.95f) },
                        { "highlights", new Color(1f, 0.94f, 0.82f) },
                        { "balance", 0f }
                    });
                AddVolumeComponent(profile, profileType, "UnityEngine.Rendering.Universal.Tonemapping",
                    new Dictionary<string, object> { { "mode", "ACES" } });

                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                SetProfile(volume, profile);
                EnableCameraPostProcessing(camera);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Castaway builder: post-processing setup skipped - " + exception.Message);
            }
        }

        private static void AddVolumeComponent(ScriptableObject profile, Type profileType, string componentTypeName, Dictionary<string, object> values)
        {
            Type componentType = FindType(componentTypeName);
            if (componentType == null)
            {
                return;
            }
            MethodInfo add = profileType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(method => method.Name == "Add"
                    && method.IsGenericMethodDefinition
                    && method.GetParameters().Length == 1
                    && method.GetParameters()[0].ParameterType == typeof(bool));
            if (add == null)
            {
                return;
            }

            object component = add.MakeGenericMethod(componentType).Invoke(profile, new object[] { false });
            UnityEngine.Object componentObject = component as UnityEngine.Object;
            if (componentObject != null)
            {
                AssetDatabase.AddObjectToAsset(componentObject, profile);
            }

            foreach (KeyValuePair<string, object> pair in values)
            {
                FieldInfo field = componentType.GetField(pair.Key);
                if (field == null)
                {
                    continue;
                }
                object parameter = field.GetValue(component);
                PropertyInfo valueProperty = parameter != null ? parameter.GetType().GetProperty("value") : null;
                if (valueProperty == null || !valueProperty.CanWrite)
                {
                    continue;
                }

                object converted = pair.Value;
                if (valueProperty.PropertyType.IsEnum && converted is string)
                {
                    converted = Enum.Parse(valueProperty.PropertyType, (string)converted);
                }
                else if (valueProperty.PropertyType == typeof(float) && converted is int)
                {
                    converted = (float)(int)converted;
                }
                valueProperty.SetValue(parameter, converted);
            }
        }

        private static void SetProfile(Component volume, ScriptableObject profile)
        {
            FieldInfo backingField = volume.GetType().GetField("m_Profile", BindingFlags.Instance | BindingFlags.NonPublic);
            if (backingField != null)
            {
                backingField.SetValue(volume, profile);
                EditorUtility.SetDirty(volume);
                return;
            }
            PropertyInfo property = volume.GetType().GetProperty("profile");
            if (property != null && property.CanWrite)
            {
                property.SetValue(volume, profile);
                EditorUtility.SetDirty(volume);
            }
        }

        private static void EnableCameraPostProcessing(Camera camera)
        {
            Type cameraDataType = FindType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            if (cameraDataType == null || camera == null)
            {
                return;
            }
            Component data = camera.GetComponent(cameraDataType);
            if (data == null)
            {
                data = camera.gameObject.AddComponent(cameraDataType);
            }
            PropertyInfo renderPostProcessing = cameraDataType.GetProperty("renderPostProcessing");
            if (renderPostProcessing != null && renderPostProcessing.CanWrite)
            {
                renderPostProcessing.SetValue(data, true);
            }
            EditorUtility.SetDirty(data);
        }

        private static void CreateUserInterface(
            Transform canvas,
            UIManager uiManager,
            PlayerStats playerStats,
            DayNightCycle dayNight,
            InventorySystem inventory,
            CraftingSystem crafting,
            BuildingSystem buildingSystem,
            GameManager gameManager)
        {
            GameObject slotPrefab = CreateSlotPrefab();
            GameObject recipeEntryPrefab = CreateRecipeEntryPrefab();
            GameObject buildEntryPrefab = CreateBuildEntryPrefab();

            RectTransform hudRoot = CreateUiObject("HUD", canvas);
            Stretch(hudRoot);
            HUDController hud = hudRoot.gameObject.AddComponent<HUDController>();
            Wire(hud, "playerStats", playerStats);
            Wire(hud, "dayNight", dayNight);

            RectTransform vitals = CreateUiObject("Vitals", hudRoot);
            SetRect(vitals, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(320f, 130f));
            AddImage(vitals, uiPanelSprite, PanelColor, false, Image.Type.Sliced);

            Text healthLabel;
            Image healthFill = CreateBar(vitals, "Health", 0, HealthColor, out healthLabel);
            Text hungerLabel;
            Image hungerFill = CreateBar(vitals, "Hunger", 1, HungerColor, out hungerLabel);
            Text staminaLabel;
            Image staminaFill = CreateBar(vitals, "Stamina", 2, StaminaColor, out staminaLabel);
            Wire(hud, "healthFill", healthFill);
            Wire(hud, "hungerFill", hungerFill);
            Wire(hud, "staminaFill", staminaFill);
            Wire(hud, "healthText", healthLabel);
            Wire(hud, "hungerText", hungerLabel);
            Wire(hud, "staminaText", staminaLabel);

            Text voyageReadout = CreateText(hudRoot, "Voyage", "VOYAGE 0 m", 19, TextAnchor.UpperLeft, AccentColor);
            SetRect((RectTransform)voyageReadout.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -146f), new Vector2(320f, 30f));
            VoyageHUD voyageHud = hudRoot.gameObject.AddComponent<VoyageHUD>();
            Wire(voyageHud, "readout", voyageReadout);

            Text clock = CreateText(hudRoot, "Clock", "Day 1  06:00", 26, TextAnchor.UpperRight, TextColor);
            SetRect((RectTransform)clock.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(420f, 34f));
            Text phase = CreateText(hudRoot, "Phase", "DAY", 18, TextAnchor.UpperRight, AccentColor);
            SetRect((RectTransform)phase.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -56f), new Vector2(420f, 26f));
            Wire(hud, "clockText", clock);
            Wire(hud, "phaseText", phase);

            Text notification = CreateText(hudRoot, "Notification", "", 24, TextAnchor.MiddleCenter, AccentColor);
            SetRect((RectTransform)notification.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1000f, 44f));
            CanvasGroup notificationGroup = notification.gameObject.AddComponent<CanvasGroup>();
            notificationGroup.alpha = 0f;
            notificationGroup.blocksRaycasts = false;
            Wire(hud, "notificationText", notification);
            Wire(hud, "notificationGroup", notificationGroup);

            Text prompt = CreateText(hudRoot, "Prompt", "", 22, TextAnchor.LowerCenter, TextColor);
            SetRect((RectTransform)prompt.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 138f), new Vector2(1000f, 40f));
            Wire(hud, "promptText", prompt);

            RectTransform hotbar = CreateUiObject("Hotbar", hudRoot);
            SetRect(hotbar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(5f * 84f, 84f));
            HotbarUI hotbarUI = hotbar.gameObject.AddComponent<HotbarUI>();
            Wire(hotbarUI, "inventory", inventory);
            List<SlotUI> hotbarSlots = new List<SlotUI>();
            for (int i = 0; i < 5; i++)
            {
                GameObject slotInstance = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab, hotbar);
                slotInstance.name = "Hotbar Slot " + (i + 1);
                RectTransform slotRect = (RectTransform)slotInstance.transform;
                SetRect(slotRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-168f + i * 84f, 0f), new Vector2(80f, 80f));
                SlotUI hotbarSlot = slotInstance.GetComponent<SlotUI>();
                hotbarSlot.SetSlotKind(true);
                hotbarSlots.Add(hotbarSlot);
                Text keyLabel = CreateText(hotbar, "Key " + (i + 1), (i + 1).ToString(), 15, TextAnchor.UpperLeft, new Color(0.72f, 0.78f, 0.84f));
                SetRect((RectTransform)keyLabel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-168f + i * 84f - 34f, 4f), new Vector2(24f, 22f));
            }
            Wire(hotbarUI, "slots", hotbarSlots);

            RectTransform inventoryPanel = CreateWindow(hudRoot, "Inventory Panel", new Vector2(900f, 560f));
            Text inventoryTitle = CreateText(inventoryPanel, "Title", "INVENTORY", 30, TextAnchor.UpperLeft, AccentColor);
            SetRect((RectTransform)inventoryTitle.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(500f, 40f));
            List<SlotUI> inventorySlots = CreateSlotGrid(inventoryPanel, slotPrefab, 5, 4, new Vector2(24f, -76f), "Inventory Slot");
            for (int i = 0; i < inventorySlots.Count; i++)
            {
                inventorySlots[i].SetSlotKind(false);
            }
            Text details = CreateText(inventoryPanel, "Details", "Nothing selected", 20, TextAnchor.UpperLeft, TextColor);
            SetRect((RectTransform)details.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(500f, -80f), new Vector2(370f, 260f));
            Text inventoryHint = CreateText(inventoryPanel, "Hint", "Drag to move / merge  •  Shift+click quick move  •  Right-click split stack  •  Tab closes", 17, TextAnchor.LowerLeft, new Color(0.7f, 0.74f, 0.78f));
            SetRect((RectTransform)inventoryHint.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(820f, 26f));
            InventoryUI inventoryUI = inventoryPanel.gameObject.AddComponent<InventoryUI>();
            Wire(inventoryUI, "inventory", inventory);
            Wire(inventoryUI, "slots", inventorySlots);
            Wire(inventoryUI, "detailsText", details);

            RectTransform craftingPanel = CreateWindow(hudRoot, "Crafting Panel", new Vector2(900f, 620f));
            Text craftingTitle = CreateText(craftingPanel, "Title", "CRAFTING", 30, TextAnchor.UpperLeft, AccentColor);
            SetRect((RectTransform)craftingTitle.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(500f, 40f));
            Text stationText = CreateText(craftingPanel, "Station", "Hand Crafting", 20, TextAnchor.UpperLeft, TextColor);
            SetRect((RectTransform)stationText.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -60f), new Vector2(500f, 28f));
            RectTransform craftingContent = CreateUiObject("Content", craftingPanel);
            SetRect(craftingContent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -100f), new Vector2(850f, 470f));
            VerticalLayoutGroup craftingLayout = craftingContent.gameObject.AddComponent<VerticalLayoutGroup>();
            craftingLayout.spacing = 8f;
            craftingLayout.childControlHeight = true;
            craftingLayout.childForceExpandHeight = false;
            ContentSizeFitter craftingFitter = craftingContent.gameObject.AddComponent<ContentSizeFitter>();
            craftingFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Button craftingClose = CreateButton(craftingPanel, "Close", "X", new Vector2(-20f, -20f), new Vector2(44f, 44f), TextAnchor.MiddleCenter);
            CraftingUI craftingUI = craftingPanel.gameObject.AddComponent<CraftingUI>();
            Wire(craftingUI, "crafting", crafting);
            Wire(craftingUI, "contentRoot", craftingContent);
            Wire(craftingUI, "recipeEntryPrefab", recipeEntryPrefab);
            Wire(craftingUI, "stationText", stationText);
            Wire(craftingUI, "panel", craftingPanel.gameObject);
            Wire(craftingUI, "closeButton", craftingClose);

            RectTransform buildPanel = CreateWindow(hudRoot, "Build Menu", new Vector2(380f, 640f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f));
            Text buildTitle = CreateText(buildPanel, "Title", "BUILD", 30, TextAnchor.UpperLeft, AccentColor);
            SetRect((RectTransform)buildTitle.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(300f, 40f));
            RectTransform buildContent = CreateUiObject("Content", buildPanel);
            SetRect(buildContent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -64f), new Vector2(340f, 460f));
            VerticalLayoutGroup buildLayout = buildContent.gameObject.AddComponent<VerticalLayoutGroup>();
            buildLayout.spacing = 6f;
            buildLayout.childControlHeight = true;
            buildLayout.childForceExpandHeight = false;
            ContentSizeFitter buildFitter = buildContent.gameObject.AddComponent<ContentSizeFitter>();
            buildFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Text buildDetails = CreateText(buildPanel, "Details", "", 17, TextAnchor.UpperLeft, TextColor);
            SetRect((RectTransform)buildDetails.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 56f), new Vector2(340f, 90f));
            Button buildClose = CreateButton(buildPanel, "Close", "X", new Vector2(-16f, -16f), new Vector2(40f, 40f), TextAnchor.MiddleCenter);
            BuildMenuUI buildMenuUI = buildPanel.gameObject.AddComponent<BuildMenuUI>();
            Wire(buildMenuUI, "buildingSystem", buildingSystem);
            Wire(buildMenuUI, "contentRoot", buildContent);
            Wire(buildMenuUI, "entryPrefab", buildEntryPrefab);
            Wire(buildMenuUI, "detailsText", buildDetails);
            Wire(buildMenuUI, "panel", buildPanel.gameObject);
            Wire(buildMenuUI, "closeButton", buildClose);

            RectTransform chestPanel = CreateWindow(hudRoot, "Chest Panel", new Vector2(900f, 560f));
            Text chestTitle = CreateText(chestPanel, "Title", "STORAGE CHEST", 30, TextAnchor.UpperLeft, AccentColor);
            SetRect((RectTransform)chestTitle.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(500f, 40f));
            List<SlotUI> chestSlots = CreateSlotGrid(chestPanel, slotPrefab, 5, 4, new Vector2(24f, -76f), "Chest Slot");
            for (int i = 0; i < chestSlots.Count; i++)
            {
                chestSlots[i].SetSlotKind(false, false);
            }
            Button depositButton = CreateButton(chestPanel, "Deposit", "Store Selected", new Vector2(-24f, -76f), new Vector2(180f, 40f), TextAnchor.MiddleCenter);
            Button chestClose = CreateButton(chestPanel, "Close", "X", new Vector2(-20f, -20f), new Vector2(44f, 44f), TextAnchor.MiddleCenter);
            ChestUI chestUI = chestPanel.gameObject.AddComponent<ChestUI>();
            Wire(chestUI, "slots", chestSlots);
            Wire(chestUI, "inventory", inventory);
            Wire(chestUI, "panel", chestPanel.gameObject);
            Wire(chestUI, "closeButton", chestClose);
            Wire(chestUI, "depositButton", depositButton);

            RectTransform pausePanel = CreateFullscreenOverlay(hudRoot, "Pause Panel", new Color(0.02f, 0.03f, 0.05f, 0.8f));
            Text pauseTitle = CreateText(pausePanel, "Title", "PAUSED", 48, TextAnchor.MiddleCenter, AccentColor);
            SetRect((RectTransform)pauseTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(600f, 70f));
            Vector2 center = new Vector2(0.5f, 0.5f);
            Button resumeButton = CreateButton(pausePanel, "Resume", "Resume", new Vector2(0f, 70f), new Vector2(280f, 50f), TextAnchor.MiddleCenter, center);
            Button saveButton = CreateButton(pausePanel, "Save", "Save Game", new Vector2(0f, 8f), new Vector2(280f, 50f), TextAnchor.MiddleCenter, center);
            Button loadButton = CreateButton(pausePanel, "Load", "Load Game", new Vector2(0f, -54f), new Vector2(280f, 50f), TextAnchor.MiddleCenter, center);
            Button quitButton = CreateButton(pausePanel, "Quit", "Quit", new Vector2(0f, -116f), new Vector2(280f, 50f), TextAnchor.MiddleCenter, center);
            UnityEventTools.AddPersistentListener(resumeButton.onClick, gameManager.TogglePause);
            UnityEventTools.AddPersistentListener(saveButton.onClick, gameManager.SaveGame);
            UnityEventTools.AddPersistentListener(loadButton.onClick, gameManager.LoadGame);
            UnityEventTools.AddPersistentListener(quitButton.onClick, gameManager.QuitGame);

            RectTransform deathPanel = CreateFullscreenOverlay(hudRoot, "Death Panel", new Color(0.15f, 0.02f, 0.02f, 0.85f));
            Text deathTitle = CreateText(deathPanel, "Title", "LOST TO THE FOG", 48, TextAnchor.MiddleCenter, new Color(0.95f, 0.4f, 0.35f));
            SetRect((RectTransform)deathTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(800f, 80f));
            Text deathSubtitle = CreateText(deathPanel, "Subtitle", "The raft pulls you back...", 24, TextAnchor.MiddleCenter, TextColor);
            SetRect((RectTransform)deathSubtitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(800f, 40f));

            // ------------------------------------------------------------------
            // Startup menu: Singleplayer / Online. Created last so it draws
            // over the HUD and every other panel.
            // ------------------------------------------------------------------
            RectTransform mainMenu = CreateFullscreenOverlay((RectTransform)canvas, "Main Menu", new Color(0.02f, 0.045f, 0.075f, 0.97f));
            Text menuTitle = CreateText(mainMenu, "Title", "CASTAWAY", 78, TextAnchor.MiddleCenter, AccentColor);
            SetRect((RectTransform)menuTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(1000f, 120f));
            Text menuSubtitle = CreateText(mainMenu, "Subtitle", "A RAFT SURVIVAL VOYAGE", 26, TextAnchor.MiddleCenter, new Color(0.66f, 0.75f, 0.82f));
            SetRect((RectTransform)menuSubtitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1000f, 44f));
            Vector2 menuAnchor = new Vector2(0.5f, 0.5f);
            Button singleButton = CreateButton(mainMenu, "Singleplayer", "SINGLEPLAYER", new Vector2(0f, 35f), new Vector2(380f, 66f), TextAnchor.MiddleCenter, menuAnchor);
            Button onlineButton = CreateButton(mainMenu, "Online", "ONLINE VOYAGE", new Vector2(0f, -48f), new Vector2(380f, 66f), TextAnchor.MiddleCenter, menuAnchor);
            Button languageButton = CreateButton(mainMenu, "Language", "ЯЗЫК: RU", new Vector2(0f, -124f), new Vector2(300f, 52f), TextAnchor.MiddleCenter, menuAnchor);
            Text menuHint = CreateText(mainMenu, "Hint", "WASD move  •  E interact  •  Tab inventory  •  C crafting  •  B build", 18, TextAnchor.MiddleCenter, new Color(0.62f, 0.7f, 0.76f));
            SetRect((RectTransform)menuHint.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(1100f, 40f));

            RectTransform onlinePanel = CreateFullscreenOverlay((RectTransform)canvas, "Online Panel", new Color(0.02f, 0.045f, 0.075f, 0.97f));
            Text onlineTitle = CreateText(onlinePanel, "Title", "ONLINE VOYAGE", 54, TextAnchor.MiddleCenter, AccentColor);
            SetRect((RectTransform)onlineTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1000f, 90f));
            Text onlineBody = CreateText(onlinePanel, "Body", "Online play is not available in this prototype.", 22, TextAnchor.MiddleCenter, TextColor);
            SetRect((RectTransform)onlineBody.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 180f));
            Button onlineBack = CreateButton(onlinePanel, "Back", "BACK", new Vector2(0f, -120f), new Vector2(300f, 58f), TextAnchor.MiddleCenter, menuAnchor);

            MainMenuController mainMenuController = mainMenu.gameObject.AddComponent<MainMenuController>();
            Wire(mainMenuController, "menuPanel", mainMenu.gameObject);
            Wire(mainMenuController, "onlinePanel", onlinePanel.gameObject);
            Wire(mainMenuController, "hud", hud.gameObject);
            Wire(mainMenuController, "singleplayerButton", singleButton);
            Wire(mainMenuController, "onlineButton", onlineButton);
            Wire(mainMenuController, "backButton", onlineBack);
            Wire(mainMenuController, "languageButton", languageButton);
            Wire(mainMenuController, "onlineText", onlineBody);
            Wire(mainMenuController, "menuTitleText", menuTitle);
            Wire(mainMenuController, "menuSubtitleText", menuSubtitle);
            Wire(mainMenuController, "singleLabel", singleButton.GetComponentInChildren<Text>());
            Wire(mainMenuController, "onlineLabel", onlineButton.GetComponentInChildren<Text>());
            Wire(mainMenuController, "backLabel", onlineBack.GetComponentInChildren<Text>());
            Wire(mainMenuController, "menuHintText", menuHint);
            Wire(mainMenuController, "languageLabel", languageButton.GetComponentInChildren<Text>());
            UnityEventTools.AddPersistentListener(singleButton.onClick, mainMenuController.StartSingleplayer);
            UnityEventTools.AddPersistentListener(onlineButton.onClick, mainMenuController.ShowOnline);
            UnityEventTools.AddPersistentListener(onlineBack.onClick, mainMenuController.ShowMenu);
            UnityEventTools.AddPersistentListener(languageButton.onClick, mainMenuController.ToggleLanguage);
            onlinePanel.gameObject.SetActive(false);

            Wire(uiManager, "hud", hud);
            Wire(uiManager, "inventoryPanel", inventoryPanel.gameObject);
            Wire(uiManager, "craftingPanel", craftingPanel.gameObject);
            Wire(uiManager, "buildMenuPanel", buildPanel.gameObject);
            Wire(uiManager, "chestPanel", chestPanel.gameObject);
            Wire(uiManager, "pausePanel", pausePanel.gameObject);
            Wire(uiManager, "deathPanel", deathPanel.gameObject);
            Wire(uiManager, "inventoryUI", inventoryUI);
            Wire(uiManager, "craftingUI", craftingUI);
            Wire(uiManager, "buildMenuUI", buildMenuUI);
            Wire(uiManager, "chestUI", chestUI);

            inventoryPanel.gameObject.SetActive(false);
            craftingPanel.gameObject.SetActive(false);
            buildPanel.gameObject.SetActive(false);
            chestPanel.gameObject.SetActive(false);
            pausePanel.gameObject.SetActive(false);
            deathPanel.gameObject.SetActive(false);
        }

        private static GameObject CreateSlotPrefab()
        {
            RectTransform root = CreateUiObject("Slot", null);
            root.sizeDelta = new Vector2(80f, 80f);
            Image background = AddImage(root, uiSlotSprite, SlotColor, true, Image.Type.Sliced);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            RectTransform iconRect = CreateUiObject("Icon", root);
            Stretch(iconRect, 10f, 10f, 10f, 10f);
            Image icon = AddImage(iconRect, null, Color.white, false, Image.Type.Simple);

            Text amount = CreateText(root, "Amount", "", 18, TextAnchor.LowerRight, TextColor);
            Stretch((RectTransform)amount.transform, 6f, 6f, 6f, 6f);

            RectTransform highlightRect = CreateUiObject("Highlight", root);
            Stretch(highlightRect, 0f, 0f, 0f, 0f);
            Image highlight = AddImage(highlightRect, uiSlotSprite, new Color(1f, 0.75f, 0.2f, 0.35f), false, Image.Type.Sliced);
            highlight.enabled = false;

            SlotUI slot = root.gameObject.AddComponent<SlotUI>();
            Wire(slot, "icon", icon);
            Wire(slot, "amountText", amount);
            Wire(slot, "highlight", highlight);
            Wire(slot, "button", button);

            string path = PrefabsDir + "/UI/Slot.prefab";
            SavePrefab(root.gameObject, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateRecipeEntryPrefab()
        {
            RectTransform root = CreateUiObject("Recipe Entry", null);
            root.sizeDelta = new Vector2(840f, 64f);
            AddImage(root, uiPanelSprite, new Color(0.1f, 0.12f, 0.16f, 0.95f), true, Image.Type.Sliced);
            LayoutElement layout = root.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 64f;

            Text name = CreateText(root, "Name", "Recipe", 22, TextAnchor.UpperLeft, TextColor);
            SetRect((RectTransform)name.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(500f, 28f));
            Text ingredients = CreateText(root, "Ingredients", "", 17, TextAnchor.LowerLeft, new Color(0.72f, 0.76f, 0.8f));
            SetRect((RectTransform)ingredients.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 8f), new Vector2(600f, 24f));
            Button craft = CreateButton(root, "Craft", "Craft", new Vector2(-14f, 0f), new Vector2(120f, 42f), TextAnchor.MiddleCenter);

            RecipeEntryUI entry = root.gameObject.AddComponent<RecipeEntryUI>();
            Wire(entry, "nameText", name);
            Wire(entry, "ingredientsText", ingredients);
            Wire(entry, "craftButton", craft);

            string path = PrefabsDir + "/UI/RecipeEntry.prefab";
            SavePrefab(root.gameObject, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject CreateBuildEntryPrefab()
        {
            RectTransform root = CreateUiObject("Build Entry", null);
            root.sizeDelta = new Vector2(340f, 64f);
            Image background = AddImage(root, uiPanelSprite, new Color(0.1f, 0.12f, 0.16f, 0.95f), true, Image.Type.Sliced);
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            LayoutElement layout = root.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 64f;

            RectTransform highlightRect = CreateUiObject("Highlight", root);
            Stretch(highlightRect, 0f, 0f, 0f, 0f);
            Image highlight = AddImage(highlightRect, uiPanelSprite, new Color(0.95f, 0.72f, 0.3f, 0.25f), false, Image.Type.Sliced);
            highlight.enabled = false;

            Text name = CreateText(root, "Name", "Building", 21, TextAnchor.UpperLeft, TextColor);
            SetRect((RectTransform)name.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(310f, 26f));
            Text cost = CreateText(root, "Cost", "", 16, TextAnchor.LowerLeft, AccentColor);
            SetRect((RectTransform)cost.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 8f), new Vector2(310f, 22f));

            BuildEntryUI entry = root.gameObject.AddComponent<BuildEntryUI>();
            Wire(entry, "nameText", name);
            Wire(entry, "costText", cost);
            Wire(entry, "button", button);
            Wire(entry, "highlight", highlight);

            string path = PrefabsDir + "/UI/BuildEntry.prefab";
            SavePrefab(root.gameObject, path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static List<SlotUI> CreateSlotGrid(RectTransform parent, GameObject slotPrefab, int columns, int rows, Vector2 origin, string label)
        {
            List<SlotUI> result = new List<SlotUI>();
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab, parent);
                    int index = row * columns + column;
                    instance.name = label + " " + index;
                    RectTransform rect = (RectTransform)instance.transform;
                    SetRect(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(origin.x + column * 88f, origin.y - row * 88f), new Vector2(80f, 80f));
                    result.Add(instance.GetComponent<SlotUI>());
                }
            }
            return result;
        }

        private static RectTransform CreateWindow(RectTransform parent, string name, Vector2 size)
        {
            return CreateWindow(parent, name, size, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
        }

        private static RectTransform CreateWindow(RectTransform parent, string name, Vector2 size, Vector2 anchor, Vector2 pivot, Vector2 position)
        {
            RectTransform rect = CreateUiObject(name, parent);
            SetRect(rect, anchor, anchor, pivot, position, size);
            AddImage(rect, uiPanelSprite, PanelColor, true, Image.Type.Sliced);
            return rect;
        }

        private static RectTransform CreateFullscreenOverlay(RectTransform parent, string name, Color color)
        {
            RectTransform rect = CreateUiObject(name, parent);
            Stretch(rect);
            AddImage(rect, null, color, true, Image.Type.Simple);
            return rect;
        }

        private static Image CreateBar(RectTransform parent, string name, int index, Color color, out Text label)
        {
            RectTransform background = CreateUiObject(name, parent);
            SetRect(background, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -12f - index * 36f), new Vector2(296f, 28f));
            AddImage(background, uiSlotSprite, new Color(0f, 0f, 0f, 0.55f), false, Image.Type.Sliced);

            RectTransform fillRect = CreateUiObject("Fill", background);
            Stretch(fillRect, 3f, 3f, 3f, 3f);
            Image fill = AddImage(fillRect, uiFillSprite, color, false, Image.Type.Filled);
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;

            label = CreateText(background, "Label", "", 16, TextAnchor.MiddleCenter, Color.white);
            Stretch((RectTransform)label.transform, 0f, 0f, 0f, 0f);
            return fill;
        }

        private static Button CreateButton(RectTransform parent, string name, string label, Vector2 position, Vector2 size, TextAnchor alignment, Vector2? anchor = null)
        {
            RectTransform rect = CreateUiObject(name, parent);
            Vector2 a = anchor ?? new Vector2(1f, 1f);
            SetRect(rect, a, a, a, position, size);
            Image image = AddImage(rect, uiPanelSprite, new Color(0.18f, 0.22f, 0.28f, 0.98f), true, Image.Type.Sliced);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = CreateText(rect, "Label", label, 20, alignment, TextColor);
            Stretch((RectTransform)text.transform, 4f, 4f, 4f, 4f);
            return button;
        }

        private static RectTransform CreateUiObject(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            if (parent != null)
            {
                rect.SetParent(parent, false);
            }
            return rect;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static Text CreateText(RectTransform parent, string name, string content, int size, TextAnchor alignment, Color color)
        {
            RectTransform rect = CreateUiObject(name, parent);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool raycast, Image.Type type)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            image.type = type;
            return image;
        }
    }
}
