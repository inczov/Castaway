using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Castaway.EditorTools
{
    /// <summary>
    /// Editor-only contact sheet renderer for the CC0 Quaternius pirate kit.
    /// Used to verify scale and orientation before the assets are wired into
    /// the auto-builder. Renders two PNGs and logs the measured bounds.
    /// </summary>
    public static class AssetPreview
    {
        private const string KitDir = "Assets/Vendor/Quaternius/PirateKit";
        private const string OutputDir = "Tools/Previews";

        private class Spec
        {
            public string File;
            public float TargetSize;
            public bool UseHeight;
        }

        public static void Run()
        {
            try
            {
                Directory.CreateDirectory(OutputDir);
                RenderGroup("characters_props", new[]
                {
                    new Spec { File = "Characters_Henry.fbx", TargetSize = 1.85f, UseHeight = true },
                    new Spec { File = "Characters_Anne.fbx", TargetSize = 1.85f, UseHeight = true },
                    new Spec { File = "Characters_Captain_Barbarossa.fbx", TargetSize = 1.9f, UseHeight = true },
                    new Spec { File = "Prop_Barrel.fbx", TargetSize = 1.0f, UseHeight = true },
                    new Spec { File = "Prop_Chest_Closed.fbx", TargetSize = 0.8f, UseHeight = true },
                    new Spec { File = "Prop_Bucket.fbx", TargetSize = 0.6f, UseHeight = true },
                    new Spec { File = "Prop_Cannon.fbx", TargetSize = 1.6f, UseHeight = false },
                    new Spec { File = "Prop_Anchor.fbx", TargetSize = 1.6f, UseHeight = true },
                    new Spec { File = "Prop_Skull.fbx", TargetSize = 0.5f, UseHeight = false },
                    new Spec { File = "Weapon_Cutlass.fbx", TargetSize = 1.2f, UseHeight = false },
                    new Spec { File = "Prop_Bottle_1.fbx", TargetSize = 0.4f, UseHeight = true }
                });

                RenderGroup("environment", new[]
                {
                    new Spec { File = "Environment_PalmTree_1.fbx", TargetSize = 9f, UseHeight = true },
                    new Spec { File = "Environment_PalmTree_2.fbx", TargetSize = 8f, UseHeight = true },
                    new Spec { File = "Environment_PalmTree_3.fbx", TargetSize = 10f, UseHeight = true },
                    new Spec { File = "Environment_Rock_1.fbx", TargetSize = 1.6f, UseHeight = false },
                    new Spec { File = "Environment_Rock_2.fbx", TargetSize = 2.4f, UseHeight = false },
                    new Spec { File = "Environment_Rock_3.fbx", TargetSize = 1.8f, UseHeight = false },
                    new Spec { File = "Environment_Rock_4.fbx", TargetSize = 1.5f, UseHeight = false },
                    new Spec { File = "Environment_Rock_5.fbx", TargetSize = 1.8f, UseHeight = false },
                    new Spec { File = "Environment_Cliff1.fbx", TargetSize = 9f, UseHeight = true },
                    new Spec { File = "Environment_Cliff2.fbx", TargetSize = 10f, UseHeight = true },
                    new Spec { File = "Environment_Cliff3.fbx", TargetSize = 10f, UseHeight = true },
                    new Spec { File = "Environment_Cliff4.fbx", TargetSize = 10f, UseHeight = true },
                    new Spec { File = "Environment_Dock_Broken.fbx", TargetSize = 8f, UseHeight = false },
                    new Spec { File = "Environment_Dock_Pole.fbx", TargetSize = 3f, UseHeight = true },
                    new Spec { File = "Ship_Small.fbx", TargetSize = 12f, UseHeight = false },
                    new Spec { File = "Ship_Large.fbx", TargetSize = 28f, UseHeight = false }
                });
            }
            catch (Exception exception)
            {
                Debug.LogError("[PREVIEW] " + exception);
                EditorApplication.Exit(1);
                return;
            }
            EditorApplication.Exit(0);
        }

        private static void RenderGroup(string name, Spec[] specs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material skyMaterial = new Material(Shader.Find("Skybox/Procedural"));
            skyMaterial.SetFloat("_AtmosphereThickness", 0.9f);
            skyMaterial.SetFloat("_Exposure", 1.25f);
            RenderSettings.skybox = skyMaterial;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.6f);
            RenderSettings.fog = false;

            GameObject sunObject = new GameObject("Preview Sun");
            sunObject.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Preview Ground";
            ground.transform.localScale = new Vector3(40f, 1f, 40f);
            Material groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMaterial.color = new Color(0.32f, 0.3f, 0.27f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            List<GameObject> roots = new List<GameObject>();
            float cursor = 0f;
            for (int i = 0; i < specs.Length; i++)
            {
                Spec spec = specs[i];
                string path = KitDir + "/" + spec.File;
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null)
                {
                    Debug.LogWarning("[PREVIEW] missing " + path);
                    continue;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                instance.name = Path.GetFileNameWithoutExtension(spec.File);
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                Bounds bounds = CalculateBounds(instance);
                float measured = spec.UseHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scale = measured > 0.00001f ? spec.TargetSize / measured : 1f;
                instance.transform.localScale = Vector3.one * scale;

                bounds = CalculateBounds(instance);
                float width = Mathf.Max(bounds.size.x, bounds.size.z);
                cursor += width * 0.5f + 0.4f;
                instance.transform.position = new Vector3(cursor, -bounds.min.y, 0f);
                cursor += width * 0.5f + 0.4f;

                AddLabel(instance.transform.position + Vector3.up * (bounds.size.y + 0.3f), instance.name);
                roots.Add(instance);

                Debug.Log("[PREVIEW] " + spec.File
                    + " measured=" + measured.ToString("F3")
                    + " scale=" + scale.ToString("F3")
                    + " worldBounds=" + CalculateBounds(instance).size.ToString("F2")
                    + " rootRotation=" + instance.transform.rotation.eulerAngles.ToString("F1"));
            }

            if (roots.Count == 0)
            {
                return;
            }

            Bounds total = CalculateBounds(roots[0]);
            for (int i = 1; i < roots.Count; i++)
            {
                total.Encapsulate(CalculateBounds(roots[i]));
            }

            GameObject cameraObject = new GameObject("Preview Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 500f;
            camera.allowHDR = true;
            camera.allowMSAA = true;

            Vector3 center = total.center;
            float extent = Mathf.Max(total.size.x * 0.5f, total.size.y * 0.5f, total.size.z * 0.5f);
            float distance = extent / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.25f;
            Quaternion rotation = Quaternion.Euler(24f, -18f, 0f);
            cameraObject.transform.position = center - rotation * Vector3.forward * distance + Vector3.up * extent * 0.25f;
            cameraObject.transform.rotation = Quaternion.LookRotation(center - cameraObject.transform.position, Vector3.up);

            RenderTexture renderTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            renderTexture.antiAliasing = 4;
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;

            string output = OutputDir + "/" + name + ".png";
            File.WriteAllBytes(output, texture.EncodeToPNG());
            Debug.Log("[PREVIEW] wrote " + output + " totalBounds=" + total.size.ToString("F2"));
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(renderTexture);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.one);
            }
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        private static void AddLabel(Vector3 position, string text)
        {
            GameObject labelObject = new GameObject("Label " + text);
            labelObject.transform.position = position;
            labelObject.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = text.Replace("Environment_", "").Replace("Characters_", "").Replace("Prop_", "");
            label.fontSize = 64;
            label.characterSize = 0.12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(0.95f, 0.93f, 0.85f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                label.font = font;
                labelObject.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }
    }
}
