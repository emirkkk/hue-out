using System.IO;
using _Game.Scripts.Game.Gameplay.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Game.Scripts.Editor.Prefabs
{
    public static class BoardPrefabBuilder
    {
        private const string FxName = "PS_Block_Destroy";
        private const string BlockName = "Block";
        private const string DoorName = "Door";
        private const string BoardFolder = "Assets/_Game/Prefabs/Board";
        private const string FxFolder = "Assets/_Game/Prefabs/Fx";
        private const string ChunkMaterialPath = "Assets/_Game/Art/Materials/FxChunkMaterial.mat";
        private const string GlowMaterialPath = "Assets/_Game/Art/Materials/FxGlowMaterial.mat";

        [MenuItem("_Game/Create Board Prefabs")]
        private static void Create()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(BoardVisualConfig));
            if (guids.Length == 0)
            {
                Debug.LogError("BoardVisualConfig asset not found");
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<BoardVisualConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (!config.HasMeshes || config.blockMaterial == null || config.boardMaterial == null)
            {
                Debug.LogError($"{config.name} has missing meshes or materials. Run _Game > Bake Board Art first.");
                return;
            }

            Directory.CreateDirectory(BoardFolder);
            Directory.CreateDirectory(FxFolder);
            AssetDatabase.Refresh();

            var block = BuildPrefab(BoardFolder, BlockName, () => CreateBlock(config));
            var door = BuildPrefab(BoardFolder, DoorName, () => CreateDoor(config));
            var fx = BuildPrefab(FxFolder, FxName, CreateBlockDestroyFx);

            for (var i = 0; i < guids.Length; i++)
            {
                var target = AssetDatabase.LoadAssetAtPath<BoardVisualConfig>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (target == null)
                {
                    continue;
                }

                if (block != null)
                {
                    target.blockPrefab = block.GetComponent<BlockView>();
                }

                if (door != null)
                {
                    target.doorPrefab = door.GetComponent<DoorView>();
                }

                if (fx != null)
                {
                    target.blockDestroyFx = fx.GetComponent<BlockDestroyFx>();
                }

                EditorUtility.SetDirty(target);
            }

            AssetDatabase.SaveAssets();
            if (fx != null)
            {
                EditorGUIUtility.PingObject(fx);
            }
        }

        private static GameObject BuildPrefab(string folder, string prefabName, System.Func<GameObject> create)
        {
            var path = folder + "/" + prefabName + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null && !EditorUtility.DisplayDialog(prefabName, prefabName + ".prefab already exists. Overwrite it with the default settings?", "Overwrite", "Keep"))
            {
                return existing;
            }

            var root = create();
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateBlock(BoardVisualConfig config)
        {
            var root = new GameObject(BlockName, typeof(MeshFilter), typeof(MeshRenderer));
            var meshRenderer = root.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = config.blockMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;
            root.AddComponent<BlockView>();
            return root;
        }

        private static GameObject CreateDoor(BoardVisualConfig config)
        {
            var root = new GameObject(DoorName, typeof(MeshFilter), typeof(MeshRenderer));
            root.GetComponent<MeshFilter>().sharedMesh = config.door;
            var meshRenderer = root.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = config.boardMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;
            root.AddComponent<DoorView>();
            return root;
        }

        private static GameObject CreateBlockDestroyFx()
        {
            var chunkMaterial = AssetDatabase.LoadAssetAtPath<Material>(ChunkMaterialPath);
            var glowMaterial = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (chunkMaterial == null || glowMaterial == null)
            {
                Debug.LogError($"Fx materials not found at {ChunkMaterialPath} / {GlowMaterialPath}");
            }

            var root = new GameObject(FxName);
            var chunks = CreateSystem(root.transform, "Chunks", 512, chunkMaterial);
            var sparkles = CreateSystem(root.transform, "Sparkles", 512, glowMaterial);
            var glows = CreateSystem(root.transform, "Glows", 128, glowMaterial);
            ConfigureChunks(chunks);
            ConfigureSparkles(sparkles);
            ConfigureGlows(glows);

            var fx = root.AddComponent<BlockDestroyFx>();
            var serialized = new SerializedObject(fx);
            serialized.FindProperty("chunks").objectReferenceValue = chunks;
            serialized.FindProperty("sparkles").objectReferenceValue = sparkles;
            serialized.FindProperty("glows").objectReferenceValue = glows;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static ParticleSystem CreateSystem(Transform parent, string systemName, int maxParticles, Material material)
        {
            var target = new GameObject(systemName);
            target.transform.SetParent(parent, false);
            var system = target.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = system.emission;
            emission.enabled = false;

            var shape = system.shape;
            shape.enabled = false;

            var particleRenderer = target.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            particleRenderer.receiveShadows = false;
            return system;
        }

        private static void ConfigureChunks(ParticleSystem system)
        {
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.3f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
            rotation.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rotation.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            SetDampen(system, 0.15f);
            SetSize(system, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.45f), new Keyframe(1f, 0f)));

            var particleRenderer = system.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            particleRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            particleRenderer.alignment = ParticleSystemRenderSpace.Local;
            particleRenderer.shadowCastingMode = ShadowCastingMode.On;
        }

        private static void ConfigureSparkles(ParticleSystem system)
        {
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);

            SetDampen(system, 0.1f);
            SetSize(system, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.3f)));
            SetFade(system, 0.14f, 0.68f);
            SetBillboard(system);
        }

        private static void ConfigureGlows(ParticleSystem system)
        {
            var main = system.main;
            main.startLifetime = 0.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.1f);

            SetSize(system, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1f)));
            SetFade(system, 0.25f, 0.25f);
            SetBillboard(system);
        }

        private static void SetDampen(ParticleSystem system, float dampen)
        {
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = dampen;
        }

        private static void SetSize(ParticleSystem system, AnimationCurve curve)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static void SetFade(ParticleSystem system, float fadeInEnd, float fadeOutStart)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeInEnd), new GradientAlphaKey(1f, fadeOutStart), new GradientAlphaKey(0f, 1f) });

            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetBillboard(ParticleSystem system)
        {
            var particleRenderer = system.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
