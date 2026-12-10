using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Castaway.EditorTools
{
    public static partial class ProjectAutoBuilder
    {
        private static void CreatePremiumMaterials(Dictionary<string, Material> materials)
        {
            EnsureAtlasTexture();
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(QuaterniusKitDir + "/Atlas_Pirate.png");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                lit = Shader.Find("Standard");
            }

            Material pirateAtlas = new Material(lit);
            pirateAtlas.name = "pirate_atlas";
            if (pirateAtlas.HasProperty("_BaseMap") && atlas != null)
            {
                pirateAtlas.SetTexture("_BaseMap", atlas);
            }
            if (pirateAtlas.HasProperty("_BaseColor"))
            {
                pirateAtlas.SetColor("_BaseColor", Color.white);
            }
            if (pirateAtlas.HasProperty("_Smoothness"))
            {
                pirateAtlas.SetFloat("_Smoothness", 0.08f);
            }
            if (pirateAtlas.HasProperty("_Metallic"))
            {
                pirateAtlas.SetFloat("_Metallic", 0f);
            }
            pirateAtlas.enableInstancing = true;
            SaveMaterial(pirateAtlas, "pirate_atlas");
            materials["pirate_atlas"] = pirateAtlas;

            Material pirateShadow = new Material(pirateAtlas);
            pirateShadow.name = "pirate_shadow";
            if (pirateShadow.HasProperty("_BaseColor"))
            {
                pirateShadow.SetColor("_BaseColor", new Color(0.42f, 0.48f, 0.62f));
            }
            if (pirateShadow.HasProperty("_Smoothness"))
            {
                pirateShadow.SetFloat("_Smoothness", 0.16f);
            }
            SaveMaterial(pirateShadow, "pirate_shadow");
            materials["pirate_shadow"] = pirateShadow;

            Material ore = new Material(pirateAtlas);
            ore.name = "ore_glow";
            if (ore.HasProperty("_BaseColor"))
            {
                ore.SetColor("_BaseColor", new Color(0.5f, 0.78f, 0.95f));
            }
            if (ore.HasProperty("_EmissionColor"))
            {
                ore.SetColor("_EmissionColor", new Color(0.08f, 0.26f, 0.34f));
                ore.EnableKeyword("_EMISSION");
            }
            SaveMaterial(ore, "ore_glow");
            materials["ore_glow"] = ore;

            Material deckWood = CreateTexturedLitMaterial(
                "deck_wood",
                lit,
                "Assets/Textures/wood/wood_albedo.jpg",
                "Assets/Textures/wood/wood_normal.jpg",
                new Color(1.3f, 1.15f, 0.95f),
                new Vector2(1.8f, 1.8f),
                0.12f);
            SaveMaterial(deckWood, "deck_wood");
            materials["deck_wood"] = deckWood;

            Material palmBark = CreateTexturedLitMaterial(
                "palm_bark",
                lit,
                "Assets/Textures/palm_bark/palm_bark_albedo.jpg",
                "Assets/Textures/palm_bark/palm_bark_normal.jpg",
                new Color(0.82f, 0.74f, 0.62f),
                new Vector2(1f, 3f),
                0.08f);
            SaveMaterial(palmBark, "palm_bark");
            materials["palm_bark"] = palmBark;

            Material palmLeaf = new Material(lit);
            palmLeaf.name = "palm_leaf";
            Texture2D palmLeafAlbedo = LoadTexture("Assets/Textures/grass/grass_albedo.jpg", false);
            Texture2D palmLeafNormal = LoadTexture("Assets/Textures/grass/grass_normal.jpg", true);
            if (palmLeaf.HasProperty("_BaseMap") && palmLeafAlbedo != null)
            {
                palmLeaf.SetTexture("_BaseMap", palmLeafAlbedo);
                palmLeaf.SetTextureScale("_BaseMap", new Vector2(0.7f, 0.7f));
            }
            if (palmLeaf.HasProperty("_BumpMap") && palmLeafNormal != null)
            {
                palmLeaf.SetTexture("_BumpMap", palmLeafNormal);
                palmLeaf.SetTextureScale("_BumpMap", new Vector2(0.7f, 0.7f));
                palmLeaf.EnableKeyword("_NORMALMAP");
            }
            if (palmLeaf.HasProperty("_BaseColor"))
            {
                palmLeaf.SetColor("_BaseColor", new Color(0.32f, 0.78f, 0.22f));
            }
            if (palmLeaf.HasProperty("_Smoothness"))
            {
                palmLeaf.SetFloat("_Smoothness", 0.08f);
            }
            if (palmLeaf.HasProperty("_Cull"))
            {
                palmLeaf.SetFloat("_Cull", 0f);
            }
            palmLeaf.enableInstancing = true;
            SaveMaterial(palmLeaf, "palm_leaf");
            materials["palm_leaf"] = palmLeaf;

            Material rope = CreateTexturedLitMaterial(
                "rope",
                lit,
                "Assets/Textures/linen/linen_albedo.jpg",
                "Assets/Textures/linen/linen_normal.jpg",
                new Color(1.12f, 0.9f, 0.6f),
                new Vector2(6f, 1f),
                0.06f);
            SaveMaterial(rope, "rope");
            materials["rope"] = rope;

            Material sail = new Material(Shader.Find("Castaway/Cloth"));
            sail.name = "sail";
            Texture2D sailCanvas = LoadTexture("Assets/Textures/fx/sail_canvas.png", false);
            if (sailCanvas == null)
            {
                sailCanvas = GenerateSailCanvasTexture("Assets/Textures/fx/sail_canvas.png", 512);
            }
            Texture2D sailNormal = LoadTexture("Assets/Textures/fx/sail_normal.png", true);
            if (sailCanvas != null)
            {
                sail.SetTexture("_BaseMap", sailCanvas);
            }
            if (sailNormal != null)
            {
                sail.SetTexture("_NormalMap", sailNormal);
            }
            sail.SetColor("_BaseColor", new Color(1.08f, 1.05f, 0.98f));
            sail.SetFloat("_NormalStrength", 0.28f);
            sail.SetFloat("_Smoothness", 0.3f);
            sail.SetFloat("_WindStrength", 0.16f);
            sail.SetFloat("_WindSpeed", 1.35f);
            sail.SetFloat("_RippleScale", 1.15f);
            SaveMaterial(sail, "sail");
            materials["sail"] = sail;

            Material flag = new Material(sail);
            flag.name = "flag";
            flag.SetColor("_BaseColor", new Color(0.78f, 0.16f, 0.11f));
            flag.SetFloat("_WindStrength", 0.24f);
            flag.SetFloat("_FlutterHorizontal", 1f);
            flag.SetFloat("_Belly", 0.07f);
            SaveMaterial(flag, "flag");
            materials["flag"] = flag;

            Material lanternGlow = new Material(lit);
            lanternGlow.name = "lantern_glow";
            if (lanternGlow.HasProperty("_BaseColor"))
            {
                lanternGlow.SetColor("_BaseColor", new Color(1f, 0.62f, 0.24f));
            }
            if (lanternGlow.HasProperty("_EmissionColor"))
            {
                lanternGlow.SetColor("_EmissionColor", new Color(1.7f, 0.7f, 0.22f));
                lanternGlow.EnableKeyword("_EMISSION");
            }
            if (lanternGlow.HasProperty("_Smoothness"))
            {
                lanternGlow.SetFloat("_Smoothness", 0.3f);
            }
            SaveMaterial(lanternGlow, "lantern_glow");
            materials["lantern_glow"] = lanternGlow;

            Texture2D macroNoise = GenerateNoiseTexture("Assets/Textures/terrain/macro_noise.png", 512);
            Material terrain = new Material(Shader.Find("Castaway/IslandTerrain"));
            terrain.name = "terrain";
            Texture2D sandAlbedo = LoadTexture("Assets/Textures/sand/sand_albedo.jpg", false);
            Texture2D sandNormal = LoadTexture("Assets/Textures/sand/sand_normal.jpg", true);
            Texture2D grassAlbedo = LoadTexture("Assets/Textures/grass/grass_albedo.jpg", false);
            Texture2D grassNormal = LoadTexture("Assets/Textures/grass/grass_normal.jpg", true);
            Texture2D rockAlbedo = LoadTexture("Assets/Textures/rock/rock_albedo.jpg", false);
            Texture2D rockNormal = LoadTexture("Assets/Textures/rock/rock_normal.jpg", true);
            terrain.SetTexture("_SandMap", sandAlbedo);
            terrain.SetTexture("_SandNormal", sandNormal);
            terrain.SetTexture("_GrassMap", grassAlbedo);
            terrain.SetTexture("_GrassNormal", grassNormal);
            terrain.SetTexture("_RockMap", rockAlbedo);
            terrain.SetTexture("_RockNormal", rockNormal);
            terrain.SetTexture("_MacroNoise", macroNoise);
            terrain.SetColor("_SandTint", new Color(0.78f, 0.67f, 0.5f));
            terrain.SetColor("_GrassTint", new Color(0.42f, 0.92f, 0.28f));
            terrain.SetFloat("_SandTiling", 0.18f);
            terrain.SetFloat("_GrassTiling", 0.15f);
            terrain.SetFloat("_RockTiling", 0.21f);
            terrain.SetFloat("_NormalStrength", 0.95f);
            terrain.SetFloat("_Smoothness", 0.16f);
            terrain.SetFloat("_Wetness", 0.72f);
            terrain.SetFloat("_RockSlope", 0.35f);
            SaveMaterial(terrain, "terrain");
            materials["terrain"] = terrain;

            Texture2D waterNormal1 = LoadTexture("Assets/Textures/water/water_normal_1.png", true);
            Texture2D waterNormal2 = LoadTexture("Assets/Textures/water/water_normal_2.png", true);
            Texture2D foam = LoadTexture("Assets/Textures/water/foam.png", false);
            Material ocean = new Material(Shader.Find("Castaway/Ocean"));
            ocean.name = "ocean";
            ocean.SetColor("_ShallowColor", new Color(0.07f, 0.42f, 0.4f));
            ocean.SetColor("_DeepColor", new Color(0.005f, 0.075f, 0.17f));
            ocean.SetColor("_HorizonColor", new Color(0.31f, 0.48f, 0.58f));
            ocean.SetColor("_FoamColor", new Color(0.78f, 0.87f, 0.86f));
            ocean.SetTexture("_NormalMap1", waterNormal1);
            ocean.SetTexture("_NormalMap2", waterNormal2);
            ocean.SetTexture("_FoamMap", foam);
            ocean.SetFloat("_NormalStrength", 0.8f);
            ocean.SetFloat("_WaveHeight", 0.85f);
            ocean.SetFloat("_WaveSpeed", 1f);
            ocean.SetFloat("_Smoothness", 0.82f);
            ocean.SetFloat("_ReflectionStrength", 1f);
            ocean.SetFloat("_SkyReflectionScale", 0.95f);
            ocean.SetFloat("_SkyRotation", 0.18f);
            ocean.SetFloat("_SunSpecular", 1.15f);
            ocean.SetFloat("_FoamDepth", 0.35f);
            ocean.SetFloat("_FoamStrength", 0.36f);
            ocean.SetFloat("_DepthRange", 14f);
            ocean.renderQueue = 2990;
            SaveMaterial(ocean, "ocean");
            materials["ocean"] = ocean;

            Material foamMaterial = new Material(Shader.Find("Castaway/Foam"));
            foamMaterial.name = "foam";
            if (foam != null)
            {
                foamMaterial.SetTexture("_BaseMap", foam);
            }
            foamMaterial.SetColor("_BaseColor", new Color(0.8f, 0.9f, 0.88f));
            foamMaterial.SetFloat("_Opacity", 0.3f);
            foamMaterial.SetFloat("_Tiling", 1f);
            foamMaterial.SetVector("_ScrollSpeed", new Vector4(0f, -0.08f, 0f, 0f));
            foamMaterial.renderQueue = 3010;
            SaveMaterial(foamMaterial, "foam");
            materials["foam"] = foamMaterial;

            Texture2D softShadow = GenerateSoftShadowTexture("Assets/Textures/fx/soft_shadow.png", 128);
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null)
            {
                spriteShader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            Material softShadowMaterial = new Material(spriteShader);
            softShadowMaterial.name = "soft_shadow";
            softShadowMaterial.mainTexture = softShadow;
            if (softShadowMaterial.HasProperty("_Color"))
            {
                softShadowMaterial.SetColor("_Color", new Color(0f, 0f, 0f, 0.55f));
            }
            if (softShadowMaterial.HasProperty("_BaseColor"))
            {
                softShadowMaterial.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.55f));
            }
            softShadowMaterial.renderQueue = 3000;
            SaveMaterial(softShadowMaterial, "soft_shadow");
            materials["soft_shadow"] = softShadowMaterial;
        }

        private static Texture2D GenerateSoftShadowTexture(string path, int size)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * 2f - 1f;
                    float v = (float)y / size * 2f - 1f;
                    float distance = Mathf.Sqrt(u * u + v * v);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    texture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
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

        private static Texture2D GenerateSailCanvasTexture(string path, int size)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseColor = new Color(0.87f, 0.83f, 0.71f);
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;

                    float threadX = Mathf.Sin(u * Mathf.PI * 2f * 170f);
                    float threadY = Mathf.Sin(v * Mathf.PI * 2f * 170f);
                    float weave = (threadX + threadY) * 0.016f + threadX * threadY * 0.012f;

                    float blotch = Mathf.PerlinNoise(u * 5.2f + 3.1f, v * 5.2f + 8.7f);
                    float grime = Mathf.PerlinNoise(u * 19f + 11.3f, v * 19f + 5.9f);
                    float weather = Mathf.PerlinNoise(u * 2.1f + 7.7f, v * 9f + 2.2f);
                    float shade = 1f
                        - Mathf.SmoothStep(0.52f, 0.86f, blotch) * 0.16f
                        - Mathf.SmoothStep(0.62f, 0.94f, grime) * 0.08f;
                    shade *= Mathf.Lerp(0.9f, 1.02f, weather);

                    float seamU = Mathf.Min(Mathf.Abs(u - 1f / 3f), Mathf.Abs(u - 2f / 3f));
                    float seam = 1f - Mathf.SmoothStep(0.0015f, 0.006f, seamU);
                    shade *= 1f - seam * 0.16f;
                    float stitch = Mathf.Abs(Mathf.Sin(v * 140f));
                    if (seamU < 0.012f && stitch > 0.93f)
                    {
                        shade *= 0.78f;
                    }

                    if (u > 0.12f && u < 0.3f && v > 0.2f && v < 0.34f)
                    {
                        shade *= 1.05f;
                        float patchEdge = Mathf.Min(
                            Mathf.Min(u - 0.12f, 0.3f - u),
                            Mathf.Min(v - 0.2f, 0.34f - v));
                        if (patchEdge < 0.006f)
                        {
                            shade *= 0.78f;
                        }
                    }

                    float hemDistance = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    shade *= Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 0.025f, hemDistance));

                    texture.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r * shade + weave),
                        Mathf.Clamp01(baseColor.g * shade + weave),
                        Mathf.Clamp01(baseColor.b * shade + weave),
                        1f));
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
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void EnsureAtlasTexture()
        {
            string path = QuaterniusKitDir + "/Atlas_Pirate.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }
            bool changed = false;
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }
            if (!importer.mipmapEnabled)
            {
                importer.mipmapEnabled = true;
                changed = true;
            }
            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static Material CreateTexturedLitMaterial(
            string name,
            Shader shader,
            string albedoPath,
            string normalPath,
            Color tint,
            Vector2 tiling,
            float smoothness)
        {
            Material material = new Material(shader);
            material.name = name;
            Texture2D albedo = LoadTexture(albedoPath, false);
            Texture2D normal = LoadTexture(normalPath, true);
            if (albedo != null && material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null && material.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", tiling);
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", tint);
            }
            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }
            return material;
        }

        private static void SaveMaterial(Material material, string name)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            DeleteIfExists(path);
            AssetDatabase.CreateAsset(material, path);
        }

        private static Texture2D GenerateNoiseTexture(string path, int size)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float value = Mathf.PerlinNoise(u * 5.1f + 11.3f, v * 5.1f + 7.7f) * 0.55f;
                    value += Mathf.PerlinNoise(u * 13.7f + 31.1f, v * 13.7f + 17.9f) * 0.3f;
                    value += Mathf.PerlinNoise(u * 37.1f + 3.3f, v * 37.1f + 51.7f) * 0.15f;
                    value = Mathf.Clamp01(value);
                    texture.SetPixel(x, y, new Color(value, value, value, 1f));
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
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
