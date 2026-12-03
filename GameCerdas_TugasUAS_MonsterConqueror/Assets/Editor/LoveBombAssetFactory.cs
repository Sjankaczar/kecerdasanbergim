using System;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class LoveBombAssetFactory
{
    private const string AssetFolder = "Assets/Prefabs/Love Bomb Area";
    private const string ConfigPath = "Assets/Resources/LoveBombBiomeConfig.asset";

    [MenuItem("Monster Conqueror/Love Bomb/Generate Tree Assets")]
    public static void Generate()
    {
        GameObject model = LoadRequired<GameObject>("Assets/Models/Pohonlove.fbx");
        GameObject small = LoadRequired<GameObject>($"{AssetFolder}/Monsters/Monsterkecil.prefab");
        GameObject medium = LoadRequired<GameObject>($"{AssetFolder}/Monsters/Monstersedang.prefab");
        if (!AssetDatabase.IsValidFolder($"{AssetFolder}/Environment"))
            AssetDatabase.CreateFolder(AssetFolder, "Environment");

        GameObject tree = new GameObject("Pohonlove");
        try
        {
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.transform.SetParent(tree.transform, false);
            Renderer trunk = FindPart(visual, "Cylinder");
            Renderer shell = FindPart(visual, "Icosphere");
            Renderer heart = FindPart(visual, "love");

            Assign(trunk, GetMaterial("Trunk", new Color(0.24f, 0.10f, 0.19f), 0.35f));
            Assign(shell, GetMaterial("Glass", new Color(1f, 0.67f, 0.83f, 0.18f), 0.92f, transparent: true));
            Assign(heart, GetMaterial("Heart", new Color(0.85f, 0.04f, 0.22f), 0.4f,
                emission: new Color(3.5f, 0.09f, 0.65f)));
            shell.shadowCastingMode = ShadowCastingMode.Off;
            shell.receiveShadows = false;
            shell.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            heart.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            Bounds bounds = trunk.bounds;
            bounds.Encapsulate(shell.bounds);
            bounds.Encapsulate(heart.bounds);
            if (bounds.size.y <= 0.001f)
                throw new InvalidOperationException("Pohonlove has zero height.");

            float scale = 4.5f / bounds.size.y;
            Vector3 basePoint = new Vector3(trunk.bounds.center.x, bounds.min.y, trunk.bounds.center.z);
            visual.transform.localScale *= scale;
            visual.transform.position = (visual.transform.position - basePoint) * scale;

            Bounds stemBounds = trunk.bounds;
            BoxCollider collider = tree.AddComponent<BoxCollider>();
            collider.center = stemBounds.center;
            collider.size = stemBounds.size;
            AddPetalCollar(tree.transform, stemBounds.max.y);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tree, $"{AssetFolder}/Environment/Pohonlove.prefab");
            if (prefab == null)
                throw new InvalidOperationException("Could not save the Love Bomb tree prefab.");

            LoveBombBiomeConfig config = AssetDatabase.LoadAssetAtPath<LoveBombBiomeConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LoveBombBiomeConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.treePrefab = prefab;
            config.smallMonster = small;
            config.mediumMonster = medium;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            Object.DestroyImmediate(tree);
        }
    }

    private static void AddPetalCollar(Transform tree, float stemTop)
    {
        Material material = GetMaterial("Petal", new Color(0.88f, 0.56f, 0.42f), 0.68f);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f;
            Quaternion aroundStem = Quaternion.Euler(0f, angle, 0f);
            GameObject petal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            petal.name = $"Petal_{i + 1}";
            petal.transform.SetParent(tree, false);
            petal.transform.localPosition = Vector3.up * (stemTop - 0.02f) + aroundStem * (Vector3.forward * 0.32f);
            petal.transform.localRotation = aroundStem * Quaternion.Euler(-30f, 0f, 0f);
            petal.transform.localScale = new Vector3(0.24f, 0.12f, 0.45f);
            Object.DestroyImmediate(petal.GetComponent<Collider>());
            Renderer renderer = petal.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            petal.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }
    }

    private static Renderer FindPart(GameObject model, string name)
    {
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            if (string.Equals(renderer.name, name, StringComparison.OrdinalIgnoreCase))
                return renderer;
        throw new InvalidOperationException($"Pohonlove.fbx is missing the mesh '{name}'.");
    }

    private static void Assign(Renderer renderer, Material material)
    {
        Material[] slots = renderer.sharedMaterials;
        Array.Fill(slots, material);
        renderer.sharedMaterials = slots;
    }

    private static Material GetMaterial(string name, Color color, float smoothness,
        bool transparent = false, Color? emission = null)
    {
        string path = $"{AssetFolder}/Environment/Pohonlove_{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("URP Lit shader is unavailable.");
        Material material = new Material(shader);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Surface", transparent ? 1f : 0f);
        if (transparent)
        {
            material.SetFloat("_Blend", 1f);
            material.SetFloat("_BlendModePreserveSpecular", 1f);
        }
        if (emission.HasValue)
        {
            material.SetColor("_EmissionColor", emission.Value);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        BaseShaderGUI.SetMaterialKeywords(material);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static T LoadRequired<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset != null ? asset : throw new InvalidOperationException($"Missing Unity asset: {path}");
    }
}
