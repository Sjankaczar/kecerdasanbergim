using System;
using MonsterConqueror.PCG;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Rebuilds Fungi vegetation prefabs from public CC0 mushroom models.</summary>
public static class FungiMushroomAssetFactory
{
    private const string External = "Assets/Art/Biomes/Fungi/External";
    private const string Vegetation = "Assets/Prefabs/Biomes/Fungi/Vegetation";
    private const string ConfigPath = "Assets/Resources/FungiBiomeConfig.asset";

    [MenuItem("Monster Conqueror/Fungi/Refresh CC0 Mushroom Vegetation")]
    public static void Generate()
    {
        GameObject red = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/RedToadstoolMushroom.glb");
        GameObject cartoon = AssetDatabase.LoadAssetAtPath<GameObject>(External + "/CartoonMushroom.glb");
        if (red == null || cartoon == null)
            throw new InvalidOperationException("Wait for both CC0 mushroom GLB files to finish importing before generating vegetation.");

        GameObject[] giant =
        {
            BuildSingle("Fungi_GiantMushroom_01", red, 2.15f, 0f),
            BuildSingle("Fungi_GiantMushroom_02", cartoon, 2.35f, 17f),
            BuildSingle("Fungi_GiantMushroom_03", red, 2.65f, 43f),
            BuildSingle("Fungi_GiantMushroom_04", cartoon, 2.8f, 81f)
        };
        GameObject[] clusters =
        {
            BuildCluster("Fungi_MushroomCluster_01", red, cartoon, 0),
            BuildCluster("Fungi_MushroomCluster_02", cartoon, red, 1),
            BuildCluster("Fungi_MushroomCluster_03", red, cartoon, 2)
        };

        FungiBiomeConfig config = AssetDatabase.LoadAssetAtPath<FungiBiomeConfig>(ConfigPath);
        if (config != null)
        {
            config.giantMushrooms = giant;
            config.mushroomClusters = clusters;
            EditorUtility.SetDirty(config);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FungiMushroomAssetFactory] Rebuilt giant mushrooms and clusters from the CC0 Mint GLB models.");
    }

    private static GameObject BuildSingle(string prefabName, GameObject source, float scale, float yaw)
    {
        GameObject root = new GameObject(prefabName);
        AddModel(root.transform, source, Vector3.zero, scale, yaw);
        return Save(root, prefabName);
    }

    private static GameObject BuildCluster(string prefabName, GameObject first, GameObject second, int variant)
    {
        GameObject root = new GameObject(prefabName);
        Vector3[] offsets = variant switch
        {
            0 => new[] { new Vector3(-0.32f, 0f, -0.05f), new Vector3(0.28f, 0f, 0.06f), new Vector3(0.02f, 0f, 0.36f) },
            1 => new[] { new Vector3(-0.38f, 0f, 0.22f), new Vector3(0.28f, 0f, 0.25f), new Vector3(0f, 0f, -0.28f), new Vector3(0.53f, 0f, -0.05f) },
            _ => new[] { new Vector3(-0.28f, 0f, -0.24f), new Vector3(0.27f, 0f, -0.18f), new Vector3(-0.04f, 0f, 0.32f), new Vector3(0.43f, 0f, 0.35f), new Vector3(-0.48f, 0f, 0.19f) }
        };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject source = i % 2 == 0 ? first : second;
            float scale = 0.36f + ((i + variant) % 3) * 0.09f;
            AddModel(root.transform, source, offsets[i], scale, (i * 73f + variant * 29f) % 360f);
        }
        return Save(root, prefabName);
    }

    private static void AddModel(Transform parent, GameObject source, Vector3 position, float scale, float yaw)
    {
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.transform.SetParent(parent, false);
        model.transform.localPosition = position;
        model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        model.transform.localScale = Vector3.one * scale;
    }

    private static GameObject Save(GameObject root, string prefabName)
    {
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Vegetation}/{prefabName}.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }
}
