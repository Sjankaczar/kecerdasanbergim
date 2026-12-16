using System;
using System.Collections.Generic;
using MonsterConqueror.PCG;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Generates the three stylized Goblin tent/hut assets (Simple Tent, Rounded Hut, Stone Base Hut)
/// using a shared 1D palette texture, single URP Lit material, faceted mesh assets, and prefabs,
/// mirroring the Love Bomb asset pipeline.
/// </summary>
[InitializeOnLoad]
public static class GoblinAssetFactory
{
    private const string ArtRoot = "Assets/Art/Biomes/Goblin";
    private const string ModelsFolder = ArtRoot + "/Models";
    private const string MaterialsFolder = ArtRoot + "/Materials";
    private const string PrefabsFolder = "Assets/Prefabs/Biomes/Goblin/Settlements";
    private const string ConfigPath = "Assets/Resources/GoblinBiomeConfig.asset";
    private const string GeneratorRevisionKey = "GoblinAssetFactory.Revision";
    private const int GeneratorRevision = 4;

    private const string PaletteAssetPath = MaterialsFolder + "/Tex_Goblin_Huts_Palette.asset";
    private const string MaterialAssetPath = MaterialsFolder + "/Mat_Goblin_Huts.mat";
    private static bool scheduled;

    static GoblinAssetFactory()
    {
        if (!scheduled)
        {
            scheduled = true;
            EditorApplication.delayCall += EnsureAssets;
        }
    }

    public static void EnsureAssets()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        // Keep the imported goblintent2 model configured for PCG. Do not regenerate
        // the deleted procedural tent prefabs over this explicit biome assignment.
        GoblinBiomeConfig currentConfig = AssetDatabase.LoadAssetAtPath<GoblinBiomeConfig>(ConfigPath);
        GameObject importedTent = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Biomes/Goblin/Settlements/GoblinTent2/goblintent2.obj");
        if (currentConfig != null && importedTent != null &&
            currentConfig.chieftainHouse == importedTent &&
            currentConfig.villageTents != null && currentConfig.villageTents.Length == 1 &&
            currentConfig.villageTents[0] == importedTent &&
            currentConfig.outpostTents != null && currentConfig.outpostTents.Length == 1 &&
            currentConfig.outpostTents[0] == importedTent)
            return;

        if (EditorPrefs.GetInt(GeneratorRevisionKey, 0) >= GeneratorRevision &&
            currentConfig != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Goblin_Tent_01_Simple.prefab") != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Goblin_Tent_02_Rounded.prefab") != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/Goblin_Tent_03_StoneBase.prefab") != null)
            return;
        Generate();
    }

    private enum Paint
    {
        CanvasOrange,
        CanvasWarm,
        CanvasRust,
        CanvasRose,
        CanvasDarkPatch,
        MantleCream,
        MantleCreamWarm,
        MantleTaupe,
        Timber,
        TimberLight,
        Rope,
        Stone,
        StoneLight,
        StoneDark,
        Leaf,
        LeafLight,
        DirtPad,
        Interior,
        Count
    }

    private static readonly Color32[] Palette =
    {
        new Color32(226, 134, 68, 255),  // CanvasOrange
        new Color32(204, 108, 55, 255),  // CanvasWarm
        new Color32(156, 82, 58, 255),   // CanvasRust
        new Color32(182, 102, 86, 255),  // CanvasRose
        new Color32(118, 70, 58, 255),   // CanvasDarkPatch
        new Color32(242, 210, 182, 255), // MantleCream
        new Color32(222, 184, 152, 255), // MantleCreamWarm
        new Color32(156, 126, 112, 255), // MantleTaupe
        new Color32(122, 78, 59, 255),   // Timber
        new Color32(156, 106, 80, 255),  // TimberLight
        new Color32(94, 64, 50, 255),    // Rope
        new Color32(122, 113, 128, 255), // Stone
        new Color32(150, 140, 157, 255), // StoneLight
        new Color32(93, 85, 99, 255),    // StoneDark
        new Color32(112, 142, 72, 255),  // Leaf
        new Color32(142, 170, 92, 255),  // LeafLight
        new Color32(138, 114, 101, 255), // DirtPad
        new Color32(34, 22, 19, 255)     // Interior
    };

    [MenuItem("Monster Conqueror/Goblin/Generate Tent Hut Assets")]
    public static void Generate()
    {
        EnsureFolder("Assets/Art");
        EnsureFolder("Assets/Art/Biomes");
        EnsureFolder(ArtRoot);
        EnsureFolder(ModelsFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Biomes");
        EnsureFolder("Assets/Prefabs/Biomes/Goblin");
        EnsureFolder(PrefabsFolder);
        EnsureFolder("Assets/Resources");

        Texture2D palette = CreateOrUpdatePalette();
        Material material = CreateOrUpdateMaterial(palette);

        GameObject simplePrefab = CreateHutAsset(
            "Goblin_Tent_01_Simple",
            BuildSimpleTentMesh(),
            material,
            new Vector3(0f, 1.45f, 0f),
            new Vector3(2.90f, 2.90f, 2.90f));

        GameObject roundedPrefab = CreateHutAsset(
            "Goblin_Tent_02_Rounded",
            BuildRoundedHutMesh(),
            material,
            new Vector3(0f, 1.35f, 0f),
            new Vector3(3.55f, 2.70f, 3.35f));

        GameObject stoneBasePrefab = CreateHutAsset(
            "Goblin_Tent_03_StoneBase",
            BuildStoneBaseHutMesh(),
            material,
            new Vector3(0f, 1.45f, 0.12f),
            new Vector3(3.75f, 2.90f, 3.90f));

        GoblinBiomeConfig config = AssetDatabase.LoadAssetAtPath<GoblinBiomeConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GoblinBiomeConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }

        GameObject importedTent = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Biomes/Goblin/Settlements/GoblinTent2/goblintent2.obj");
        GameObject[] settlementTents = importedTent != null
            ? new[] { importedTent }
            : new[] { simplePrefab, roundedPrefab, stoneBasePrefab };

        config.enabled = true;
        config.territoryAreaId = 1;
        config.villageTents = settlementTents;
        config.outpostTents = settlementTents;
        config.chieftainHouse = importedTent != null ? importedTent : stoneBasePrefab;
        config.scaleVariation = 0.1f;
        config.buildingScaleMultiplier = 5f;
        config.treePrefabs = new[]
        {
            AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Biomes/Goblin/Nature/Goblin Tree 3.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Biomes/Goblin/Nature/Goblin Tree 4.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Biomes/Goblin/Nature/20261208090933_7a5cd58c/ced942f938d7109ba9b21fba1669851c.obj")
        };
        config.treeScale = 3f;

        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorPrefs.SetInt(GeneratorRevisionKey, GeneratorRevision);
        Debug.Log("[GoblinAssetFactory] Generated 3 Goblin tent hut meshes, palette, material, prefabs, and GoblinBiomeConfig.");
    }

    private static Texture2D CreateOrUpdatePalette()
    {
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteAssetPath);
        if (existing != null)
            AssetDatabase.DeleteAsset(PaletteAssetPath);

        var texture = new Texture2D(Palette.Length, 1, TextureFormat.RGBA32, false)
        {
            name = "Tex_Goblin_Huts_Palette",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int i = 0; i < Palette.Length; i++)
            texture.SetPixel(i, 0, Palette[i]);

        texture.Apply(false, false);
        AssetDatabase.CreateAsset(texture, PaletteAssetPath);
        return texture;
    }

    private static Material CreateOrUpdateMaterial(Texture2D palette)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null)
            throw new InvalidOperationException("URP Lit shader is unavailable.");

        if (material == null)
        {
            material = new Material(shader) { name = "Mat_Goblin_Huts" };
            AssetDatabase.CreateAsset(material, MaterialAssetPath);
        }
        else
        {
            material.shader = shader;
        }

        material.mainTexture = palette;
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", palette);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.19f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject CreateHutAsset(string assetName, Mesh mesh, Material material,
        Vector3 colliderCenter, Vector3 colliderSize)
    {
        string meshPath = $"{ModelsFolder}/{assetName}.asset";
        Mesh existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (existingMesh != null)
            AssetDatabase.DeleteAsset(meshPath);

        mesh.name = assetName;
        AssetDatabase.CreateAsset(mesh, meshPath);
        Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        string prefabPath = $"{PrefabsFolder}/{assetName}.prefab";
        GameObject root = new GameObject(assetName);
        try
        {
            root.AddComponent<MeshFilter>().sharedMesh = savedMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = colliderCenter;
            collider.size = colliderSize;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (prefab == null)
                throw new InvalidOperationException($"Could not save prefab at {prefabPath}.");
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // =========================================================================
    // VARIANT 1 — SIMPLE TENT
    // Steep conical tipi tent with crossed apex poles, thick timber entrance
    // frame, cream scalloped top mantle, dark interior, base stones & grass.
    // =========================================================================
    private static Mesh BuildSimpleTentMesh()
    {
        var m = new HutMesh();

        // Ground dirt pad extending out the front (+Z) entrance
        AddDirtPad(m, 1.56f, 1.48f, 0.50f, 12, Paint.DirtPad);

        // Conical tent body with doorway opening at +Z
        // Angles in degrees measured from +Z clockwise toward +X (0 = front, 90 = right, 180 = back, 270 = left)
        const int segs = 10;
        const int rings = 4;
        float[] ringY = { 0.02f, 0.95f, 1.92f, 2.95f };
        float[] ringR = { 1.44f, 1.05f, 0.62f, 0.14f };

        Vector3[,] outerPts = new Vector3[rings, segs + 1];
        Vector3[,] innerPts = new Vector3[rings, segs + 1];

        // Doorway occupies angle from -34 deg to +34 deg around +Z (0 deg).
        // We map seg 0 -> +34 deg and seg segs -> 326 deg (-34 deg) so the front wedge is open!
        const float doorHalfDeg = 33f;
        for (int r = 0; r < rings; r++)
        {
            float t = r / (float)(rings - 1);
            for (int s = 0; s <= segs; s++)
            {
                float frac = s / (float)segs;
                float deg = Mathf.Lerp(doorHalfDeg, 360f - doorHalfDeg, frac);
                // Upper rings close slightly inward above the doorway
                if (r >= 2)
                {
                    float closeFactor = r == 2 ? 0.45f : 0.0f;
                    deg = Mathf.Lerp(doorHalfDeg * closeFactor, 360f - doorHalfDeg * closeFactor, frac);
                }

                float rad = deg * Mathf.Deg2Rad;
                // Subtle organic irregularity
                float wobble = 1f + 0.04f * Mathf.Sin(rad * 3f + r * 1.1f);
                float radius = ringR[r] * wobble;
                float x = Mathf.Sin(rad) * radius;
                float z = Mathf.Cos(rad) * radius;
                outerPts[r, s] = new Vector3(x, ringY[r], z);

                float inScale = r == rings - 1 ? 0.65f : 0.90f;
                innerPts[r, s] = new Vector3(x * inScale, Mathf.Max(0.02f, ringY[r] - 0.03f), z * inScale);
            }
        }

        // Build outer canvas & inner dark shell
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                Vector3 a = outerPts[r, s];
                Vector3 b = outerPts[r, s + 1];
                Vector3 c = outerPts[r + 1, s + 1];
                Vector3 d = outerPts[r + 1, s];
                Vector3 center = (a + b + c + d) * 0.25f;
                Vector3 outward = new Vector3(center.x, 0.35f, center.z).normalized;

                Paint p = Paint.CanvasOrange;
                if (s >= segs - 2)
                    p = Paint.CanvasRust; // darker rust-brown left flap
                else if ((s + r) % 3 == 1)
                    p = Paint.CanvasWarm;

                m.Quad(a, b, c, d, outward, p);

                // Inner wall facing inward
                Vector3 ia = innerPts[r, s];
                Vector3 ib = innerPts[r, s + 1];
                Vector3 ic = innerPts[r + 1, s + 1];
                Vector3 id = innerPts[r + 1, s];
                m.Quad(ia, id, ic, ib, -outward, Paint.Interior);
            }
        }

        // Close thickness along the two doorway edges (s=0 and s=segs) so canvas looks thick
        for (int r = 0; r < rings - 1; r++)
        {
            m.Quad(outerPts[r, 0], outerPts[r + 1, 0], innerPts[r + 1, 0], innerPts[r, 0],
                Vector3.left, Paint.CanvasRust);
            m.Quad(outerPts[r, segs], innerPts[r, segs], innerPts[r + 1, segs], outerPts[r + 1, segs],
                Vector3.right, Paint.CanvasRust);
        }

        // Interior dark floor disc
        AddInteriorFloor(m, 1.18f, 10, Paint.Interior);

        // Top Cream Mantle (draped over upper cone with scalloped hem & asymmetric left drape)
        const int mantleSegs = 12;
        Vector3[] mTop = new Vector3[mantleSegs + 1];
        Vector3[] mMid = new Vector3[mantleSegs + 1];
        Vector3[] mLow = new Vector3[mantleSegs + 1];
        Vector3[] mLowIn = new Vector3[mantleSegs + 1];

        for (int s = 0; s <= mantleSegs; s++)
        {
            float rad = (s / (float)mantleSegs) * Mathf.PI * 2f;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);

            // Drapes lower on the front-left (sin < 0, cos > 0) and has a wave scallop
            float leftDrape = Mathf.Max(0f, -sin * 0.55f + cos * 0.25f) * 0.42f;
            float frontNotch = Mathf.Exp(-Mathf.Pow(sin, 2f) * 14f) * Mathf.Max(0f, cos) * 0.26f;
            float scallop = 0.09f * Mathf.Sin(rad * 4f + 0.6f);
            float yLow = Mathf.Clamp(2.12f - leftDrape + frontNotch + scallop, 1.48f, 2.38f);
            float tLow = Mathf.InverseLerp(2.95f, 0.02f, yLow);
            float rLow = Mathf.Lerp(0.16f, 1.48f, tLow) + 0.075f;

            float yMid = Mathf.Lerp(2.95f, yLow, 0.48f);
            float rMid = Mathf.Lerp(0.18f, rLow, 0.48f) + 0.02f;

            mTop[s] = new Vector3(sin * 0.19f, 2.98f, cos * 0.19f);
            mMid[s] = new Vector3(sin * rMid, yMid, cos * rMid);
            mLow[s] = new Vector3(sin * rLow, yLow, cos * rLow);
            mLowIn[s] = new Vector3(sin * (rLow - 0.07f), yLow + 0.02f, cos * (rLow - 0.07f));
        }

        for (int s = 0; s < mantleSegs; s++)
        {
            float midAngle = ((s + 0.5f) / mantleSegs) * 360f;
            Vector3 outward = new Vector3(Mathf.Sin(midAngle * Mathf.Deg2Rad), 0.35f, Mathf.Cos(midAngle * Mathf.Deg2Rad)).normalized;

            // Darker taupe overlap on back-right / side (matching reference Right/Back/Left views)
            bool isTaupePatch = midAngle > 205f && midAngle < 285f;
            Paint upperP = isTaupePatch ? Paint.MantleTaupe : Paint.MantleCream;
            Paint lowerP = isTaupePatch ? Paint.MantleTaupe : ((s % 3 == 0) ? Paint.MantleCreamWarm : Paint.MantleCream);

            m.Quad(mMid[s], mMid[s + 1], mTop[s + 1], mTop[s], outward, upperP);
            m.Quad(mLow[s], mLow[s + 1], mMid[s + 1], mMid[s], outward, lowerP);
            // Underside rim thickness
            m.Quad(mLowIn[s], mLowIn[s + 1], mLow[s + 1], mLow[s], Vector3.down, Paint.MantleCreamWarm);
        }

        // Second layered cream cap collar on very top (as seen in Variant 1 Front)
        for (int s = 0; s < mantleSegs; s++)
        {
            float a0 = (s / (float)mantleSegs) * Mathf.PI * 2f;
            float a1 = ((s + 1) / (float)mantleSegs) * Mathf.PI * 2f;
            float rTop = 0.16f;
            float rBot = 0.56f + 0.06f * Mathf.Sin((a0 + a1) * 1.5f);
            Vector3 t0 = new Vector3(Mathf.Sin(a0) * rTop, 3.04f, Mathf.Cos(a0) * rTop);
            Vector3 t1 = new Vector3(Mathf.Sin(a1) * rTop, 3.04f, Mathf.Cos(a1) * rTop);
            Vector3 b0 = new Vector3(Mathf.Sin(a0) * rBot, 2.48f, Mathf.Cos(a0) * rBot);
            Vector3 b1 = new Vector3(Mathf.Sin(a1) * rBot, 2.48f, Mathf.Cos(a1) * rBot);
            Vector3 outw = new Vector3(Mathf.Sin((a0 + a1) * 0.5f), 0.4f, Mathf.Cos((a0 + a1) * 0.5f)).normalized;
            m.Quad(b0, b1, t1, t0, outw, Paint.MantleCream);
        }

        // Thick front timber entrance frame poles (A-frame)
        m.TaperedPole(new Vector3(-0.84f, 0.0f, 1.24f), new Vector3(0.08f, 2.95f, 0.08f), 0.12f, 0.075f, 6, Paint.Timber);
        m.TaperedPole(new Vector3(0.84f, 0.0f, 1.24f), new Vector3(-0.08f, 2.95f, 0.08f), 0.12f, 0.075f, 6, Paint.TimberLight);

        // Crossed apex poles sticking out of top + rope binding
        m.TaperedPole(new Vector3(-0.10f, 2.82f, -0.06f), new Vector3(0.24f, 3.55f, 0.14f), 0.075f, 0.055f, 6, Paint.Timber);
        m.TaperedPole(new Vector3(0.12f, 2.82f, -0.04f), new Vector3(-0.26f, 3.52f, 0.12f), 0.075f, 0.055f, 6, Paint.TimberLight);
        m.TaperedPole(new Vector3(0.0f, 2.82f, 0.10f), new Vector3(0.02f, 3.48f, -0.24f), 0.07f, 0.05f, 6, Paint.Timber);
        m.RopeRing(new Vector3(0f, 3.07f, 0f), Vector3.up, 0.15f, 0.06f, 8, Paint.Rope);

        // Small base rocks
        AddRock(m, new Vector3(-1.32f, 0.10f, 0.78f), new Vector3(0.24f, 0.16f, 0.22f), 12f, 11, Paint.Stone);
        AddRock(m, new Vector3(1.26f, 0.09f, 0.85f), new Vector3(0.22f, 0.15f, 0.20f), 45f, 12, Paint.StoneDark);
        AddRock(m, new Vector3(1.15f, 0.10f, -0.85f), new Vector3(0.25f, 0.16f, 0.22f), 90f, 13, Paint.Stone);
        AddRock(m, new Vector3(-1.18f, 0.09f, -0.76f), new Vector3(0.22f, 0.14f, 0.20f), 140f, 14, Paint.StoneLight);
        AddRock(m, new Vector3(0.12f, 0.09f, -1.42f), new Vector3(0.26f, 0.15f, 0.21f), 20f, 15, Paint.StoneDark);

        // Green grass / leaf tufts around base
        AddGrassClump(m, new Vector3(-1.35f, 0.0f, 0.98f), -40f, 1.05f, 21, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(1.32f, 0.0f, 0.96f), 45f, 0.95f, 22, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(-1.32f, 0.0f, -0.45f), -110f, 0.85f, 23, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(0.85f, 0.0f, -1.25f), 145f, 0.90f, 24, Paint.Leaf, Paint.LeafLight);

        AddOverlappingCanvasPanels(m, 1.44f, 2.95f);
        return m.ToMesh();
    }

    // =========================================================================
    // VARIANT 2 — ROUNDED HUT
    // Wide plump dome/yurt tent with arched bent wooden doorway frame, patched
    // orange/rose/brown/cream panels, scalloped cream top, stones & grass.
    // =========================================================================
    private static Mesh BuildRoundedHutMesh()
    {
        var m = new HutMesh();

        AddDirtPad(m, 1.84f, 1.72f, 0.44f, 14, Paint.DirtPad);

        const int segs = 12;
        const int rings = 5;
        // Dome profile: bulges slightly near lower third, rounds over to top apex
        float[] ringY = { 0.02f, 0.72f, 1.44f, 2.12f, 2.74f };
        float[] ringRx = { 1.74f, 1.66f, 1.38f, 0.88f, 0.16f };
        float[] ringRz = { 1.60f, 1.54f, 1.28f, 0.82f, 0.16f };

        Vector3[,] outerPts = new Vector3[rings, segs + 1];
        Vector3[,] innerPts = new Vector3[rings, segs + 1];

        const float doorHalfDeg = 32f;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s <= segs; s++)
            {
                float frac = s / (float)segs;
                float openFactor = r == 0 ? 1.0f : r == 1 ? 0.88f : r == 2 ? 0.35f : 0f;
                float deg = Mathf.Lerp(doorHalfDeg * openFactor, 360f - doorHalfDeg * openFactor, frac);
                float rad = deg * Mathf.Deg2Rad;
                float wobble = 1f + 0.03f * Mathf.Cos(rad * 4f + r);

                float x = Mathf.Sin(rad) * ringRx[r] * wobble;
                float z = Mathf.Cos(rad) * ringRz[r] * wobble;
                outerPts[r, s] = new Vector3(x, ringY[r], z);

                float inScale = r == rings - 1 ? 0.65f : 0.91f;
                innerPts[r, s] = new Vector3(x * inScale, Mathf.Max(0.02f, ringY[r] - 0.03f), z * inScale);
            }
        }

        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                Vector3 a = outerPts[r, s];
                Vector3 b = outerPts[r, s + 1];
                Vector3 c = outerPts[r + 1, s + 1];
                Vector3 d = outerPts[r + 1, s];
                Vector3 center = (a + b + c + d) * 0.25f;
                Vector3 outward = new Vector3(center.x, 0.45f, center.z).normalized;

                // Patched multi-tone hide/canvas matching Variant 2 sheet:
                // Front-right (s=0..1): Cream drape strip + dark brown seam
                // Back & right: Orange & Warm orange
                // Front-left (s=segs-3..segs-1): Rosy terracotta
                Paint p = Paint.CanvasOrange;
                if (s == 0 && r <= 2)
                    p = Paint.MantleCreamWarm;
                else if (s == 1 && r <= 2)
                    p = Paint.CanvasDarkPatch;
                else if (s >= segs - 3 && r <= 2)
                    p = s == segs - 1 ? Paint.CanvasRose : Paint.CanvasRust;
                else if ((s + r) % 3 == 0)
                    p = Paint.CanvasWarm;

                m.Quad(a, b, c, d, outward, p);

                Vector3 ia = innerPts[r, s];
                Vector3 ib = innerPts[r, s + 1];
                Vector3 ic = innerPts[r + 1, s + 1];
                Vector3 id = innerPts[r + 1, s];
                m.Quad(ia, id, ic, ib, -outward, Paint.Interior);
            }
        }

        // Doorway edge thickness
        for (int r = 0; r < 2; r++)
        {
            m.Quad(outerPts[r, 0], outerPts[r + 1, 0], innerPts[r + 1, 0], innerPts[r, 0],
                Vector3.left, Paint.MantleCreamWarm);
            m.Quad(outerPts[r, segs], innerPts[r, segs], innerPts[r + 1, segs], outerPts[r + 1, segs],
                Vector3.right, Paint.CanvasRose);
        }

        AddInteriorFloor(m, 1.42f, 12, Paint.Interior);

        // Curved wooden arch entrance frame (5 connected pole segments)
        Vector3[] archPts =
        {
            new Vector3(-0.88f, 0.0f, 1.44f),
            new Vector3(-0.72f, 0.88f, 1.46f),
            new Vector3(0.0f, 1.46f, 1.44f),
            new Vector3(0.72f, 0.88f, 1.46f),
            new Vector3(0.88f, 0.0f, 1.44f)
        };
        for (int i = 0; i < archPts.Length - 1; i++)
        {
            Paint wood = i % 2 == 0 ? Paint.Timber : Paint.TimberLight;
            m.TaperedPole(archPts[i], archPts[i + 1], 0.11f, 0.105f, 6, wood);
        }

        // Top Cream Mantle over rounded dome
        const int mantleSegs = 14;
        Vector3[] mTop = new Vector3[mantleSegs + 1];
        Vector3[] mMid = new Vector3[mantleSegs + 1];
        Vector3[] mLow = new Vector3[mantleSegs + 1];
        Vector3[] mLowIn = new Vector3[mantleSegs + 1];

        for (int s = 0; s <= mantleSegs; s++)
        {
            float rad = (s / (float)mantleSegs) * Mathf.PI * 2f;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);

            // Longer cream/tan drape on front-right (+X, +Z) and slight notch on front-left
            float rightDrape = Mathf.Max(0f, sin * 0.5f + cos * 0.35f) * 0.45f;
            float scallop = 0.08f * Mathf.Cos(rad * 5f);
            float yLow = Mathf.Clamp(1.98f - rightDrape + scallop, 1.42f, 2.22f);

            // Evaluate dome radius at yLow
            float t = Mathf.InverseLerp(2.74f, 0.02f, yLow);
            float rx = Mathf.Lerp(0.18f, 1.78f, Mathf.Pow(t, 0.72f)) + 0.065f;
            float rz = Mathf.Lerp(0.18f, 1.64f, Mathf.Pow(t, 0.72f)) + 0.065f;

            float yMid = Mathf.Lerp(2.74f, yLow, 0.5f);
            float tMid = Mathf.InverseLerp(2.74f, 0.02f, yMid);
            float rxMid = Mathf.Lerp(0.18f, 1.78f, Mathf.Pow(tMid, 0.72f)) + 0.075f;
            float rzMid = Mathf.Lerp(0.18f, 1.64f, Mathf.Pow(tMid, 0.72f)) + 0.075f;

            mTop[s] = new Vector3(sin * 0.20f, 2.78f, cos * 0.20f);
            mMid[s] = new Vector3(sin * rxMid, yMid, cos * rzMid);
            mLow[s] = new Vector3(sin * rx, yLow, cos * rz);
            mLowIn[s] = new Vector3(sin * (rx - 0.07f), yLow + 0.02f, cos * (rz - 0.07f));
        }

        for (int s = 0; s < mantleSegs; s++)
        {
            float midAngle = ((s + 0.5f) / mantleSegs) * 360f;
            Vector3 outward = new Vector3(Mathf.Sin(midAngle * Mathf.Deg2Rad), 0.5f, Mathf.Cos(midAngle * Mathf.Deg2Rad)).normalized;
            bool isTaupe = midAngle > 235f && midAngle < 305f;
            Paint p = isTaupe ? Paint.MantleTaupe : (s % 4 == 0 ? Paint.MantleCreamWarm : Paint.MantleCream);
            m.Quad(mMid[s], mMid[s + 1], mTop[s + 1], mTop[s], outward, p);
            m.Quad(mLow[s], mLow[s + 1], mMid[s + 1], mMid[s], outward, p);
            m.Quad(mLowIn[s], mLowIn[s + 1], mLow[s + 1], mLow[s], Vector3.down, Paint.MantleCreamWarm);
        }

        // Crossed apex poles + rope knot
        m.TaperedPole(new Vector3(-0.09f, 2.65f, -0.05f), new Vector3(0.24f, 3.28f, 0.14f), 0.075f, 0.055f, 6, Paint.Timber);
        m.TaperedPole(new Vector3(0.10f, 2.65f, -0.04f), new Vector3(-0.24f, 3.24f, 0.12f), 0.075f, 0.055f, 6, Paint.TimberLight);
        m.TaperedPole(new Vector3(0f, 2.65f, 0.08f), new Vector3(0.02f, 3.20f, -0.22f), 0.07f, 0.05f, 6, Paint.Timber);
        m.RopeRing(new Vector3(0f, 2.86f, 0f), Vector3.up, 0.15f, 0.06f, 8, Paint.Rope);

        // Base stones around dome skirt
        AddRock(m, new Vector3(-1.58f, 0.10f, 0.84f), new Vector3(0.24f, 0.16f, 0.22f), 25f, 31, Paint.Stone);
        AddRock(m, new Vector3(1.56f, 0.10f, 0.80f), new Vector3(0.24f, 0.16f, 0.22f), 70f, 32, Paint.StoneDark);
        AddRock(m, new Vector3(1.62f, 0.11f, -0.42f), new Vector3(0.26f, 0.18f, 0.24f), 115f, 33, Paint.Stone);
        AddRock(m, new Vector3(-1.58f, 0.10f, -0.52f), new Vector3(0.25f, 0.17f, 0.22f), 160f, 34, Paint.StoneLight);
        AddRock(m, new Vector3(0.55f, 0.10f, -1.52f), new Vector3(0.27f, 0.17f, 0.23f), 40f, 35, Paint.StoneDark);
        AddRock(m, new Vector3(-0.62f, 0.10f, -1.48f), new Vector3(0.25f, 0.16f, 0.23f), 195f, 36, Paint.Stone);

        // Green grass tufts
        AddGrassClump(m, new Vector3(-1.62f, 0.0f, 1.05f), -35f, 1.10f, 41, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(1.60f, 0.0f, 1.00f), 40f, 1.05f, 42, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(-1.68f, 0.0f, -0.15f), -95f, 0.90f, 43, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(1.65f, 0.0f, -0.82f), 115f, 0.90f, 44, Paint.Leaf, Paint.LeafLight);

        AddOverlappingCanvasPanels(m, 1.74f, 2.74f);
        return m.ToMesh();
    }

    // =========================================================================
    // VARIANT 3 — STONE BASE HUT
    // Tent surrounded by a chunky cobblestone/boulder base ring, protruding
    // front gable porch with horizontal wooden beam, rope cords, and grass.
    // =========================================================================
    private static Mesh BuildStoneBaseHutMesh()
    {
        var m = new HutMesh();

        AddDirtPad(m, 1.92f, 1.92f, 0.65f, 14, Paint.DirtPad);

        // Main tent shell rising out of the stone skirt
        const int segs = 10;
        const int rings = 4;
        float[] ringY = { 0.16f, 1.02f, 1.92f, 2.86f };
        float[] ringR = { 1.52f, 1.18f, 0.72f, 0.16f };

        Vector3[,] outerPts = new Vector3[rings, segs + 1];
        Vector3[,] innerPts = new Vector3[rings, segs + 1];

        const float doorHalfDeg = 32f;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s <= segs; s++)
            {
                float frac = s / (float)segs;
                float openFactor = r == 0 ? 1.0f : r == 1 ? 0.85f : r == 2 ? 0.35f : 0f;
                float deg = Mathf.Lerp(doorHalfDeg * openFactor, 360f - doorHalfDeg * openFactor, frac);
                float rad = deg * Mathf.Deg2Rad;
                float wobble = 1f + 0.035f * Mathf.Sin(rad * 3f + r);

                float x = Mathf.Sin(rad) * ringR[r] * wobble;
                float z = Mathf.Cos(rad) * ringR[r] * wobble;
                outerPts[r, s] = new Vector3(x, ringY[r], z);

                float inScale = r == rings - 1 ? 0.65f : 0.90f;
                innerPts[r, s] = new Vector3(x * inScale, Mathf.Max(0.02f, ringY[r] - 0.03f), z * inScale);
            }
        }

        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                Vector3 a = outerPts[r, s];
                Vector3 b = outerPts[r, s + 1];
                Vector3 c = outerPts[r + 1, s + 1];
                Vector3 d = outerPts[r + 1, s];
                Vector3 center = (a + b + c + d) * 0.25f;
                Vector3 outward = new Vector3(center.x, 0.35f, center.z).normalized;

                Paint p = (s + r) % 3 == 0 ? Paint.CanvasWarm : Paint.CanvasOrange;
                if (s == segs - 1 && r <= 1) p = Paint.CanvasRust;
                m.Quad(a, b, c, d, outward, p);

                Vector3 ia = innerPts[r, s];
                Vector3 ib = innerPts[r, s + 1];
                Vector3 ic = innerPts[r + 1, s + 1];
                Vector3 id = innerPts[r + 1, s];
                m.Quad(ia, id, ic, ib, -outward, Paint.Interior);
            }
        }

        AddInteriorFloor(m, 1.32f, 10, Paint.Interior);

        // Protruding Front Gable / Porch Flap (characteristic of Variant 3!)
        Vector3 gTopL = new Vector3(-0.36f, 2.26f, 0.62f);
        Vector3 gTopR = new Vector3(0.36f, 2.26f, 0.62f);
        Vector3 gFrontTopL = new Vector3(-0.62f, 1.48f, 1.56f);
        Vector3 gFrontTopR = new Vector3(0.62f, 1.48f, 1.56f);
        Vector3 gSideBotL = new Vector3(-0.88f, 0.72f, 1.38f);
        Vector3 gSideBotR = new Vector3(0.88f, 0.72f, 1.38f);

        // Porch roof slope + side flaps
        m.Quad(gFrontTopL, gFrontTopR, gTopR, gTopL, new Vector3(0f, 0.7f, 0.7f), Paint.MantleCream);
        m.Quad(gFrontTopR, gFrontTopL, gTopL, gTopR, new Vector3(0f, -0.7f, -0.7f), Paint.Interior);
        m.Tri(gTopL, gSideBotL, gFrontTopL, Paint.MantleCreamWarm);
        m.Tri(gTopR, gFrontTopR, gSideBotR, Paint.MantleTaupe);

        // Horizontal ridge beam & front porch timber posts
        m.TaperedPole(new Vector3(-0.70f, 1.46f, 1.56f), new Vector3(0.70f, 1.46f, 1.56f), 0.075f, 0.075f, 6, Paint.TimberLight);
        m.TaperedPole(new Vector3(-0.82f, 0.05f, 1.42f), new Vector3(-0.60f, 1.48f, 1.54f), 0.085f, 0.07f, 6, Paint.Timber);
        m.TaperedPole(new Vector3(0.82f, 0.05f, 1.42f), new Vector3(0.60f, 1.48f, 1.54f), 0.085f, 0.07f, 6, Paint.TimberLight);

        // Top Cream & Taupe Mantle
        const int mantleSegs = 12;
        Vector3[] mTop = new Vector3[mantleSegs + 1];
        Vector3[] mLow = new Vector3[mantleSegs + 1];
        Vector3[] mLowIn = new Vector3[mantleSegs + 1];
        for (int s = 0; s <= mantleSegs; s++)
        {
            float rad = (s / (float)mantleSegs) * Mathf.PI * 2f;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);
            float scallop = 0.07f * Mathf.Sin(rad * 4f);
            float yLow = 2.02f + scallop;
            float tLow = Mathf.InverseLerp(2.86f, 0.16f, yLow);
            float rLow = Mathf.Lerp(0.16f, 1.52f, tLow) + 0.07f;

            mTop[s] = new Vector3(sin * 0.19f, 2.90f, cos * 0.19f);
            mLow[s] = new Vector3(sin * rLow, yLow, cos * rLow);
            mLowIn[s] = new Vector3(sin * (rLow - 0.06f), yLow + 0.02f, cos * (rLow - 0.06f));
        }

        for (int s = 0; s < mantleSegs; s++)
        {
            float midAngle = ((s + 0.5f) / mantleSegs) * 360f;
            Vector3 outward = new Vector3(Mathf.Sin(midAngle * Mathf.Deg2Rad), 0.4f, Mathf.Cos(midAngle * Mathf.Deg2Rad)).normalized;
            bool isTaupe = midAngle > 25f && midAngle < 145f;
            Paint p = isTaupe ? Paint.MantleTaupe : Paint.MantleCream;
            m.Quad(mLow[s], mLow[s + 1], mTop[s + 1], mTop[s], outward, p);
            m.Quad(mLowIn[s], mLowIn[s + 1], mLow[s + 1], mLow[s], Vector3.down, Paint.MantleCreamWarm);
        }

        // Hanging rope cords from apex to front gable corners
        m.RopeStrand(new Vector3(-0.10f, 2.94f, 0.12f), new Vector3(-0.38f, 2.26f, 0.85f), gFrontTopL + Vector3.up * 0.03f, 0.032f, Paint.Rope);
        m.RopeStrand(new Vector3(0.10f, 2.94f, 0.12f), new Vector3(0.38f, 2.26f, 0.85f), gFrontTopR + Vector3.up * 0.03f, 0.032f, Paint.Rope);

        // Apex crossed poles + rope ring
        m.TaperedPole(new Vector3(-0.10f, 2.74f, -0.05f), new Vector3(0.25f, 3.44f, 0.12f), 0.075f, 0.055f, 6, Paint.Timber);
        m.TaperedPole(new Vector3(0.12f, 2.74f, -0.04f), new Vector3(-0.25f, 3.40f, 0.10f), 0.075f, 0.055f, 6, Paint.TimberLight);
        m.TaperedPole(new Vector3(0f, 2.74f, 0.09f), new Vector3(0.02f, 3.36f, -0.24f), 0.07f, 0.05f, 6, Paint.Timber);
        m.RopeRing(new Vector3(0f, 2.98f, 0f), Vector3.up, 0.15f, 0.06f, 8, Paint.Rope);

        // Chunky cobblestone/boulder ring around base (leaving front center entrance open!)
        int rockSeed = 100;
        // Lower ring (around back & sides + front porch flanks)
        for (int i = 0; i < 16; i++)
        {
            float deg = Mathf.Lerp(32f, 328f, i / 15f);
            float rad = deg * Mathf.Deg2Rad;
            float dist = 1.56f + (i % 2) * 0.10f;
            Vector3 pos = new Vector3(Mathf.Sin(rad) * dist, 0.16f, Mathf.Cos(rad) * dist);
            float s = 0.28f + ((i * 7) % 5) * 0.028f;
            Paint sp = (i % 3 == 0) ? Paint.StoneLight : (i % 3 == 1 ? Paint.Stone : Paint.StoneDark);
            AddRock(m, pos, new Vector3(s * 1.15f, s * 0.78f, s * 1.05f), deg + i * 27f, rockSeed++, sp);
        }
        // Second stacked layer of stones on sides & back for chunky masonry feel
        for (int i = 0; i < 10; i++)
        {
            float deg = Mathf.Lerp(45f, 315f, i / 9f);
            float rad = deg * Mathf.Deg2Rad;
            float dist = 1.44f;
            Vector3 pos = new Vector3(Mathf.Sin(rad) * dist, 0.42f, Mathf.Cos(rad) * dist);
            float s = 0.22f + ((i * 5) % 4) * 0.025f;
            Paint sp = (i % 2 == 0) ? Paint.Stone : Paint.StoneLight;
            AddRock(m, pos, new Vector3(s * 1.1f, s * 0.80f, s), deg + i * 39f, rockSeed++, sp);
        }
        // Front porch flanking cobble clusters (left & right of entryway)
        AddRock(m, new Vector3(-0.98f, 0.13f, 1.58f), new Vector3(0.24f, 0.17f, 0.22f), 15f, rockSeed++, Paint.Stone);
        AddRock(m, new Vector3(-1.22f, 0.11f, 1.72f), new Vector3(0.20f, 0.14f, 0.19f), 55f, rockSeed++, Paint.StoneDark);
        AddRock(m, new Vector3(0.98f, 0.13f, 1.58f), new Vector3(0.24f, 0.17f, 0.22f), 85f, rockSeed++, Paint.StoneLight);
        AddRock(m, new Vector3(1.20f, 0.11f, 1.74f), new Vector3(0.21f, 0.14f, 0.20f), 125f, rockSeed++, Paint.Stone);
        AddRock(m, new Vector3(-0.78f, 0.10f, 1.82f), new Vector3(0.17f, 0.12f, 0.16f), 200f, rockSeed++, Paint.StoneDark);
        AddRock(m, new Vector3(0.78f, 0.10f, 1.82f), new Vector3(0.17f, 0.12f, 0.16f), 240f, rockSeed++, Paint.Stone);

        // Small green grass tufts peeking beside front & side stones
        AddGrassClump(m, new Vector3(-1.42f, 0.0f, 1.38f), -45f, 0.90f, 61, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(1.42f, 0.0f, 1.35f), 45f, 0.90f, 62, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(-1.74f, 0.0f, 0.25f), -85f, 0.80f, 63, Paint.Leaf, Paint.LeafLight);
        AddGrassClump(m, new Vector3(1.74f, 0.0f, 0.15f), 90f, 0.80f, 64, Paint.Leaf, Paint.LeafLight);

        AddOverlappingCanvasPanels(m, 1.52f, 2.86f);
        return m.ToMesh();
    }

    // =========================================================================
    // SHARED GEOMETRY HELPERS
    // =========================================================================
    // Raised cloth flaps overlap the main shell, with a visible folded edge and
    // a second color so the tent reads as layered fabric instead of a flat cone.
    private static void AddOverlappingCanvasPanels(HutMesh m, float baseRadius, float peakY)
    {
        AddCanvasPanel(m, baseRadius, peakY, 48f, 126f, Paint.CanvasWarm);
        AddCanvasPanel(m, baseRadius, peakY, 234f, 312f, Paint.CanvasRose);
    }

    private static void AddCanvasPanel(HutMesh m, float baseRadius, float peakY,
        float startDeg, float endDeg, Paint paint)
    {
        const int across = 4;
        float[] heights = { 0.58f, 1.02f, 1.62f, 2.12f };
        Vector3[,] outer = new Vector3[heights.Length, across + 1];
        Vector3[,] inner = new Vector3[heights.Length, across + 1];
        for (int row = 0; row < heights.Length; row++)
        {
            float y = Mathf.Min(heights[row], peakY - 0.18f);
            float t = y / peakY;
            float radius = Mathf.Lerp(baseRadius, 0.18f, t) + 0.055f;
            for (int col = 0; col <= across; col++)
            {
                float angle = Mathf.Lerp(startDeg, endDeg, col / (float)across) * Mathf.Deg2Rad;
                float scallop = row == 0 ? 0.06f * Mathf.Sin(col * Mathf.PI) : 0f;
                float r = radius + scallop;
                outer[row, col] = new Vector3(Mathf.Sin(angle) * (r + 0.025f), y, Mathf.Cos(angle) * (r + 0.025f));
                // Extend the lining well into the body shell so the flap intersects it
                // instead of hovering beside it when the low-poly profiles differ.
                float innerRadius = Mathf.Max(0.04f, r - 0.24f);
                inner[row, col] = new Vector3(Mathf.Sin(angle) * innerRadius, y - 0.012f,
                    Mathf.Cos(angle) * innerRadius);
            }
        }

        for (int row = 0; row < heights.Length - 1; row++)
        for (int col = 0; col < across; col++)
        {
            Vector3 a = outer[row, col], b = outer[row, col + 1];
            Vector3 c = outer[row + 1, col + 1], d = outer[row + 1, col];
            Vector3 outward = new Vector3((a.x + b.x + c.x + d.x) * 0.25f, 0.25f,
                (a.z + b.z + c.z + d.z) * 0.25f).normalized;
            Paint panelColor = (col == 1 && row > 0) ? Paint.CanvasOrange : paint;
            m.Quad(a, b, c, d, outward, panelColor);
            m.Quad(inner[row, col], inner[row + 1, col], inner[row + 1, col + 1], inner[row, col + 1],
                -outward, Paint.CanvasRust);
            if (row == 0)
                m.Quad(inner[row, col], inner[row, col + 1], outer[row, col + 1], outer[row, col],
                    Vector3.down, Paint.CanvasRust);
        }

        // Sewn side returns close the flap edges and tie the raised layer back into the shell.
        for (int row = 0; row < heights.Length - 1; row++)
        {
            m.Quad(inner[row, 0], outer[row, 0], outer[row + 1, 0], inner[row + 1, 0],
                new Vector3(-1f, 0f, 0f), Paint.CanvasRust);
            m.Quad(inner[row, across], inner[row + 1, across], outer[row + 1, across], outer[row, across],
                new Vector3(1f, 0f, 0f), Paint.CanvasRust);
        }
    }

    private static void AddDirtPad(HutMesh m, float rx, float rz, float frontExtend, int segs, Paint paint)
    {
        const float topY = 0.035f;
        const float botY = -0.02f;
        Vector3 topCenter = new Vector3(0f, topY, frontExtend * 0.2f);
        Vector3[] topRing = new Vector3[segs];
        Vector3[] botRing = new Vector3[segs];

        for (int i = 0; i < segs; i++)
        {
            float rad = (i / (float)segs) * Mathf.PI * 2f;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);
            float zExtra = cos > 0f ? frontExtend * cos : 0f;
            float x = sin * rx;
            float z = cos * rz + zExtra;
            topRing[i] = new Vector3(x, topY, z);
            botRing[i] = new Vector3(x * 1.04f, botY, z * 1.04f);
        }

        for (int i = 0; i < segs; i++)
        {
            int next = (i + 1) % segs;
            m.Face(Vector3.up, paint, topCenter, topRing[i], topRing[next]);
            Vector3 outward = new Vector3((topRing[i].x + topRing[next].x) * 0.5f, 0.2f,
                (topRing[i].z + topRing[next].z) * 0.5f).normalized;
            m.Quad(botRing[i], botRing[next], topRing[next], topRing[i], outward, paint);
        }
    }

    private static void AddInteriorFloor(HutMesh m, float radius, int segs, Paint paint)
    {
        const float y = 0.045f;
        Vector3 center = new Vector3(0f, y, 0f);
        for (int i = 0; i < segs; i++)
        {
            float a0 = (i / (float)segs) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
            Vector3 p0 = new Vector3(Mathf.Sin(a0) * radius, y, Mathf.Cos(a0) * radius);
            Vector3 p1 = new Vector3(Mathf.Sin(a1) * radius, y, Mathf.Cos(a1) * radius);
            m.Face(Vector3.up, paint, center, p0, p1);
        }
    }

    private static void AddRock(HutMesh m, Vector3 center, Vector3 radii, float yawDeg, int seed, Paint paint)
    {
        // Faceted low-poly rock built from displaced octahedron subdivided once (or clean 6-sided double pyramid)
        var prng = new System.Random(seed);
        Quaternion rot = Quaternion.Euler((float)(prng.NextDouble() * 16 - 8), yawDeg, (float)(prng.NextDouble() * 16 - 8));

        const int sides = 6;
        Vector3[] mid = new Vector3[sides];
        Vector3 top = center + rot * new Vector3(0f, radii.y * 0.92f, 0f);
        Vector3 bot = center + rot * new Vector3(0f, -radii.y * 0.65f, 0f);

        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            float jitter = 0.82f + (float)prng.NextDouble() * 0.34f;
            Vector3 local = new Vector3(Mathf.Cos(a) * radii.x * jitter,
                ((float)prng.NextDouble() - 0.5f) * radii.y * 0.25f,
                Mathf.Sin(a) * radii.z * jitter);
            mid[i] = center + rot * local;
        }

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            Vector3 nTop = Vector3.Cross(mid[next] - top, mid[i] - top);
            if (Vector3.Dot(nTop, (mid[i] + mid[next] + top) / 3f - center) < 0f)
                nTop = -nTop;
            m.Face(nTop, paint, top, mid[i], mid[next]);

            Vector3 nBot = Vector3.Cross(mid[i] - bot, mid[next] - bot);
            if (Vector3.Dot(nBot, (mid[i] + mid[next] + bot) / 3f - center) < 0f)
                nBot = -nBot;
            m.Face(nBot, paint, bot, mid[next], mid[i]);
        }
    }

    private static void AddGrassClump(HutMesh m, Vector3 basePos, float yawDeg, float scale, int seed,
        Paint leafA, Paint leafB)
    {
        var prng = new System.Random(seed);
        const int blades = 4;
        for (int i = 0; i < blades; i++)
        {
            float bladeYaw = yawDeg + (i - 1.5f) * 34f + (float)(prng.NextDouble() * 14 - 7);
            float tilt = (32f + i * 7f) * Mathf.Deg2Rad;
            float length = (0.34f + (float)prng.NextDouble() * 0.16f) * scale;
            float width = (0.09f + (float)prng.NextDouble() * 0.03f) * scale;
            Quaternion rot = Quaternion.Euler(0f, bladeYaw, 0f);

            Vector3 root = basePos + rot * new Vector3(0f, 0.02f, 0.04f * i);
            Vector3 tip = root + rot * new Vector3(0f, Mathf.Cos(tilt) * length, Mathf.Sin(tilt) * length);
            Vector3 mid = Vector3.Lerp(root, tip, 0.45f) + Vector3.up * (0.06f * scale);
            Vector3 side = rot * Vector3.right * width;

            Paint p = i % 2 == 0 ? leafA : leafB;
            Vector3 outward = (rot * new Vector3(0f, 0.7f, -0.5f)).normalized;
            // Double-sided stylized diamond blade
            m.Face(outward, p, root, mid - side, tip);
            m.Face(outward, p, root, tip, mid + side);
            m.Face(-outward, p, root, tip, mid - side);
            m.Face(-outward, p, root, mid + side, tip);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }

    private sealed class HutMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public void Face(Vector3 outward, Paint color, params Vector3[] perimeter)
        {
            if (perimeter.Length < 3)
                return;
            int first = vertices.Count;
            Vector2 uv = new Vector2(((int)color + 0.5f) / (int)Paint.Count, 0.5f);
            foreach (Vector3 point in perimeter)
            {
                vertices.Add(point);
                uvs.Add(uv);
            }

            Vector3 cross = Vector3.Cross(perimeter[1] - perimeter[0], perimeter[2] - perimeter[0]);
            bool reverse = Vector3.Dot(cross, outward) < 0f;
            for (int i = 1; i < perimeter.Length - 1; i++)
            {
                triangles.Add(first);
                triangles.Add(first + (reverse ? i + 1 : i));
                triangles.Add(first + (reverse ? i : i + 1));
            }

            // Keep a separate vertex set for back faces. Sharing vertices makes
            // RecalculateNormals average opposing faces into zero length normals,
            // which renders URP Lit surfaces black.
            int backFirst = vertices.Count;
            foreach (Vector3 point in perimeter)
            {
                vertices.Add(point);
                uvs.Add(uv);
            }
            for (int i = 1; i < perimeter.Length - 1; i++)
            {
                triangles.Add(backFirst);
                triangles.Add(backFirst + (reverse ? i : i + 1));
                triangles.Add(backFirst + (reverse ? i + 1 : i));
            }
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Paint color)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Face(normal, color, a, b, c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outwardHint, Paint color)
        {
            Face(outwardHint, color, a, b, c, d);
        }

        public void TaperedPole(Vector3 start, Vector3 end, float rStart, float rEnd, int sides, Paint color)
        {
            Vector3 dir = (end - start).normalized;
            Vector3 ortho = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(dir, ortho).normalized;
            Vector3 v = Vector3.Cross(dir, u).normalized;

            Vector3[] sRing = new Vector3[sides];
            Vector3[] eRing = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                Vector3 radial = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                sRing[i] = start + radial * rStart;
                eRing[i] = end + radial * rEnd;
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 mid = (sRing[i] + sRing[next] + eRing[i] + eRing[next]) * 0.25f;
                Vector3 segCenter = (start + end) * 0.5f;
                Vector3 outward = (mid - segCenter).normalized;
                Quad(sRing[i], sRing[next], eRing[next], eRing[i], outward, color);
            }

            Face(-dir, color, sRing);
            Face(dir, color, eRing);
        }

        public void RopeRing(Vector3 center, Vector3 axis, float radius, float thickness, int segments, Paint color)
        {
            Vector3 ortho = Mathf.Abs(Vector3.Dot(axis.normalized, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(axis.normalized, ortho).normalized;
            Vector3 v = Vector3.Cross(axis.normalized, u).normalized;

            Vector3[] pts = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                pts[i] = center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius;
            }
            for (int i = 0; i < segments; i++)
                TaperedPole(pts[i], pts[(i + 1) % segments], thickness, thickness, 5, color);
        }

        public void RopeStrand(Vector3 start, Vector3 mid, Vector3 end, float radius, Paint color)
        {
            TaperedPole(start, mid, radius, radius, 5, color);
            TaperedPole(mid, end, radius, radius, 5, color);
        }

        public Mesh ToMesh()
        {
            var result = new Mesh();
            result.SetVertices(vertices);
            result.SetUVs(0, uvs);
            result.SetTriangles(triangles, 0);
            result.RecalculateNormals();
            result.RecalculateBounds();
            return result;
        }
    }
}
