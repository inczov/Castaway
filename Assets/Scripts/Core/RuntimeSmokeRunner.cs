using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Castaway.Crafting;
using Castaway.Enemies;
using Castaway.Player;
using Castaway.Raft;
using Castaway.UI;
using Castaway.World;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Castaway.Core
{
    /// <summary>
    /// Boots the automated play-mode smoke test when the editor is started in
    /// batch mode with the "-castawaySmoke" argument. Living in the runtime
    /// assembly means it survives the domain reload that entering play mode
    /// performs.
    /// </summary>
    public static class RuntimeSmokeBootstrap
    {
        public const string CommandLineFlag = "-castawaySmoke";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Application.isBatchMode)
            {
                return;
            }
            string[] args = Environment.GetCommandLineArgs();
            bool requested = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == CommandLineFlag)
                {
                    requested = true;
                    break;
                }
            }
            if (!requested)
            {
                return;
            }

            GameObject runner = new GameObject("Runtime Smoke Runner");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<RuntimeSmokeRunner>();
        }
    }

    /// <summary>
    /// Runs the game for a few seconds, verifies the core systems and terminates
    /// the editor process with exit code 0 (pass) or 1 (fail). Writes the verdict
    /// to castaway_smoke_result.txt in the project root.
    /// </summary>
    public class RuntimeSmokeRunner : MonoBehaviour
    {
        private const float PlaySeconds = 8f;

        private readonly List<string> errors = new List<string>();

        private string ResultPath
        {
            get
            {
                DirectoryInfo projectRoot = Directory.GetParent(Application.dataPath);
                return Path.Combine(projectRoot != null ? projectRoot.FullName : Application.dataPath, "castaway_smoke_result.txt");
            }
        }

        private void Awake()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(3f);
            CaptureScreenshot();
            yield return new WaitForSeconds(PlaySeconds - 3f);
            VerifyScene();
            Complete();
        }

        private void CaptureScreenshot()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogWarning("[SMOKE] No main camera for screenshot.");
                return;
            }

            PlayerController player = PlayerController.Instance;
            Debug.Log("[SMOKE] diagnostic t=" + Time.time.ToString("F1")
                + " player=" + (player != null ? player.transform.position.ToString("F2") : "null")
                + " aboard=" + (player != null && player.IsAboardRaft)
                + " camera=" + camera.transform.position.ToString("F2")
                + " forward=" + camera.transform.forward.ToString("F2")
                + " islands=" + UnityEngine.Object.FindObjectsByType<ProceduralIsland>(FindObjectsSortMode.None).Length
                + " enemies=" + UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).Length
                + " raftSpeed=" + (RaftController.Instance != null ? RaftController.Instance.CurrentSpeed.ToString("F2") : "n/a")
                + " moverHeld=" + (WorldMover.Instance != null && WorldMover.Instance.IsHeld)
                + " cameraCount=" + UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length
                + " lightCount=" + UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length);

            Castaway.Crafting.InventorySystem smokeInventory = UnityEngine.Object.FindFirstObjectByType<Castaway.Crafting.InventorySystem>();
            if (smokeInventory != null)
            {
                string hotbar = string.Empty;
                for (int i = 0; i < Castaway.Crafting.InventorySystem.HotbarSize; i++)
                {
                    Castaway.Crafting.ItemStack slot = smokeInventory.GetHotbarSlot(i);
                    hotbar += (slot != null && !slot.IsEmpty && slot.item != null ? slot.item.itemId : "empty") + ",";
                }
                Debug.Log("[SMOKE] hotbar=" + hotbar);
            }

            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                Debug.Log("[SMOKE] r=" + renderer.name
                    + " p=" + renderer.transform.position.ToString("F1")
                    + " s=" + renderer.transform.localScale.ToString("F2")
                    + " mat=" + (renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "none"));
            }

            ProceduralIsland diagnosticIsland = UnityEngine.Object.FindFirstObjectByType<ProceduralIsland>();
            if (diagnosticIsland != null)
            {
                Mesh islandMesh = diagnosticIsland.GetComponent<MeshFilter>().sharedMesh;
                Color[] colors = islandMesh.colors;
                Vector3[] vertices = islandMesh.vertices;
                int middle = Mathf.Min(colors.Length - 1, colors.Length / 2);
                int inner = Mathf.Min(colors.Length - 1, 400);
                int ring24 = Mathf.Min(colors.Length - 1, 1 + 24 * 80);
                int ring28 = Mathf.Min(colors.Length - 1, 1 + 28 * 80);
                Debug.Log("[SMOKE] island colors center=" + colors[0]
                    + " inner=" + colors[inner] + " edgeish=" + colors[middle]
                    + " ring24=" + colors[ring24] + " ring28=" + colors[ring28]
                    + " yCenter=" + vertices[0].y.ToString("F2")
                    + " yInner=" + vertices[inner].y.ToString("F2")
                    + " y24=" + vertices[ring24].y.ToString("F2")
                    + " y28=" + vertices[ring28].y.ToString("F2"));
                Material terrainMaterial = diagnosticIsland.GetComponent<MeshRenderer>().sharedMaterial;
                if (terrainMaterial != null)
                {
                    Debug.Log("[SMOKE] terrain sand=" + terrainMaterial.GetColor("_SandTint")
                        + " grass=" + terrainMaterial.GetColor("_GrassTint")
                        + " wet=" + terrainMaterial.GetFloat("_Wetness"));
                }
            }

            const int width = 1280;
            const int height = 720;
            RenderTexture renderTexture = new RenderTexture(width, height, 24);
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(ScreenshotPath, texture.EncodeToPNG());

            camera.targetTexture = null;
            RenderTexture.active = previous;
            Destroy(renderTexture);
            Destroy(texture);
        }

        private string ScreenshotPath
        {
            get
            {
                DirectoryInfo projectRoot = Directory.GetParent(Application.dataPath);
                return Path.Combine(projectRoot != null ? projectRoot.FullName : Application.dataPath, "castaway_screenshot.png");
            }
        }

        private void VerifyScene()
        {
            Check(PlayerController.Instance != null, "PlayerController did not initialise");
            Check(PlayerStats.Instance != null, "PlayerStats did not initialise");
            Check(RaftController.Instance != null, "RaftController did not initialise");
            Check(WorldMover.Instance != null, "WorldMover did not initialise");
            Check(DayNightCycle.Instance != null, "DayNightCycle did not initialise");
            Check(IslandSpawner.Instance != null, "IslandSpawner did not initialise");
            Check(UIManager.Instance != null, "UIManager did not initialise");

            RaftGridSystem grid = UnityEngine.Object.FindFirstObjectByType<RaftGridSystem>();
            Check(grid != null, "RaftGridSystem is missing");
            if (grid != null)
            {
                Check(grid.CellCount >= 9, "Starting raft grid has fewer than 9 cells: " + grid.CellCount);
                Check(grid.GetAllStructures().Count >= 1, "Starting helm was not placed");
            }

            InventorySystem inventory = UnityEngine.Object.FindFirstObjectByType<InventorySystem>();
            Check(inventory != null, "InventorySystem is missing");
            if (inventory != null)
            {
                bool hasStarter = false;
                for (int i = 0; i < inventory.InventorySlots.Count; i++)
                {
                    if (inventory.InventorySlots[i] != null && !inventory.InventorySlots[i].IsEmpty)
                    {
                        hasStarter = true;
                    }
                }
                Check(hasStarter, "Starter items were not granted");
            }

            Check(UnityEngine.Object.FindFirstObjectByType<EnemySpawner>() != null, "EnemySpawner is missing");
            IsometricCamera camera = UnityEngine.Object.FindFirstObjectByType<IsometricCamera>();
            Check(camera != null && camera.Target != null, "Isometric camera has no target");
            Check(UnityEngine.Object.FindFirstObjectByType<Light>() != null, "No scene lighting was created");
        }

        private void Check(bool condition, string message)
        {
            if (!condition)
            {
                errors.Add("[SMOKE] " + message);
            }
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errors.Add(condition);
            }
        }

        private void Complete()
        {
            Application.logMessageReceived -= HandleLog;
            bool passed = errors.Count == 0;
            string summary = (passed ? "PASS" : "FAIL") + Environment.NewLine
                + "play time: " + PlaySeconds + "s" + Environment.NewLine
                + string.Join(Environment.NewLine, errors);
            try
            {
                File.WriteAllText(ResultPath, summary);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SMOKE] Could not write result file: " + exception.Message);
            }

            if (passed)
            {
                Debug.Log("[SMOKE] PASS - MainScene ran without errors and all systems initialised.");
            }
            else
            {
                for (int i = 0; i < errors.Count; i++)
                {
                    Debug.LogError("[SMOKE] FAIL - " + errors[i]);
                }
            }

#if UNITY_EDITOR
            EditorApplication.Exit(passed ? 0 : 1);
#else
            Application.Quit(passed ? 0 : 1);
#endif
        }
    }
}
