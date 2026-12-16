using System;
using System.Collections.Generic;
using MonsterConqueror.PCG;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Generates the desert / canyon goblin visual kit procedurally: faceted sandstone
/// rocks & cliffs, dead trees, cacti, dry bushes, bones, banners, campfires and
/// watchtower, plus their URP Lit materials. Also wires them into GoblinBiomeConfig.
/// </summary>
public static class GoblinDesertAssetFactory
{
    private const string ArtRoot = "Assets/Art/Biomes/Goblin/Desert";
    private const string MeshesFolder = ArtRoot + "/Meshes";
    private const string MaterialsFolder = ArtRoot + "/Materials";
    private const string PrefabsRoot = "Assets/Prefabs/Biomes/Goblin/Desert";
    private const string NatureFolder = PrefabsRoot + "/Nature";
    private const string PropsFolder = PrefabsRoot + "/Props";
    private const string SettlementsFolder = PrefabsRoot + "/Settlements";
    private const string ConfigPath = "Assets/Resources/GoblinBiomeConfig.asset";

    private static readonly Color SandColor = new Color(0.84f, 0.68f, 0.44f, 1f);
    private static readonly Color ScrubColor = new Color(0.62f, 0.48f, 0.31f, 1f);
    private static readonly Color RampDirtColor = new Color(0.47f, 0.34f, 0.22f, 1f);
    private static readonly Color RockLight = new Color(0.78f, 0.64f, 0.47f, 1f);
    private static readonly Color RockMid = new Color(0.62f, 0.49f, 0.35f, 1f);
    private static readonly Color RockDark = new Color(0.43f, 0.33f, 0.25f, 1f);
    private static readonly Color WoodColor = new Color(0.33f, 0.23f, 0.16f, 1f);
    private static readonly Color WoodLight = new Color(0.47f, 0.34f, 0.22f, 1f);
    private static readonly Color BoneColor = new Color(0.87f, 0.82f, 0.69f, 1f);
    private static readonly Color CactusColor = new Color(0.40f, 0.53f, 0.28f, 1f);
    private static readonly Color CactusLight = new Color(0.50f, 0.62f, 0.35f, 1f);
    private static readonly Color DryGrassColor = new Color(0.55f, 0.44f, 0.25f, 1f);
    private static readonly Color BannerColor = new Color(0.58f, 0.15f, 0.12f, 1f);
    private static readonly Color EmberColor = new Color(1.0f, 0.42f, 0.10f, 1f);
    private static readonly Color ThatchColor = new Color(0.62f, 0.47f, 0.28f, 1f);
    private static readonly Color DarkStoneColor = new Color(0.36f, 0.30f, 0.24f, 1f);

    private static Material matRockLight, matRockMid, matRockDark, matWood, matWoodLight, matBone,
        matCactus, matCactusLight, matDryGrass, matBanner, matEmber, matThatch, matDarkStone;

    [MenuItem("Monster Conqueror/Goblin/Generate Desert Environment Assets")]
    public static void EnsureDesertAssets()
    {
        EnsureFolders();
        EnsureReadableModel("Assets/Prefabs/Biomes/Goblin/Settlements/Goblin Fence/GoblinFence_Optimized.obj");
        CreateMaterials();

        Mesh rockSmallMesh = SaveMesh(BuildRockMesh("GoblinDesertRockSmall", 11, new Vector3(0.52f, 0.40f, 0.47f), 0.34f), "GoblinDesertRockSmall");
        Mesh rockMidMesh = SaveMesh(BuildRockMesh("GoblinDesertRockMid", 23, new Vector3(0.95f, 0.72f, 0.86f), 0.36f), "GoblinDesertRockMid");
        Mesh rockLargeMesh = SaveMesh(BuildRockMesh("GoblinDesertRockLarge", 37, new Vector3(1.45f, 1.05f, 1.30f), 0.38f), "GoblinDesertRockLarge");
        Mesh cliffMeshA = SaveMesh(BuildRockMesh("GoblinDesertCliffA", 47, new Vector3(2.1f, 2.7f, 1.5f), 0.34f), "GoblinDesertCliffA");
        Mesh cliffMeshB = SaveMesh(BuildRockMesh("GoblinDesertCliffB", 59, new Vector3(1.6f, 2.25f, 2.0f), 0.36f), "GoblinDesertCliffB");

        Mesh bushMesh = SaveMesh(BuildBushMesh("GoblinDesertBush", 71), "GoblinDesertBush");

        GameObject rock01 = CreateRockPrefab("Goblin_DesertRock_01", rockSmallMesh, matRockMid, false, true, NatureFolder);
        GameObject rock02 = CreateRockPrefab("Goblin_DesertRock_02", rockMidMesh, matRockLight, true, false, NatureFolder);
        GameObject rock03 = CreateRockPrefab("Goblin_DesertRock_03", rockLargeMesh, matRockMid, true, false, NatureFolder);
        GameObject cliff01 = CreateRockPrefab("Goblin_DesertCliff_01", cliffMeshA, matRockMid, true, false, NatureFolder);
        GameObject cliff02 = CreateRockPrefab("Goblin_DesertCliff_02", cliffMeshB, matRockLight, true, false, NatureFolder);

        GameObject cactus01 = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Biomes/Goblin/Nature/Goblin Cactus.prefab");
        GameObject[] natureTrees =
        {
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Biomes/Goblin/Nature/Goblin Tree 3.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Biomes/Goblin/Nature/Goblin Tree 4.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Biomes/Goblin/Nature/20261208090933_7a5cd58c/ced942f938d7109ba9b21fba1669851c.obj")
        };
        GameObject bush01 = CreateBushPrefab("Goblin_DesertBush_01", bushMesh);

        GameObject bones01 = CreateBonesPrefab("Goblin_Bones_01");
        GameObject banner01 = CreateBannerPrefab("Goblin_Banner_01");
        GameObject campfire01 = CreateCampfirePrefab("Goblin_Campfire_01");
        GameObject brazier01 = CreateBrazierPrefab("Goblin_Brazier_01");
        GameObject watchtower01 = CreateWatchtowerPrefab("Goblin_Watchtower_01");

        ApplyConfig(
            new[] { rock01, rock02, rock03 },
            new[] { cliff01, cliff02 },
            new[] { cactus01 },
            new[] { bush01 },
            new[] { bones01 },
            natureTrees,
            campfire01, banner01, watchtower01, brazier01);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GoblinDesertAssetFactory] Desert environment assets generated and wired into GoblinBiomeConfig.");
    }

    private static void EnsureReadableModel(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer != null && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Biomes");
        EnsureFolder("Assets/Art/Biomes/Goblin");
        EnsureFolder(ArtRoot);
        EnsureFolder(MeshesFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Biomes");
        EnsureFolder("Assets/Prefabs/Biomes/Goblin");
        EnsureFolder(PrefabsRoot);
        EnsureFolder(NatureFolder);
        EnsureFolder(PropsFolder);
        EnsureFolder(SettlementsFolder);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static void CreateMaterials()
    {
        matRockLight = GetOrCreateMaterial("Mat_GoblinDesert_RockLight", RockLight, false);
        matRockMid = GetOrCreateMaterial("Mat_GoblinDesert_RockMid", RockMid, false);
        matRockDark = GetOrCreateMaterial("Mat_GoblinDesert_RockDark", RockDark, false);
        matWood = GetOrCreateMaterial("Mat_GoblinDesert_Wood", WoodColor, false);
        matWoodLight = GetOrCreateMaterial("Mat_GoblinDesert_WoodLight", WoodLight, false);
        matBone = GetOrCreateMaterial("Mat_GoblinDesert_Bone", BoneColor, false);
        matCactus = GetOrCreateMaterial("Mat_GoblinDesert_Cactus", CactusColor, false);
        matCactusLight = GetOrCreateMaterial("Mat_GoblinDesert_CactusLight", CactusLight, false);
        matDryGrass = GetOrCreateMaterial("Mat_GoblinDesert_DryGrass", DryGrassColor, false);
        matBanner = GetOrCreateMaterial("Mat_GoblinDesert_Banner", BannerColor, false);
        matEmber = GetOrCreateMaterial("Mat_GoblinDesert_Ember", EmberColor, true);
        matThatch = GetOrCreateMaterial("Mat_GoblinDesert_Thatch", ThatchColor, false);
        matDarkStone = GetOrCreateMaterial("Mat_GoblinDesert_DarkStone", DarkStoneColor, false);
    }

    private static Material GetOrCreateMaterial(string fileName, Color color, bool emissive)
    {
        string path = MaterialsFolder + "/" + fileName + ".mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = fileName };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.shader = shader;
        }

        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (emissive)
        {
            Color emission = new Color(color.r * 2.2f, color.g * 1.4f, color.b * 0.6f, 1f);
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
        }
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        mesh.name = name;
        string path = MeshesFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Mesh BuildRockMesh(string name, int seed, Vector3 scale, float roughness)
    {
        System.Random rng = new System.Random(seed);
        int rows = 6;
        int cols = 9;
        Vector3[,] pts = new Vector3[rows + 1, cols];
        for (int r = 0; r <= rows; r++)
        {
            float phi = Mathf.PI * r / rows;
            float y = Mathf.Cos(phi);
            float ringRadius = Mathf.Sin(phi);
            float poleNoise = 0.94f;
            for (int c = 0; c < cols; c++)
            {
                float theta = Mathf.PI * 2f * c / cols;
                float noise = (r == 0 || r == rows)
                    ? poleNoise
                    : 0.78f + (float)rng.NextDouble() * roughness;
                Vector3 p = new Vector3(
                    ringRadius * Mathf.Cos(theta),
                    y,
                    ringRadius * Mathf.Sin(theta)) * noise;
                p = new Vector3(p.x * scale.x, p.y * scale.y, p.z * scale.z);
                pts[r, c] = p;
            }
        }

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int cn = (c + 1) % cols;
                AddOutwardTriangle(vertices, triangles, pts[r, c], pts[r + 1, c], pts[r + 1, cn], Vector3.zero);
                AddOutwardTriangle(vertices, triangles, pts[r, c], pts[r + 1, cn], pts[r, cn], Vector3.zero);
            }
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddOutwardTriangle(List<Vector3> vertices, List<int> triangles,
        Vector3 a, Vector3 b, Vector3 c, Vector3 referenceCenter)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);
        if (normal.sqrMagnitude < 1e-10f) return;
        Vector3 centroid = (a + b + c) / 3f;
        if (Vector3.Dot(normal, centroid - referenceCenter) < 0f)
        {
            Vector3 tmp = b;
            b = c;
            c = tmp;
        }
        int index = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
    }

    private static Mesh BuildDeadTreeMesh(string name, int variant)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        System.Random rng = new System.Random(103 + variant * 17);

        Vector3 p0 = Vector3.zero;
        Vector3 p1 = new Vector3(0.14f, 1.15f, 0.03f);
        Vector3 p2 = new Vector3(-0.10f + (variant == 1 ? -0.08f : 0f), 2.15f, 0.10f);
        Vector3 p3 = new Vector3(0.20f + (variant == 1 ? 0.05f : 0f), 2.95f, 0.04f);
        Vector3 p4 = new Vector3(0.33f, 3.45f, 0.12f);
        AppendCylinder(vertices, triangles, p0, p1, 0.25f, 0.20f, 6);
        AppendCylinder(vertices, triangles, p1, p2, 0.20f, 0.15f, 6);
        AppendCylinder(vertices, triangles, p2, p3, 0.15f, 0.10f, 5);
        AppendCylinder(vertices, triangles, p3, p4, 0.10f, 0.04f, 5);

        Vector3 b1 = new Vector3(-0.95f, 2.78f, 0.28f);
        Vector3 b2 = new Vector3(-1.38f, 3.12f, 0.42f);
        AppendCylinder(vertices, triangles, p2, b1, 0.11f, 0.055f, 5);
        AppendCylinder(vertices, triangles, b1, b2, 0.055f, 0.018f, 5);

        Vector3 b3 = new Vector3(0.92f, 3.34f, -0.12f);
        Vector3 b4 = new Vector3(1.32f, 3.78f, -0.24f);
        AppendCylinder(vertices, triangles, p3, b3, 0.095f, 0.045f, 5);
        AppendCylinder(vertices, triangles, b3, b4, 0.045f, 0.015f, 5);

        Vector3 b5 = new Vector3(0.55f + (variant == 1 ? -0.25f : 0.05f), 2.62f, -0.48f);
        AppendCylinder(vertices, triangles, p2, b5, 0.085f, 0.025f, 5);

        if (variant == 1)
        {
            Vector3 b6 = new Vector3(-0.55f, 1.75f, -0.32f);
            AppendCylinder(vertices, triangles, p1, b6, 0.075f, 0.022f, 5);
        }
        else
        {
            Vector3 b6 = new Vector3(0.58f, 1.65f, 0.34f);
            AppendCylinder(vertices, triangles, p1, b6, 0.07f, 0.02f, 5);
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AppendCylinder(List<Vector3> vertices, List<int> triangles,
        Vector3 a, Vector3 b, float radiusA, float radiusB, int sides)
    {
        Vector3 axis = b - a;
        if (axis.sqrMagnitude < 1e-8f) return;
        Vector3 dir = axis.normalized;
        Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(dir, up).normalized;
        Vector3 forward = Vector3.Cross(right, dir).normalized;
        Vector3 mid = (a + b) * 0.5f;

        Vector3[] ringA = new Vector3[sides];
        Vector3[] ringB = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float angle = Mathf.PI * 2f * i / sides;
            Vector3 radial = Mathf.Cos(angle) * right + Mathf.Sin(angle) * forward;
            ringA[i] = a + radial * radiusA;
            ringB[i] = b + radial * radiusB;
        }

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            AddOutwardTriangle(vertices, triangles, ringA[i], ringB[i], ringB[next], mid);
            AddOutwardTriangle(vertices, triangles, ringA[i], ringB[next], ringA[next], mid);
            AddOutwardTriangle(vertices, triangles, a, ringA[next], ringA[i], a - dir);
            AddOutwardTriangle(vertices, triangles, b, ringB[i], ringB[next], b + dir);
        }
    }

    private static Mesh BuildBushMesh(string name, int seed)
    {
        System.Random rng = new System.Random(seed);
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        int blades = 11;
        for (int b = 0; b < blades; b++)
        {
            float angle = Mathf.PI * 2f * b / blades + (float)rng.NextDouble() * 0.5f;
            float radius = 0.10f + (float)rng.NextDouble() * 0.24f;
            float height = 0.38f + (float)rng.NextDouble() * 0.36f;
            float width = 0.08f + (float)rng.NextDouble() * 0.06f;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * width;
            Vector3 basePos = outward * radius * 0.35f;
            Vector3 mid = basePos + outward * radius + Vector3.up * (height * 0.55f);
            Vector3 tip = basePos + outward * radius * 1.45f + Vector3.up * height;
            Vector3 left = side;
            AddDoubleSidedTri(vertices, triangles, basePos - left, basePos + left, mid);
            AddDoubleSidedTri(vertices, triangles, mid - left * 0.65f, mid + left * 0.65f, tip);
        }

        Mesh mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddDoubleSidedTri(List<Vector3> vertices, List<int> triangles,
        Vector3 a, Vector3 b, Vector3 c)
    {
        int i = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(i);
        triangles.Add(i + 1);
        triangles.Add(i + 2);
        int j = vertices.Count;
        vertices.Add(a);
        vertices.Add(c);
        vertices.Add(b);
        triangles.Add(j);
        triangles.Add(j + 1);
        triangles.Add(j + 2);
    }

    private static GameObject CreateRockPrefab(string prefabName, Mesh mesh, Material material,
        bool addCollider, bool ignoreNavMesh, string folder)
    {
        GameObject go = new GameObject(prefabName);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        if (addCollider)
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        if (ignoreNavMesh)
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, folder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateTreePrefab(string prefabName, Mesh mesh)
    {
        GameObject go = new GameObject(prefabName);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = matWood;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return SavePrefab(go, NatureFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateCactusPrefab(string prefabName, int variant)
    {
        GameObject go = new GameObject(prefabName);
        Material body = matCactus;
        Material light = matCactusLight;

        AddPrimitive(go, PrimitiveType.Cylinder, "Trunk", body, new Vector3(0f, 1.35f, 0f),
            new Vector3(0.40f, 1.35f, 0.40f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "TrunkTop", light, new Vector3(0f, 2.72f, 0f),
            new Vector3(0.38f, 0.30f, 0.38f), Quaternion.identity);

        AddPrimitive(go, PrimitiveType.Cylinder, "ArmA_Joint", body, new Vector3(0.40f, 1.55f, 0.05f),
            new Vector3(0.22f, 0.24f, 0.22f), Quaternion.Euler(0f, 0f, 90f));
        AddPrimitive(go, PrimitiveType.Cylinder, "ArmA", body, new Vector3(0.62f, 2.05f, 0.05f),
            new Vector3(0.26f, 0.58f, 0.26f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "ArmATop", light, new Vector3(0.62f, 2.64f, 0.05f),
            new Vector3(0.25f, 0.20f, 0.25f), Quaternion.identity);

        if (variant == 1)
        {
            AddPrimitive(go, PrimitiveType.Cylinder, "ArmB_Joint", body, new Vector3(-0.34f, 0.98f, -0.08f),
                new Vector3(0.20f, 0.20f, 0.20f), Quaternion.Euler(0f, 0f, 90f));
            AddPrimitive(go, PrimitiveType.Cylinder, "ArmB", body, new Vector3(-0.55f, 1.38f, -0.08f),
                new Vector3(0.23f, 0.42f, 0.23f), Quaternion.identity);
            AddPrimitive(go, PrimitiveType.Sphere, "ArmBTop", light, new Vector3(-0.55f, 1.81f, -0.08f),
                new Vector3(0.22f, 0.18f, 0.22f), Quaternion.identity);
        }

        CapsuleCollider collider = go.AddComponent<CapsuleCollider>();
        collider.radius = 0.42f;
        collider.height = 2.8f;
        collider.center = new Vector3(0f, 1.4f, 0f);
        return SavePrefab(go, NatureFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateBushPrefab(string prefabName, Mesh mesh)
    {
        GameObject go = new GameObject(prefabName);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = matDryGrass;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, NatureFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateBonesPrefab(string prefabName)
    {
        GameObject go = new GameObject(prefabName);
        AddPrimitive(go, PrimitiveType.Cylinder, "BoneLong_A", matBone, new Vector3(0.1f, 0.10f, 0.05f),
            new Vector3(0.08f, 0.48f, 0.08f), Quaternion.Euler(0f, 25f, 90f));
        AddPrimitive(go, PrimitiveType.Cylinder, "BoneLong_B", matBone, new Vector3(-0.15f, 0.09f, -0.12f),
            new Vector3(0.07f, 0.36f, 0.07f), Quaternion.Euler(0f, -35f, 90f));
        AddPrimitive(go, PrimitiveType.Sphere, "Skull", matBone, new Vector3(0.32f, 0.20f, -0.05f),
            new Vector3(0.28f, 0.25f, 0.30f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "Jaw", matBone, new Vector3(0.32f, 0.08f, 0.10f),
            new Vector3(0.16f, 0.08f, 0.14f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "SkullSocketL", matDarkStone, new Vector3(0.24f, 0.24f, 0.14f),
            new Vector3(0.06f, 0.06f, 0.04f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "SkullSocketR", matDarkStone, new Vector3(0.40f, 0.24f, 0.14f),
            new Vector3(0.06f, 0.06f, 0.04f), Quaternion.identity);
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, PropsFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateBannerPrefab(string prefabName)
    {
        GameObject go = new GameObject(prefabName);
        AddPrimitive(go, PrimitiveType.Cylinder, "Pole", matWood, new Vector3(0f, 1.8f, 0f),
            new Vector3(0.12f, 1.8f, 0.12f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cylinder, "Crossbar", matWood, new Vector3(0.42f, 3.35f, 0f),
            new Vector3(0.09f, 0.48f, 0.09f), Quaternion.Euler(0f, 0f, 90f));
        AddPrimitive(go, PrimitiveType.Cube, "Cloth", matBanner, new Vector3(0.52f, 2.70f, 0f),
            new Vector3(0.95f, 1.30f, 0.05f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "ClothTrim", matWoodLight, new Vector3(0.52f, 3.30f, 0f),
            new Vector3(1.02f, 0.08f, 0.08f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "Finial", matDarkStone, new Vector3(0f, 3.62f, 0f),
            new Vector3(0.16f, 0.18f, 0.16f), Quaternion.identity);
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, PropsFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateCampfirePrefab(string prefabName)
    {
        GameObject go = new GameObject(prefabName);
        for (int i = 0; i < 6; i++)
        {
            float angle = Mathf.PI * 2f * i / 6f;
            Vector3 p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.58f;
            p.y = 0.08f;
            AddPrimitive(go, PrimitiveType.Sphere, "RingRock_" + i, matDarkStone, p,
                new Vector3(0.24f, 0.18f, 0.22f), Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f));
        }
        AddPrimitive(go, PrimitiveType.Cylinder, "Log_A", matWood, new Vector3(0f, 0.20f, 0f),
            new Vector3(0.12f, 0.52f, 0.12f), Quaternion.Euler(0f, 20f, 90f));
        AddPrimitive(go, PrimitiveType.Cylinder, "Log_B", matWood, new Vector3(0f, 0.22f, 0f),
            new Vector3(0.11f, 0.50f, 0.11f), Quaternion.Euler(0f, -35f, 90f));
        AddPrimitive(go, PrimitiveType.Cylinder, "Log_C", matWood, new Vector3(0f, 0.26f, 0f),
            new Vector3(0.10f, 0.44f, 0.10f), Quaternion.Euler(35f, 0f, 0f));
        AddPrimitive(go, PrimitiveType.Sphere, "Flame", matEmber, new Vector3(0f, 0.62f, 0f),
            new Vector3(0.32f, 0.52f, 0.32f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "EmberCore", matEmber, new Vector3(0f, 0.48f, 0f),
            new Vector3(0.20f, 0.26f, 0.20f), Quaternion.identity);
        AddFireLight(go);
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, PropsFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject CreateBrazierPrefab(string prefabName)
    {
        GameObject go = new GameObject(prefabName);
        for (int i = 0; i < 3; i++)
        {
            float angle = Mathf.PI * 2f * i / 3f;
            Vector3 p = new Vector3(Mathf.Cos(angle), 0.55f, Mathf.Sin(angle)) * 0.28f;
            AddPrimitive(go, PrimitiveType.Cylinder, "Leg_" + i, matDarkStone, p,
                new Vector3(0.16f, 0.55f, 0.16f), Quaternion.identity);
        }
        AddPrimitive(go, PrimitiveType.Cylinder, "Bowl", matDarkStone, new Vector3(0f, 1.16f, 0f),
            new Vector3(0.78f, 0.16f, 0.78f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "BowlRim", matRockDark, new Vector3(0f, 1.30f, 0f),
            new Vector3(0.92f, 0.10f, 0.92f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Sphere, "Flame", matEmber, new Vector3(0f, 1.58f, 0f),
            new Vector3(0.42f, 0.52f, 0.42f), Quaternion.identity);
        AddFireLight(go);
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return SavePrefab(go, PropsFolder + "/" + prefabName + ".prefab");
    }

    private static void AddFireLight(GameObject root)
    {
        Light light = root.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.30f, 1f);
        light.intensity = 2.2f;
        light.range = 8f;
        light.shadows = LightShadows.None;
        light.transform.localPosition = new Vector3(0f, 1f, 0f);
    }

    private static GameObject CreateWatchtowerPrefab(string prefabName)
    {
        GameObject go = new GameObject(prefabName);
        Vector3[] legPositions =
        {
            new Vector3(-0.75f, 0f, -0.75f),
            new Vector3(0.75f, 0f, -0.75f),
            new Vector3(-0.75f, 0f, 0.75f),
            new Vector3(0.75f, 0f, 0.75f)
        };
        for (int i = 0; i < legPositions.Length; i++)
        {
            AddPrimitive(go, PrimitiveType.Cylinder, "Leg_" + i, matWood,
                legPositions[i] + new Vector3(0f, 1.8f, 0f), new Vector3(0.18f, 1.8f, 0.18f),
                Quaternion.Euler(legPositions[i].z * 3f, 0f, -legPositions[i].x * 3f));
        }
        AddPrimitive(go, PrimitiveType.Cube, "Platform", matWoodLight, new Vector3(0f, 3.55f, 0f),
            new Vector3(2.2f, 0.18f, 2.2f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "PlatformLower", matWood, new Vector3(0f, 2.55f, 0f),
            new Vector3(1.6f, 0.12f, 1.6f), Quaternion.identity);
        for (int i = 0; i < 4; i++)
        {
            float sx = (i == 0 || i == 1) ? -1f : 1f;
            float sz = (i < 2) ? -1f : 1f;
            AddPrimitive(go, PrimitiveType.Cylinder, "RailPost_" + i, matWood,
                new Vector3(sx * 0.98f, 4.15f, sz * 0.98f), new Vector3(0.11f, 0.68f, 0.11f),
                Quaternion.identity);
        }
        AddPrimitive(go, PrimitiveType.Cube, "RailFront", matWoodLight, new Vector3(0f, 4.10f, -1.02f),
            new Vector3(2.1f, 0.10f, 0.10f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "RailBack", matWoodLight, new Vector3(0f, 4.10f, 1.02f),
            new Vector3(2.1f, 0.10f, 0.10f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "RailLeft", matWoodLight, new Vector3(-1.02f, 4.10f, 0f),
            new Vector3(0.10f, 0.10f, 2.1f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "RailRight", matWoodLight, new Vector3(1.02f, 4.10f, 0f),
            new Vector3(0.10f, 0.10f, 2.1f), Quaternion.identity);
        for (int i = 0; i < 4; i++)
        {
            float sx = (i == 0 || i == 1) ? -1f : 1f;
            float sz = (i < 2) ? -1f : 1f;
            AddPrimitive(go, PrimitiveType.Cylinder, "RoofPost_" + i, matWood,
                new Vector3(sx * 0.98f, 4.85f, sz * 0.98f), new Vector3(0.10f, 0.55f, 0.10f),
                Quaternion.identity);
        }
        AddPrimitive(go, PrimitiveType.Cube, "Roof", matThatch, new Vector3(0f, 5.45f, 0f),
            new Vector3(2.6f, 0.20f, 2.6f), Quaternion.identity);
        AddPrimitive(go, PrimitiveType.Cube, "RoofPeak", matThatch, new Vector3(0f, 5.78f, 0f),
            new Vector3(1.5f, 0.34f, 1.5f), Quaternion.Euler(0f, 45f, 0f));
        for (int i = 0; i < 2; i++)
        {
            AddPrimitive(go, PrimitiveType.Cylinder, "LadderRail_" + i, matWood,
                new Vector3(-0.24f + i * 0.48f, 1.85f, -1.08f), new Vector3(0.09f, 1.85f, 0.09f),
                Quaternion.identity);
        }
        for (int i = 0; i < 4; i++)
        {
            AddPrimitive(go, PrimitiveType.Cylinder, "LadderRung_" + i, matWoodLight,
                new Vector3(0f, 0.5f + i * 0.8f, -1.08f), new Vector3(0.06f, 0.25f, 0.06f),
                Quaternion.Euler(0f, 0f, 90f));
        }

        BoxCollider collider = go.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 2.8f, 0f);
        collider.size = new Vector3(2.3f, 5.6f, 2.3f);
        return SavePrefab(go, SettlementsFolder + "/" + prefabName + ".prefab");
    }

    private static GameObject AddPrimitive(GameObject root, PrimitiveType type, string name, Material material,
        Vector3 localPosition, Vector3 localScale, Quaternion localRotation)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.name = name;
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = localRotation;
        go.transform.localScale = localScale;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return go;
    }

    private static GameObject SavePrefab(GameObject root, string path)
    {
        string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(folder);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void ApplyConfig(GameObject[] rocks, GameObject[] cliffs, GameObject[] cacti,
        GameObject[] bushes, GameObject[] bones, GameObject[] deadTrees,
        GameObject campfire, GameObject banner, GameObject watchtower, GameObject brazier)
    {
        GoblinBiomeConfig config = AssetDatabase.LoadAssetAtPath<GoblinBiomeConfig>(ConfigPath);
        if (config == null)
        {
            Debug.LogWarning("[GoblinDesertAssetFactory] GoblinBiomeConfig asset not found.");
            return;
        }

        config.terrainColor = SandColor;
        config.forestFloorColor = ScrubColor;
        config.rampColor = RampDirtColor;
        config.rockPrefabs = rocks;
        config.cliffPrefabs = cliffs;
        config.cactusPrefabs = cacti;
        config.bushPrefabs = bushes;
        config.bonePrefabs = bones;
        config.treePrefabs = deadTrees;
        config.treeScale = 3f;
        config.treeSpacing = 8f;
        config.campfirePrefab = campfire;
        config.bannerPrefab = banner;
        config.watchtowerPrefab = watchtower;
        config.brazierPrefab = brazier;
        config.villageFencePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Biomes/Goblin/Settlements/Goblin Fence.prefab");
        config.rockSpacing = 5f;
        config.cactusSpacing = 11f;
        config.bushSpacing = 3.5f;
        config.boneSpacing = 16f;
        config.cliffSpacing = 22f;
        config.maxScatterSlope = 0.55f;
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }
}
