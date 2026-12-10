using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Castaway.EditorTools
{
    public static partial class ProjectAutoBuilder
    {
        private const string QuaterniusKitDir = "Assets/Vendor/Quaternius/PirateKit";
        private const string QuaterniusPrefabsDir = PrefabsDir + "/Quaternius";
        private const string AnimationsDir = "Assets/Animations";

        private enum KitCollider
        {
            None,
            Box,
            Capsule,
            Trunk
        }

        private class KitSpec
        {
            public string File;
            public string Key;
            public string Name;
            public float TargetSize;
            public bool UseHeight;
            public KitCollider Collider;
            public float ColliderShrink = 0.9f;
            public bool Animated;
            public string ControllerName;
        }

        private static readonly KitSpec[] KitSpecs =
        {
            new KitSpec { File = "Characters_Henry.fbx", Key = "henry", Name = "Pirate Henry", TargetSize = 1.82f, UseHeight = true, Animated = true, ControllerName = "Pirate_Henry" },
            new KitSpec { File = "Characters_Anne.fbx", Key = "anne", Name = "Pirate Anne", TargetSize = 1.74f, UseHeight = true, Animated = true, ControllerName = "Pirate_Anne" },
            new KitSpec { File = "Characters_Captain_Barbarossa.fbx", Key = "barbarossa", Name = "Captain Barbarossa", TargetSize = 1.9f, UseHeight = true, Animated = true, ControllerName = "Pirate_Barbarossa" },

            new KitSpec { File = "Environment_PalmTree_1.fbx", Key = "palm1", Name = "Palm A", TargetSize = 8.6f, UseHeight = true, Collider = KitCollider.Trunk },
            new KitSpec { File = "Environment_PalmTree_2.fbx", Key = "palm2", Name = "Palm B", TargetSize = 7.8f, UseHeight = true, Collider = KitCollider.Trunk },
            new KitSpec { File = "Environment_PalmTree_3.fbx", Key = "palm3", Name = "Palm C", TargetSize = 9.4f, UseHeight = true, Collider = KitCollider.Trunk },
            new KitSpec { File = "Environment_Rock_1.fbx", Key = "rock1", Name = "Rock A", TargetSize = 1.6f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Rock_2.fbx", Key = "rock2", Name = "Rock B", TargetSize = 2.3f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Rock_3.fbx", Key = "rock3", Name = "Rock C", TargetSize = 1.8f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Rock_4.fbx", Key = "rock4", Name = "Rock D", TargetSize = 1.5f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Rock_5.fbx", Key = "rock5", Name = "Rock E", TargetSize = 2.0f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Cliff1.fbx", Key = "cliff1", Name = "Cliff A", TargetSize = 9f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Cliff2.fbx", Key = "cliff2", Name = "Cliff B", TargetSize = 10f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Cliff3.fbx", Key = "cliff3", Name = "Cliff C", TargetSize = 11f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Cliff4.fbx", Key = "cliff4", Name = "Cliff D", TargetSize = 9.5f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Dock_Broken.fbx", Key = "dock_broken", Name = "Broken Dock", TargetSize = 7.5f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Environment_Dock_Pole.fbx", Key = "dock_pole", Name = "Dock Pole", TargetSize = 3.2f, UseHeight = true, Collider = KitCollider.Capsule },
            new KitSpec { File = "Environment_LargeBones.fbx", Key = "bones", Name = "Large Bones", TargetSize = 2.4f, UseHeight = false },
            new KitSpec { File = "Environment_Skulls.fbx", Key = "skulls", Name = "Skull Pile", TargetSize = 1.1f, UseHeight = false },
            new KitSpec { File = "Ship_Small.fbx", Key = "ship_small", Name = "Small Ship", TargetSize = 11f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Ship_Large.fbx", Key = "ship_large", Name = "Large Ship", TargetSize = 24f, UseHeight = false, Collider = KitCollider.Box },

            new KitSpec { File = "Prop_Barrel.fbx", Key = "barrel", Name = "Barrel", TargetSize = 1.0f, UseHeight = true, Collider = KitCollider.Capsule },
            new KitSpec { File = "Prop_Chest_Closed.fbx", Key = "chest", Name = "Chest", TargetSize = 0.85f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Prop_Bucket.fbx", Key = "bucket", Name = "Bucket", TargetSize = 0.55f, UseHeight = true, Collider = KitCollider.Capsule },
            new KitSpec { File = "Prop_Cannon.fbx", Key = "cannon", Name = "Cannon", TargetSize = 1.5f, UseHeight = false, Collider = KitCollider.Box },
            new KitSpec { File = "Prop_Anchor.fbx", Key = "anchor", Name = "Anchor", TargetSize = 1.7f, UseHeight = true, Collider = KitCollider.Box },
            new KitSpec { File = "Prop_Skull.fbx", Key = "skull", Name = "Skull", TargetSize = 0.45f, UseHeight = false },
            new KitSpec { File = "Prop_Bottle_1.fbx", Key = "bottle1", Name = "Bottle A", TargetSize = 0.38f, UseHeight = true },
            new KitSpec { File = "Prop_Bottle_2.fbx", Key = "bottle2", Name = "Bottle B", TargetSize = 0.38f, UseHeight = true },
            new KitSpec { File = "Prop_Fish_Mackerel.fbx", Key = "fish1", Name = "Mackerel", TargetSize = 0.55f, UseHeight = false },
            new KitSpec { File = "Prop_Fish_Tuna.fbx", Key = "fish2", Name = "Tuna", TargetSize = 0.95f, UseHeight = false },
            new KitSpec { File = "Weapon_Axe.fbx", Key = "axe", Name = "Axe", TargetSize = 0.7f, UseHeight = false },
            new KitSpec { File = "Weapon_Cutlass.fbx", Key = "cutlass", Name = "Cutlass", TargetSize = 1.0f, UseHeight = false }
        };

        private static Dictionary<string, GameObject> BuildQuaterniusLibrary(Dictionary<string, Material> materials)
        {
            Directory.CreateDirectory(QuaterniusPrefabsDir);
            Directory.CreateDirectory(AnimationsDir);
            AssetDatabase.Refresh();

            ConfigureQuaterniusImporters();
            Material atlas = materials["pirate_atlas"];
            Material shadow = materials["pirate_shadow"];

            Dictionary<string, GameObject> result = new Dictionary<string, GameObject>();
            for (int i = 0; i < KitSpecs.Length; i++)
            {
                KitSpec spec = KitSpecs[i];
                string sourcePath = QuaterniusKitDir + "/" + spec.File;
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                if (source == null)
                {
                    Debug.LogWarning("Castaway builder: missing Quaternius asset " + sourcePath);
                    continue;
                }

                GameObject root = new GameObject(spec.Name);
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
                model.name = spec.Name + " Model";
                model.transform.SetParent(root.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    renderers[r].sharedMaterial = atlas;
                    renderers[r].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    renderers[r].receiveShadows = true;
                }

                Bounds bounds = CalculateRendererBounds(model);
                float measured = spec.UseHeight ? bounds.size.y : Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scale = measured > 0.00001f ? spec.TargetSize / measured : 1f;
                model.transform.localScale = Vector3.one * scale;

                bounds = CalculateRendererBounds(model);
                model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
                bounds = CalculateRendererBounds(model);

                if (spec.Animated)
                {
                    string controllerPath = AnimationsDir + "/" + spec.ControllerName + ".controller";
                    RuntimeAnimatorController controller = CreatePirateController(sourcePath, controllerPath);
                    Animator animator = model.GetComponent<Animator>();
                    if (animator == null)
                    {
                        animator = model.AddComponent<Animator>();
                    }
                    animator.runtimeAnimatorController = controller;
                    animator.applyRootMotion = false;
                    Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(sourcePath).OfType<Avatar>().FirstOrDefault();
                    if (avatar != null)
                    {
                        animator.avatar = avatar;
                    }
                    if (spec.Key == "barbarossa")
                    {
                        for (int r = 0; r < renderers.Length; r++)
                        {
                            renderers[r].sharedMaterial = shadow;
                        }
                    }
                }

                AddKitCollider(root, bounds, spec);

                string prefabPath = QuaterniusPrefabsDir + "/" + spec.Name.Replace(' ', '_') + ".prefab";
                DeleteIfExists(prefabPath);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                result[spec.Key] = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        private static void ConfigureQuaterniusImporters()
        {
            string[] files = Directory.GetFiles(QuaterniusKitDir, "*.fbx");
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                bool character = Path.GetFileName(path).StartsWith("Characters_", StringComparison.OrdinalIgnoreCase);
                bool changed = false;
                if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    changed = true;
                }
                if (importer.animationType != (character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None))
                {
                    importer.animationType = character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                    changed = true;
                }
                if (importer.importAnimation != character)
                {
                    importer.importAnimation = character;
                    changed = true;
                }
                if (character && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    changed = true;
                }
                if (importer.importTangents != ModelImporterTangents.None)
                {
                    importer.importTangents = ModelImporterTangents.None;
                    changed = true;
                }
                if (importer.importNormals != ModelImporterNormals.Import)
                {
                    importer.importNormals = ModelImporterNormals.Import;
                    changed = true;
                }
                if (importer.meshCompression != ModelImporterMeshCompression.Off)
                {
                    importer.meshCompression = ModelImporterMeshCompression.Off;
                    changed = true;
                }
                if (importer.globalScale != 1f)
                {
                    importer.globalScale = 1f;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            // Loop settings can only be read safely after the rig type has
            // been reimported, so apply them in a second pass.
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                if (!Path.GetFileName(path).StartsWith("Characters_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                if (clips == null || clips.Length == 0)
                {
                    continue;
                }

                bool changed = false;
                for (int c = 0; c < clips.Length; c++)
                {
                    string clipName = clips[c].name ?? string.Empty;
                    bool loop = clipName.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0
                        || clipName.IndexOf("Walk", StringComparison.OrdinalIgnoreCase) >= 0
                        || clipName.IndexOf("Run", StringComparison.OrdinalIgnoreCase) >= 0
                        || clipName.IndexOf("Swim", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (clips[c].loopTime != loop)
                    {
                        clips[c].loopTime = loop;
                        changed = true;
                    }
                }
                if (changed)
                {
                    importer.clipAnimations = clips;
                    importer.SaveAndReimport();
                }
            }
        }

        private static RuntimeAnimatorController CreatePirateController(string fbxPath, string outputPath)
        {
            AnimationClip idle = FindAnimationClip(fbxPath, "Idle");
            AnimationClip walk = FindAnimationClip(fbxPath, "Walk");
            AnimationClip run = FindAnimationClip(fbxPath, "Run");
            AnimationClip wave = FindAnimationClip(fbxPath, "Wave");
            AnimationClip dance = FindAnimationClip(fbxPath, "Dance");
            AnimationClip punch = FindAnimationClip(fbxPath, "Punch");

            if (File.Exists(outputPath))
            {
                AssetDatabase.DeleteAsset(outputPath);
            }
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(outputPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idleState = machine.AddState("Idle", new Vector3(320f, 60f, 0f));
            idleState.motion = idle != null ? idle : walk != null ? walk : run;
            machine.defaultState = idleState;

            if (walk != null)
            {
                AnimatorState walkState = machine.AddState("Walk", new Vector3(560f, 60f, 0f));
                walkState.motion = walk;
                AddLocomotionTransition(idleState, walkState, AnimatorConditionMode.Greater, 0.12f, 0.16f);
                AddLocomotionTransition(walkState, idleState, AnimatorConditionMode.Less, 0.1f, 0.2f);

                if (run != null)
                {
                    AnimatorState runState = machine.AddState("Run", new Vector3(800f, 60f, 0f));
                    runState.motion = run;
                    AddLocomotionTransition(walkState, runState, AnimatorConditionMode.Greater, 5.2f, 0.18f);
                    AddLocomotionTransition(runState, walkState, AnimatorConditionMode.Less, 5.0f, 0.22f);
                    AddLocomotionTransition(runState, idleState, AnimatorConditionMode.Less, 0.1f, 0.24f);
                }
            }

            if (wave != null)
            {
                AnimatorState waveState = machine.AddState("Wave", new Vector3(320f, 300f, 0f));
                waveState.motion = wave;
                AnimatorStateTransition toWave = idleState.AddTransition(waveState);
                toWave.hasExitTime = false;
                toWave.duration = 0.12f;
                toWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");
                AnimatorStateTransition fromWave = waveState.AddTransition(idleState);
                fromWave.hasExitTime = true;
                fromWave.exitTime = 0.92f;
                fromWave.duration = 0.2f;
            }

            // Extra emotes found in the Pirate Kit clips: dance and punch.
            AddEmoteState(controller, machine, idleState, dance, "Dance", new Vector3(560f, 300f, 0f));
            AddEmoteState(controller, machine, idleState, punch, "Punch", new Vector3(800f, 300f, 0f));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddEmoteState(
            AnimatorController controller,
            AnimatorStateMachine machine,
            AnimatorState idleState,
            AnimationClip clip,
            string parameterName,
            Vector3 position)
        {
            if (clip == null)
            {
                return;
            }
            controller.AddParameter(parameterName, AnimatorControllerParameterType.Trigger);
            AnimatorState state = machine.AddState(parameterName, position);
            state.motion = clip;
            AnimatorStateTransition enter = idleState.AddTransition(state);
            enter.hasExitTime = false;
            enter.duration = 0.12f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, parameterName);
            AnimatorStateTransition exit = state.AddTransition(idleState);
            exit.hasExitTime = true;
            exit.exitTime = 0.92f;
            exit.duration = 0.18f;
        }

        private static void AddLocomotionTransition(
            AnimatorState from,
            AnimatorState to,
            AnimatorConditionMode mode,
            float threshold,
            float duration)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = duration;
            transition.AddCondition(mode, threshold, "Speed");
        }

        private static AnimationClip FindAnimationClip(string fbxPath, string shortName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            AnimationClip fallback = null;
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (fallback == null)
                {
                    fallback = clip;
                }
                string name = clip.name;
                int separator = name.LastIndexOf('|');
                string tail = separator >= 0 ? name.Substring(separator + 1) : name;
                if (string.Equals(tail, shortName, StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }
            return null;
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.one);
            }
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        private static void AddKitCollider(GameObject root, Bounds bounds, KitSpec spec)
        {
            if (spec.Collider == KitCollider.None)
            {
                return;
            }

            if (spec.Collider == KitCollider.Trunk)
            {
                CapsuleCollider trunk = root.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(0f, bounds.size.y * 0.38f, 0f);
                trunk.radius = Mathf.Max(0.22f, bounds.size.y * 0.032f);
                trunk.height = bounds.size.y * 0.76f;
                trunk.direction = 1;
                return;
            }

            if (spec.Collider == KitCollider.Capsule)
            {
                CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, bounds.size.y * 0.5f, 0f);
                capsule.radius = Mathf.Max(0.12f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.42f);
                capsule.height = Mathf.Max(capsule.radius * 2f, bounds.size.y * 0.94f);
                capsule.direction = 1;
                return;
            }

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, bounds.size.y * 0.5f, 0f);
            box.size = new Vector3(
                Mathf.Max(0.1f, bounds.size.x * spec.ColliderShrink),
                Mathf.Max(0.1f, bounds.size.y * spec.ColliderShrink),
                Mathf.Max(0.1f, bounds.size.z * spec.ColliderShrink));
        }
    }
}
