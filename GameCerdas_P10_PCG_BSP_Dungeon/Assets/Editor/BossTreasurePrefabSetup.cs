using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BossTreasurePrefabSetup
{
    private const string RobotModelPath = "Assets/Prefabs/Characters/sci-fi-robot/source/unpacked_model/model/model.dae";
    private const string RobotTextureFolder = "Assets/Prefabs/Characters/sci-fi-robot/textures";
    private const string RobotMaterialFolder = "Assets/Materials/SciFiRobot";
    private const string BossPrefabPath = "Assets/Prefabs/Characters/BossPrefab.prefab";

    private const string VaultModelPath = "Assets/Prefabs/Dungeon/the-steampunk-vault/source/RenderAnim.fbx";
    private const string VaultTextureFolder = "Assets/Prefabs/Dungeon/the-steampunk-vault/textures";
    private const string VaultMaterialFolder = "Assets/Materials/SteampunkVault";
    private const string TreasurePrefabPath = "Assets/Prefabs/Dungeon/TreasurePrefab.prefab";

    private const float BossHeight = 2f;
    private const float TreasureHeight = 1f;
    private const int SetupVersion = 4;

    private static string SetupVersionKey
    {
        get
        {
            string projectName = Path.GetFileName(Path.GetDirectoryName(Application.dataPath));
            return "GameCerdas.BossTreasurePrefabSetup." + projectName;
        }
    }

    [InitializeOnLoadMethod]
    private static void ScheduleAutoSetup()
    {
        EditorApplication.delayCall += TryAutoSetup;
    }

    private static void TryAutoSetup()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }

        DungeonGenerator generator = UnityEngine.Object.FindAnyObjectByType<DungeonGenerator>();
        if (generator == null)
        {
            return;
        }

        SerializedObject serializedGenerator = new SerializedObject(generator);
        SerializedProperty bossProperty = serializedGenerator.FindProperty("bossPrefab");
        SerializedProperty treasureProperty = serializedGenerator.FindProperty("treasurePrefab");
        if (bossProperty == null || treasureProperty == null)
        {
            return;
        }

        bool isUpToDate = EditorPrefs.GetInt(SetupVersionKey, 0) >= SetupVersion;
        if (isUpToDate && bossProperty.objectReferenceValue != null && treasureProperty.objectReferenceValue != null)
        {
            return;
        }

        ApplySetup(generator, true);
    }

    [MenuItem("Tools/Game Cerdas/Setup Boss and Treasure Prefabs")]
    private static void SetupFromMenu()
    {
        DungeonGenerator generator = UnityEngine.Object.FindAnyObjectByType<DungeonGenerator>();
        if (generator == null)
        {
            Debug.LogError("DungeonGenerator tidak ditemukan di scene yang terbuka.");
            return;
        }

        ApplySetup(generator, true);
    }

    private static void ApplySetup(DungeonGenerator generator, bool overwrite)
    {
        GameObject robotModel = LoadModel(RobotModelPath);
        GameObject vaultModel = LoadModel(VaultModelPath);
        if (robotModel == null || vaultModel == null)
        {
            return;
        }

        GameObject bossPrefab = CreatePrefab(
            robotModel,
            BossPrefabPath,
            "Boss",
            BossHeight,
            true,
            ApplyRobotMaterials,
            ConfigureBoss
        );

        GameObject treasurePrefab = CreatePrefab(
            vaultModel,
            TreasurePrefabPath,
            "Treasure",
            TreasureHeight,
            false,
            ApplyVaultMaterials,
            null
        );

        if (bossPrefab == null || treasurePrefab == null)
        {
            return;
        }

        SerializedObject serializedGenerator = new SerializedObject(generator);
        SerializedProperty bossProperty = serializedGenerator.FindProperty("bossPrefab");
        SerializedProperty treasureProperty = serializedGenerator.FindProperty("treasurePrefab");

        if (!overwrite && bossProperty.objectReferenceValue != null && treasureProperty.objectReferenceValue != null)
        {
            return;
        }

        bossProperty.objectReferenceValue = bossPrefab;
        treasureProperty.objectReferenceValue = treasurePrefab;
        serializedGenerator.ApplyModifiedPropertiesWithoutUndo();

        Scene scene = generator.gameObject.scene;
        if (scene.IsValid() && scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        AssetDatabase.SaveAssets();
        EditorPrefs.SetInt(SetupVersionKey, SetupVersion);
        Debug.Log("Boss memakai sci-fi-robot dan Treasure memakai the-steampunk-vault.", generator);
    }

    private static GameObject LoadModel(string assetPath)
    {
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (model == null)
        {
            Debug.LogError("Gagal mengimpor model: " + assetPath);
        }

        return model;
    }

    private static GameObject CreatePrefab(
        GameObject model,
        string assetPath,
        string rootName,
        float targetHeight,
        bool feetPivot,
        Action<GameObject> prepareVisual,
        Action<GameObject> configureRoot)
    {
        GameObject root = new GameObject(rootName);
        GameObject visual = UnityEngine.Object.Instantiate(model);
        visual.name = model.name;
        visual.transform.SetParent(root.transform, false);

        NormalizeVisual(visual, targetHeight, feetPivot);
        prepareVisual?.Invoke(visual);
        configureRoot?.Invoke(root);

        string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        EnsureFolder(folder);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
        UnityEngine.Object.DestroyImmediate(root);

        if (prefab == null)
        {
            Debug.LogError("Gagal membuat prefab: " + assetPath);
        }

        return prefab;
    }

    private static void NormalizeVisual(GameObject visual, float targetHeight, bool feetPivot)
    {
        if (!TryGetBounds(visual, out Bounds bounds) || bounds.size.y <= 0.0001f)
        {
            return;
        }

        float scale = targetHeight / bounds.size.y;
        visual.transform.localScale *= scale;

        if (TryGetBounds(visual, out bounds))
        {
            visual.transform.position -= feetPivot
                ? Vector3.up * bounds.min.y
                : (Vector3)bounds.center;
        }
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds(root.transform.position, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null)
            {
                continue;
            }

            EncapsulateLocalBounds(filter.transform, filter.sharedMesh.bounds, ref bounds, ref hasBounds);
        }

        foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Bounds localBounds = skinned.sharedMesh != null ? skinned.sharedMesh.bounds : skinned.localBounds;
            EncapsulateLocalBounds(skinned.transform, localBounds, ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private static void EncapsulateLocalBounds(Transform transform, Bounds localBounds, ref Bounds bounds, ref bool hasBounds)
    {
        Vector3 center = localBounds.center;
        Vector3 extents = localBounds.extents;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = center + Vector3.Scale(extents, new Vector3(x, y, z));
                    Vector3 worldPoint = transform.TransformPoint(corner);

                    if (!hasBounds)
                    {
                        bounds = new Bounds(worldPoint, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(worldPoint);
                    }
                }
            }
        }
    }

    private static void ConfigureBoss(GameObject root)
    {
        CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
        capsule.center = Vector3.up * (BossHeight * 0.5f);
        capsule.radius = 0.4f;
        capsule.height = BossHeight;
    }

    private static void ApplyRobotMaterials(GameObject visual)
    {
        Dictionary<string, Material> cache = new Dictionary<string, Material>();

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    continue;
                }

                Match match = Regex.Match(materials[i].name, @"lambert(\d+)SG");
                if (!match.Success)
                {
                    continue;
                }

                string key = "lambert" + match.Groups[1].Value + "SG";
                if (!cache.TryGetValue(key, out Material material))
                {
                    string albedo = FindTexture(RobotTextureFolder, key + "_albedo");
                    material = CreateLitMaterial(RobotMaterialFolder, "Robot_" + key, albedo, null);
                    cache[key] = material;
                }

                if (material != null)
                {
                    materials[i] = material;
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
            }
        }
    }

    private static void ApplyVaultMaterials(GameObject visual)
    {
        Dictionary<string, Material> cache = new Dictionary<string, Material>();
        HashSet<string> unmatched = new HashSet<string>();

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null)
                {
                    continue;
                }

                string prefix = ResolveVaultPrefix(materials[i].name, renderer.transform);
                if (prefix == null)
                {
                    unmatched.Add(materials[i].name);
                    continue;
                }

                if (!cache.TryGetValue(prefix, out Material material))
                {
                    string albedo = FindTexture(VaultTextureFolder, prefix + "_BaseColour");
                    string emission = FindTexture(VaultTextureFolder, prefix + "_Emissive");
                    material = CreateLitMaterial(VaultMaterialFolder, "Vault_" + prefix, albedo, emission);
                    cache[prefix] = material;
                }

                if (material != null)
                {
                    materials[i] = material;
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = materials;
            }
        }

        if (unmatched.Count > 0)
        {
            Debug.LogWarning("Material vault belum terpetakan: " + string.Join(", ", unmatched));
        }
    }

    private static string ResolveVaultPrefix(string materialName, Transform transform)
    {
        string prefix = MatchVaultPrefix(materialName);
        if (prefix != null)
        {
            return prefix;
        }

        Transform current = transform;
        while (current != null)
        {
            prefix = MatchVaultPrefix(current.name);
            if (prefix != null)
            {
                return prefix;
            }

            current = current.parent;
        }

        return null;
    }

    private static string MatchVaultPrefix(string name)
    {
        if (name.IndexOf("Chest", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Chest";
        }

        if (name.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Head";
        }

        if (name.IndexOf("Robot", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "Robot";
        }

        return null;
    }

    private static Material CreateLitMaterial(string folder, string name, string albedoPath, string emissionPath)
    {
        Texture2D albedo = string.IsNullOrEmpty(albedoPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        if (albedo == null)
        {
            Debug.LogWarning("Tekstur albedo tidak ditemukan untuk material " + name + ".");
            return null;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("Shader Universal Render Pipeline/Lit tidak ditemukan.");
            return null;
        }

        EnsureFolder(folder);
        string materialPath = folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else
        {
            material.shader = shader;
        }

        material.SetTexture("_BaseMap", albedo);
        material.SetColor("_BaseColor", Color.white);

        Texture2D emission = string.IsNullOrEmpty(emissionPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<Texture2D>(emissionPath);
        if (emission != null)
        {
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static string FindTexture(string folder, string fileNameWithoutExtension)
    {
        string fullFolder = Path.GetFullPath(folder);
        if (!Directory.Exists(fullFolder))
        {
            return null;
        }

        foreach (string file in Directory.GetFiles(fullFolder))
        {
            if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string name = Path.GetFileName(file);
            while (Path.HasExtension(name))
            {
                name = Path.GetFileNameWithoutExtension(name);
            }

            if (!name.Equals(fileNameWithoutExtension, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string fullPath = Path.GetFullPath(file).Replace('\\', '/');
            string dataPath = Application.dataPath.Replace('\\', '/');
            if (fullPath.StartsWith(dataPath, StringComparison.OrdinalIgnoreCase))
            {
                return "Assets" + fullPath.Substring(dataPath.Length);
            }
        }

        return null;
    }

    private static void EnsureFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string name = Path.GetFileName(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
