using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Castaway.EditorTools
{
    /// <summary>
    /// Renders a character from four yaw angles with the atlas material applied
    /// so the model's facing direction and palette can be verified.
    /// </summary>
    public static class AssetOrientationPreview
    {
        private const string CharacterPath = "Assets/Vendor/Quaternius/PirateKit/Characters_Henry.fbx";
        private const string AtlasPath = "Assets/Vendor/Quaternius/PirateKit/Atlas_Pirate.png";
        private const string OutputPath = "Tools/Previews/henry_orientation.png";

        public static void Run()
        {
            Directory.CreateDirectory("Tools/Previews");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);
            RenderSettings.fog = false;

            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.rotation = Quaternion.Euler(35f, -35f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            Material groundMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMaterial.color = new Color(0.26f, 0.25f, 0.23f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            TextureImporter atlasImporter = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (atlasImporter != null)
            {
                atlasImporter.textureCompression = TextureImporterCompression.Uncompressed;
                atlasImporter.filterMode = FilterMode.Point;
                atlasImporter.mipmapEnabled = false;
                atlasImporter.SaveAndReimport();
            }
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            Material atlasMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            atlasMaterial.name = "Preview Atlas";
            atlasMaterial.SetTexture("_BaseMap", atlas);
            atlasMaterial.SetColor("_BaseColor", Color.white);
            atlasMaterial.SetFloat("_Smoothness", 0.05f);
            atlasMaterial.SetFloat("_Metallic", 0f);

            GameObject characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            float[] yaws = { 0f, 90f, 180f, 270f };
            for (int i = 0; i < yaws.Length; i++)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
                instance.name = "Henry " + yaws[i];
                instance.transform.position = new Vector3(-2.7f + i * 1.8f, 0f, 0f);
                instance.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                instance.transform.localScale = Vector3.one;

                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    renderers[r].sharedMaterial = atlasMaterial;
                }

                Bounds bounds = CalculateBounds(instance);
                float scale = 1.8f / Mathf.Max(0.0001f, bounds.size.y);
                instance.transform.localScale = Vector3.one * scale;
                bounds = CalculateBounds(instance);
                instance.transform.position += Vector3.up * -bounds.min.y;

                AddLabel(instance.transform.position + new Vector3(0f, 2.15f, 0f), yaws[i] + " deg");
            }

            GameObject cameraObject = new GameObject("Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.18f, 0.2f);
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            camera.allowHDR = false;
            cameraObject.transform.position = new Vector3(0f, 1.55f, -6.4f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.05f, 0f) - cameraObject.transform.position, Vector3.up);

            RenderTexture renderTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            renderTexture.antiAliasing = 4;
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            Texture2D texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;

            File.WriteAllBytes(OutputPath, texture.EncodeToPNG());
            Debug.Log("[ORIENT] wrote " + OutputPath);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(renderTexture);
            EditorApplication.Exit(0);
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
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
            label.text = text;
            label.fontSize = 64;
            label.characterSize = 0.08f;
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
