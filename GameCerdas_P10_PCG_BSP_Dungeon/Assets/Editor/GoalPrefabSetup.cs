using System.IO;
using UnityEditor;
using UnityEngine;

public static class GoalPrefabSetup
{
    private const string ModelPath = "Assets/checkpoint/source/trig/trig.fbx";
    private const string AlbedoPath = "Assets/checkpoint/source/trig/target.png";
    private const string EmissionPath = "Assets/checkpoint/source/trig/targetem.png";
    private const string MaterialPath = "Assets/Materials/Goal/Goal_Trig.mat";
    private const string PrefabPath = "Assets/Prefabs/Dungeon/GoalPrefab.prefab";
    private const string SetupVersionKey = "GameCerdas.GoalPrefabSetup.Trig.v2";
    private const float GoalHeight = 0.52f;

    [InitializeOnLoadMethod]
    private static void ScheduleSetup()
    {
        EditorApplication.delayCall += TrySetup;
    }

    [MenuItem("Tools/Game Cerdas/Setup Trig Goal Prefab")]
    private static void SetupFromMenu()
    {
        Setup();
    }

    public static void SetupFromCommandLine()
    {
        Setup();
    }

    private static void TrySetup()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorPrefs.GetInt(SetupVersionKey, 0) >= 1)
        {
            return;
        }

        Setup();
    }

    private static void Setup()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
        Texture2D emission = AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (model == null || albedo == null || emission == null || shader == null)
        {
            Debug.LogError("Goal prefab setup gagal: model, tekstur, atau shader URP Lit tidak ditemukan.");
            return;
        }

        EnsureFolder("Assets/Materials/Goal");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        material.shader = shader;
        material.SetTexture("_BaseMap", albedo);
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_EmissionMap", emission);
        material.SetColor("_EmissionColor", Color.white);
        material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);

        GameObject root = new GameObject("GoalPrefab");
        GameObject visual = Object.Instantiate(model);
        visual.name = "TrigVisual";
        visual.transform.SetParent(root.transform, false);

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }
            renderer.sharedMaterials = materials;
        }

        NormalizeVisual(visual, GoalHeight);

        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = Vector3.up * (GoalHeight * 0.5f);
        collider.height = GoalHeight;
        collider.radius = 0.14f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        if (prefab == null)
        {
            Debug.LogError("Gagal menyimpan GoalPrefab.");
            return;
        }

        EditorPrefs.SetInt(SetupVersionKey, 1);
        Debug.Log("GoalPrefab sekarang menggunakan model trig.fbx dengan tekstur albedo dan emission.");
    }

    private static void NormalizeVisual(GameObject visual, float targetHeight)
    {
        if (!TryGetBounds(visual, out Bounds bounds) || bounds.size.y <= 0.0001f)
        {
            Debug.LogError("Tidak dapat membaca ukuran model trig.fbx.");
            return;
        }

        visual.transform.localScale *= targetHeight / bounds.size.y;
        if (TryGetBounds(visual, out bounds))
        {
            visual.transform.position -= Vector3.up * bounds.min.y;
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

            EncapsulateBounds(filter.transform, filter.sharedMesh.bounds, ref bounds, ref hasBounds);
        }

        foreach (SkinnedMeshRenderer renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Bounds localBounds = renderer.sharedMesh != null ? renderer.sharedMesh.bounds : renderer.localBounds;
            EncapsulateBounds(renderer.transform, localBounds, ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private static void EncapsulateBounds(Transform transform, Bounds localBounds, ref Bounds bounds, ref bool hasBounds)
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

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string name = Path.GetFileName(folder);
        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }
        AssetDatabase.CreateFolder(parent, name);
    }
}
