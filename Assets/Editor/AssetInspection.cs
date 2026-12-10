using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Castaway.EditorTools
{
    /// <summary>
    /// One-off diagnostic used while integrating the CC0 Quaternius pirate
    /// kit. Logs animation clips, rigs and mesh bounds so the auto-builder can
    /// wire them without guesswork. Not referenced at runtime.
    /// </summary>
    public static class AssetInspection
    {
        public static void Run()
        {
            try
            {
                InspectFolder("Assets/Vendor/Quaternius");
            }
            catch (Exception exception)
            {
                Debug.LogError("[INSPECT] " + exception);
            }
            EditorApplication.Exit(0);
        }

        private static void InspectFolder(string folder)
        {
            string[] files = Directory.GetFiles(folder, "*.fbx", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Debug.Log("[INSPECT] no importer for " + path);
                    continue;
                }
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = true;
                importer.SaveAndReimport();

                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                AnimationClip[] clips = assets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                Mesh[] meshes = assets.OfType<Mesh>().ToArray();
                Avatar avatar = assets.OfType<Avatar>().FirstOrDefault();
                Debug.Log("[INSPECT] FILE " + path
                    + " clips=" + clips.Length
                    + " meshes=" + meshes.Length
                    + " avatar=" + (avatar != null ? avatar.name : "none"));

                for (int c = 0; c < clips.Length; c++)
                {
                    Debug.Log("[INSPECT]   clip " + clips[c].name + " length=" + clips[c].length.ToString("F2"));
                }
                for (int m = 0; m < meshes.Length; m++)
                {
                    Debug.Log("[INSPECT]   mesh " + meshes[m].name
                        + " verts=" + meshes[m].vertexCount
                        + " tris=" + meshes[m].triangles.Length / 3
                        + " bounds=" + meshes[m].bounds.size.ToString("F2"));
                }
                if (avatar != null)
                {
                    string[] bones = avatar.humanDescription.human
                        .Where(h => h.boneName != null)
                        .Select(h => h.humanName + "=" + h.boneName)
                        .ToArray();
                    Debug.Log("[INSPECT]   human bones: " + string.Join(", ", bones.Take(12)));
                }

                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model != null)
                {
                    Transform[] transforms = model.GetComponentsInChildren<Transform>(true);
                    Debug.Log("[INSPECT]   hierarchy: " + string.Join(", ", transforms.Take(30).Select(t => t.name)));
                    SkinnedMeshRenderer[] skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    for (int s = 0; s < skins.Length; s++)
                    {
                        Debug.Log("[INSPECT]   skinned " + skins[s].name + " bones=" + (skins[s].bones != null ? skins[s].bones.Length : 0)
                            + " rootBone=" + (skins[s].rootBone != null ? skins[s].rootBone.name : "none"));
                    }
                    MeshRenderer[] renderers = model.GetComponentsInChildren<MeshRenderer>(true);
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        Debug.Log("[INSPECT]   renderer " + renderers[r].name
                            + " materials=" + string.Join("|", renderers[r].sharedMaterials.Select(m => m != null ? m.name : "null")));
                    }
                }
            }
        }
    }
}
