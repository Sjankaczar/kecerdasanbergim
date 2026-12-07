using System.Collections.Generic;
using MonsterConqueror.PCG;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Builds the first low-poly broadleaf tree for the Goblin biome.</summary>
[InitializeOnLoad]
public static class GoblinTreeAssetFactory
{
    private const string Root = "Assets/Art/Biomes/Goblin/Trees";
    private const string Meshes = Root + "/Models";
    private const string Materials = Root + "/Materials";
    private const string Prefabs = "Assets/Prefabs/Biomes/Goblin/Nature";
    private const string PrefabPath = Prefabs + "/Goblin_Tree_01_Broadleaf.prefab";
    private const string RevisionKey = "GoblinTreeAssetFactory.Revision";
    private const int Revision = 3;

    static GoblinTreeAssetFactory()
    {
        EditorApplication.delayCall += EnsureFirstTreeExists;
    }

    private static void EnsureFirstTreeExists()
    {
        if (!EditorApplication.isCompiling && !EditorApplication.isUpdating &&
            (EditorPrefs.GetInt(RevisionKey, 0) < Revision ||
             AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null))
            Generate();
    }

    [MenuItem("Monster Conqueror/Goblin/Generate Tree 01 - Broadleaf")]
    public static void Generate()
    {
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Biomes");
        EnsureFolder("Assets/Art/Biomes/Goblin");
        EnsureFolder(Root);
        EnsureFolder(Meshes);
        EnsureFolder(Materials);
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Biomes");
        EnsureFolder("Assets/Prefabs/Biomes/Goblin");
        EnsureFolder(Prefabs);

        Mesh trunkMesh = SaveMesh("Goblin_Tree_01_Branches", BuildTreeBranches());
        Mesh crownMesh = SaveMesh("Goblin_Tree_01_FoliageClump", BuildFacetedBlob());
        Material bark = GetMaterial("Goblin_Tree_Bark", new Color32(111, 66, 43, 255));
        Material leaf = GetMaterial("Goblin_Tree_Leaf", new Color32(151, 184, 58, 255));
        Material leafLight = GetMaterial("Goblin_Tree_Leaf_Light", new Color32(177, 203, 73, 255));
        Material leafDark = GetMaterial("Goblin_Tree_Leaf_Shadow", new Color32(119, 154, 48, 255));

        GameObject root = new GameObject("Goblin_Tree_01_Broadleaf");
        try
        {
            AddPart(root.transform, "Angular_Branching_Trunk", trunkMesh, bark,
                Vector3.zero, Vector3.one);

            // A broad, closed core stays visible behind the overlapping lobes,
            // so small gaps between clumps never read as holes in the canopy.
            AddPart(root.transform, "Crown_Continuous_Core", crownMesh, leaf,
                new Vector3(0f, 3.82f, 0f), new Vector3(1.42f, 0.66f, 0.90f));
            AddPart(root.transform, "Crown_Left_Lobe", crownMesh, leafLight,
                new Vector3(-0.82f, 3.94f, 0.02f), new Vector3(0.91f, 0.61f, 0.78f));
            AddPart(root.transform, "Crown_Right_Lobe", crownMesh, leaf,
                new Vector3(0.78f, 3.94f, -0.02f), new Vector3(0.88f, 0.60f, 0.76f));
            AddPart(root.transform, "Crown_Top_Lobe", crownMesh, leafLight,
                new Vector3(0.02f, 4.18f, 0f), new Vector3(0.83f, 0.47f, 0.72f));
            AddPart(root.transform, "Crown_Underside_Shade", crownMesh, leafDark,
                new Vector3(-0.06f, 3.52f, 0.02f), new Vector3(1.02f, 0.39f, 0.72f));
            AddPart(root.transform, "Crown_Side_Cluster", crownMesh, leafLight,
                new Vector3(1.37f, 3.57f, 0.02f), new Vector3(0.48f, 0.35f, 0.43f));

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1.24f, 0f);
            collider.radius = 0.27f;
            collider.height = 2.48f;
            collider.direction = 1;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new System.InvalidOperationException("Could not save Goblin broadleaf tree prefab.");

            GoblinBiomeConfig config = AssetDatabase.LoadAssetAtPath<GoblinBiomeConfig>(
                "Assets/Resources/GoblinBiomeConfig.asset");
            if (config != null)
            {
                config.treePrefab = prefab;
                EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorPrefs.SetInt(RevisionKey, Revision);
            Debug.Log($"[GoblinTreeAssetFactory] Created {PrefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void AddPart(Transform parent, string name, Mesh mesh, Material material,
        Vector3 position, Vector3 scale)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }

    private static Mesh BuildTreeBranches()
    {
        var builder = new MeshBuilder();
        // Gnarled trunk with an irregular, low-poly branching crown.
        builder.Branch(new Vector3(0f, 0f, 0f), new Vector3(-0.08f, 1.25f, 0.02f), 0.25f, 0.19f);
        builder.Branch(new Vector3(-0.08f, 1.20f, 0.02f), new Vector3(0.13f, 2.30f, -0.02f), 0.19f, 0.14f);
        builder.Branch(new Vector3(0.13f, 2.22f, -0.02f), new Vector3(-0.02f, 3.02f, 0.02f), 0.14f, 0.10f);
        builder.Branch(new Vector3(-0.04f, 1.18f, 0.01f), new Vector3(-0.56f, 1.92f, 0.02f), 0.16f, 0.11f);
        builder.Branch(new Vector3(-0.56f, 1.92f, 0.02f), new Vector3(-0.92f, 2.78f, 0.04f), 0.11f, 0.07f);
        builder.Branch(new Vector3(0.04f, 1.55f, 0f), new Vector3(0.66f, 2.10f, -0.03f), 0.14f, 0.09f);
        builder.Branch(new Vector3(0.66f, 2.10f, -0.03f), new Vector3(0.94f, 2.80f, 0.02f), 0.09f, 0.065f);
        builder.Branch(new Vector3(0.10f, 2.18f, -0.02f), new Vector3(-0.40f, 2.78f, -0.08f), 0.095f, 0.06f);
        builder.Branch(new Vector3(0.14f, 2.45f, 0f), new Vector3(0.54f, 2.92f, 0.06f), 0.08f, 0.055f);
        return builder.ToMesh("Goblin_Tree_01_Branches");
    }

    private static Mesh BuildFacetedBlob()
    {
        const int latitude = 8;
        const int longitude = 14;
        var builder = new MeshBuilder();
        Vector3 Point(int row, int col)
        {
            float v = row / (float)latitude;
            float phi = Mathf.PI * v;
            float theta = Mathf.PI * 2f * col / longitude;
            float wobble = 1f + 0.035f * Mathf.Sin(theta * 3f + row * 1.7f) * Mathf.Sin(phi * 2f);
            return new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * wobble,
                Mathf.Cos(phi) * (1f + 0.02f * Mathf.Sin(theta * 2f)),
                Mathf.Sin(phi) * Mathf.Sin(theta) * wobble);
        }

        for (int row = 0; row < latitude; row++)
        for (int col = 0; col < longitude; col++)
        {
            Vector3 a = Point(row, col);
            Vector3 b = Point(row, col + 1);
            Vector3 c = Point(row + 1, col + 1);
            Vector3 d = Point(row + 1, col);
            builder.Triangle(a, b, c);
            builder.Triangle(a, c, d);
        }
        return builder.ToMesh("Goblin_Tree_01_FoliageClump");
    }

    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = $"{Meshes}/{name}.asset";
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = $"{Materials}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new System.InvalidOperationException("No Lit shader is available.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 center = (a + b + c) / 3f;
            if (Vector3.Dot(normal, center) < 0f) (b, c) = (c, b);
            int first = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
        }

        public void Branch(Vector3 start, Vector3 end, float r0, float r1)
        {
            const int sides = 8;
            Vector3 direction = (end - start).normalized;
            Vector3 axis = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(direction, axis).normalized;
            Vector3 v = Vector3.Cross(direction, u).normalized;
            Vector3[] low = new Vector3[sides];
            Vector3[] high = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = 2f * Mathf.PI * i / sides;
                Vector3 radial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                low[i] = start + radial * r0;
                high[i] = end + radial * r1;
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Triangle(low[i], low[next], high[next]);
                Triangle(low[i], high[next], high[i]);
                Triangle(start, low[next], low[i]);
                Triangle(end, high[i], high[next]);
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
