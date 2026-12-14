using System.Linq;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Integrates CC0 landmarks and creates the remaining reusable Fungi set dressing.</summary>
[InitializeOnLoad]
public static class FungiBiomeExpansionFactory
{
    private const string External = "Assets/Art/Biomes/Fungi/External";
    private const string Prefabs = "Assets/Prefabs/Biomes/Fungi";
    private const string ConfigPath = "Assets/Resources/FungiBiomeConfig.asset";
    private const string Materials = "Assets/Art/Biomes/Fungi/Materials";
    private const string ControllerPath = External + "/BogMonster.controller";
    private static bool scheduled;

    static FungiBiomeExpansionFactory()
    {
        if (scheduled) return;
        scheduled = true;
        EditorApplication.delayCall += Generate;
    }

    [MenuItem("Monster Conqueror/Fungi/Integrate Biome Landmarks and Dressing")]
    public static void Generate()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var config = AssetDatabase.LoadAssetAtPath<FungiBiomeConfig>(ConfigPath);
        GameObject houseSource = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/FantasyMushroomHouse.glb");
        GameObject crystalSource = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/AlienCrystalCluster.glb");
        GameObject fountainSource = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/RockBubblingFountain.glb");
        GameObject bogSource = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/BogMonster.glb");
        if (config == null || houseSource == null || crystalSource == null || fountainSource == null || bogSource == null)
            return; // Model import may still be running; the menu command can be used after Unity finishes.

        EnsureFolder(Prefabs);
        EnsureFolder(Prefabs + "/Vegetation");
        EnsureFolder(Prefabs + "/Buildings");
        EnsureFolder(Prefabs + "/Props");
        EnsureFolder(Prefabs + "/Structures");
        EnsureFolder(Prefabs + "/Enemies");

        Material stem = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_OrganicBeige.mat");
        Material purple = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_MushroomPurple.mat");
        Material lavender = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_Lavender.mat");
        Material teal = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_BioluminescentTeal.mat");
        Material moss = AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_Moss.mat");
        if (stem == null || purple == null || lavender == null || teal == null || moss == null)
            return;

        GameObject mushroomHouse = CreateModelPrefab("Fungi_MushroomHouse_CC0", houseSource, Prefabs + "/Buildings/Fungi_MushroomHouse_CC0.prefab", 2.1f);
        GameObject crystal = CreateModelPrefab("Fungi_BioluminescentCrystal_CC0", crystalSource, Prefabs + "/Props/Fungi_BioluminescentCrystal_CC0.prefab", 0.9f);
        GameObject fountain = CreateModelPrefab("Fungi_SporeSpring_CC0", fountainSource, Prefabs + "/Props/Fungi_SporeSpring_CC0.prefab", 1f);
        GameObject paving = CreatePaving(stem, purple, teal);
        GameObject[] benches = { CreateBench(stem, moss, purple) };
        GameObject[] cover = { CreateCover("Fungi_GlowingGroundCover_01", moss, teal), CreateCover("Fungi_GlowingGroundCover_02", moss, lavender) };
        GameObject spores = CreateSporeVfx(CreateSporeMaterial());
        GameObject guardian = CreateGuardian(bogSource, BuildBossController());

        config.arenaPaving = paving;
        config.fountain = fountain;
        config.crystals = new[] { crystal };
        config.benches = benches;
        config.groundCover = cover;
        config.sporeVfx = spores;
        config.guardianEnemy = guardian;
        config.guardianEnemyCount = 2;
        if (config.villageHuts == null || !config.villageHuts.Contains(mushroomHouse))
            config.villageHuts = (config.villageHuts ?? new GameObject[0]).Concat(new[] { mushroomHouse }).ToArray();
        if (config.outpostHuts == null || !config.outpostHuts.Contains(mushroomHouse))
            config.outpostHuts = (config.outpostHuts ?? new GameObject[0]).Concat(new[] { mushroomHouse }).ToArray();

        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FungiBiomeExpansionFactory] Integrated CC0 house, crystal and spring; created arena, ground cover, benches, spore VFX and guardian prefabs.");
    }

    private static GameObject CreateModelPrefab(string name, GameObject source, string path, float scale)
    {
        GameObject root = new GameObject(name);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = Vector3.one * scale;
        AddNavModifier(root);
        GameObject result = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return result;
    }

    private static GameObject CreatePaving(Material stone, Material accent, Material glow)
    {
        return Save("Fungi_MyceliumArenaTile", Prefabs + "/Structures/Fungi_MyceliumArenaTile.prefab", root =>
        {
            Part(root, PrimitiveType.Cylinder, "StonePaver", stone, new Vector3(0f, 0.06f, 0f), new Vector3(1.05f, 0.12f, 1.05f));
            Part(root, PrimitiveType.Cylinder, "PurpleInset", accent, new Vector3(0f, 0.125f, 0f), new Vector3(0.78f, 0.02f, 0.78f));
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Part(root, PrimitiveType.Sphere, "SporeMark_" + i, glow,
                    new Vector3(Mathf.Cos(angle) * 0.34f, 0.15f, Mathf.Sin(angle) * 0.34f), Vector3.one * 0.12f);
            }
        });
    }

    private static GameObject CreateBench(Material wood, Material moss, Material glow)
    {
        return Save("Fungi_Bench_01", Prefabs + "/Props/Fungi_Bench_01.prefab", root =>
        {
            Part(root, PrimitiveType.Cube, "Seat", moss, new Vector3(0f, 0.52f, 0f), new Vector3(1.5f, 0.15f, 0.48f));
            Part(root, PrimitiveType.Cube, "Back", wood, new Vector3(0f, 0.92f, -0.19f), new Vector3(1.5f, 0.64f, 0.13f));
            for (int x = -1; x <= 1; x += 2)
                Part(root, PrimitiveType.Cylinder, "RootLeg_" + x, wood, new Vector3(x * 0.55f, 0.28f, 0f),
                    new Vector3(0.12f, 0.56f, 0.12f));
            for (int x = -1; x <= 1; x += 2)
                Part(root, PrimitiveType.Sphere, "SporeLamp_" + x, glow, new Vector3(x * 0.63f, 1.02f, -0.17f), Vector3.one * 0.15f);
        });
    }

    private static GameObject CreateCover(string name, Material baseMat, Material glowMat)
    {
        return Save(name, Prefabs + "/Vegetation/" + name + ".prefab", root =>
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = i * Mathf.PI * 0.4f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.34f, 0.26f + (i % 2) * 0.08f, Mathf.Sin(angle) * 0.34f);
                Part(root, PrimitiveType.Sphere, "MossLeaf_" + i, baseMat, pos,
                    new Vector3(0.42f, 0.14f, 0.24f), Quaternion.Euler(0f, i * 36f, -18f));
                if (i % 2 == 0)
                    Part(root, PrimitiveType.Sphere, "GlowSpore_" + i, glowMat, pos + Vector3.up * 0.15f, Vector3.one * 0.11f);
            }
        });
    }

    private static GameObject CreateSporeVfx(Material material)
    {
        string path = Prefabs + "/Props/Fungi_SporeMist.prefab";
        GameObject root = new GameObject("Fungi_SporeMist");
        ParticleSystem system = root.AddComponent<ParticleSystem>();
        var main = system.main;
        main.duration = 8f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.12f);
        main.startColor = new Color(0.35f, 0.9f, 0.82f, 0.62f);
        main.maxParticles = 90;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = system.emission;
        emission.rateOverTime = 7f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.8f;
        shape.arc = 360f;
        var color = system.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(new Color(0.4f, 1f, 0.8f), 0f), new GradientColorKey(new Color(0.64f, 0.48f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.2f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = material;
        AddNavModifier(root);
        GameObject result = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return result;
    }

    private static Material CreateSporeMaterial()
    {
        const string path = Materials + "/Mat_Fungi_SporeParticles.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) return AssetDatabase.LoadAssetAtPath<Material>(Materials + "/Mat_Fungi_BioluminescentTeal.mat");
        material = new Material(shader) { name = "Mat_Fungi_SporeParticles", renderQueue = 3000 };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject CreateGuardian(GameObject source, RuntimeAnimatorController controller)
    {
        string path = Prefabs + "/Enemies/FungiGuardian_MyceliumSentinel.prefab";
        GameObject root = new GameObject("FungiGuardian_MyceliumSentinel");
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
        visual.name = "Visual_MyceliumSentinel";
        visual.transform.SetParent(root.transform, false);
        Animator animator = visual.GetComponentInChildren<Animator>(true);
        if (animator != null && controller != null)
        {
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
        }
        AddNavModifier(root);
        GameObject result = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return result;
    }

    private static RuntimeAnimatorController BuildBossController()
    {
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(External + "/BogMonster.glb")
            .OfType<AnimationClip>().FirstOrDefault(clip => clip.name == "Idle");
        if (idle == null) return null;
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState state in machine.states) machine.RemoveState(state.state);
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        machine.defaultState = idleState;
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static GameObject Save(string name, string path, System.Action<GameObject> build)
    {
        GameObject root = new GameObject(name);
        build(root);
        AddNavModifier(root);
        GameObject result = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return result;
    }

    private static void Part(GameObject root, PrimitiveType type, string name, Material material,
        Vector3 position, Vector3 scale, Quaternion? rotation = null)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(root.transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue) part.transform.localRotation = rotation.Value;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }

    private static void AddNavModifier(GameObject root)
    {
        NavMeshModifier modifier = root.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = root.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
