using System.Linq;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Builds Fungi enemy prefabs from the licensed external GLB models.</summary>
public static class FungiEnemyAssetFactory
{
    private const string ExternalFolder = "Assets/Art/Biomes/Fungi/External";
    private const string PrefabFolder = "Assets/Prefabs/Biomes/Fungi/Enemies";
    private const string ConfigPath = "Assets/Resources/FungiBiomeConfig.asset";
    private const string BossControllerPath = ExternalFolder + "/BogMonster.controller";

    [MenuItem("Monster Conqueror/Fungi/Generate Enemy Prefabs")]
    public static void Generate()
    {
        EnsureFolder("Assets/Prefabs/Biomes/Fungi");
        EnsureFolder(PrefabFolder);

        GameObject small = CreatePrefab("FungiEnemy_Sporeling", "WalkingMushroomCreature.glb", null);
        GameObject medium = CreatePrefab("FungiEnemy_Capmauler", "CarnivorousPlantMonster.glb", null);
        GameObject boss = CreatePrefab("FungiBoss_MyceliumWarden", "BogMonster.glb", BuildBossController());

        FungiBiomeConfig config = AssetDatabase.LoadAssetAtPath<FungiBiomeConfig>(ConfigPath);
        if (config != null)
        {
            config.smallEnemy = small;
            config.smallEnemyCount = 5;
            config.mediumEnemy = medium;
            config.mediumEnemyCount = 3;
            config.bossEnemy = boss;
            config.bossEnemyCount = 1;
            EditorUtility.SetDirty(config);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FungiEnemyAssetFactory] Built Fungi enemy prefabs from the licensed mushroom, plant-monster, and animated bog-monster models.");
    }

    private static GameObject CreatePrefab(string prefabName, string modelFile, RuntimeAnimatorController controller)
    {
        string modelPath = ExternalFolder + "/" + modelFile;
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (source == null)
            throw new System.InvalidOperationException($"Could not load imported GLB model at {modelPath}. Check that glTFast finished importing it.");

        GameObject root = new GameObject(prefabName);
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
        visual.name = "Visual_" + prefabName;
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        if (controller != null)
        {
            Animator animator = visual.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        NavMeshModifier modifier = root.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;

        string prefabPath = $"{PrefabFolder}/{prefabName}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static RuntimeAnimatorController BuildBossController()
    {
        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(ExternalFolder + "/BogMonster.glb")
            .OfType<AnimationClip>()
            .Where(clip => clip.name == "Idle" || clip.name == "Walk" || clip.name == "Run" ||
                clip.name == "Attack" || clip.name == "Roar" || clip.name == "Die")
            .ToArray();
        if (!clips.Any(clip => clip.name == "Idle") || !clips.Any(clip => clip.name == "Attack"))
            return null;

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(BossControllerPath);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in stateMachine.states)
            stateMachine.RemoveState(child.state);
        AnimatorState idle = null;
        foreach (AnimationClip clip in clips)
        {
            AnimatorState state = stateMachine.AddState(clip.name);
            state.motion = clip;
            if (clip.name == "Idle") idle = state;
        }
        stateMachine.defaultState = idle;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
