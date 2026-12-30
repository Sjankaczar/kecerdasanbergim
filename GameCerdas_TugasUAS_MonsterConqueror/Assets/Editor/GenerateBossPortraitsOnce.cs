using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class GenerateBossPortraitsOnce
{
    private const string GuardKey = "MonsterConqueror.BossPortraits.GeneratedOnce";
    private const int Size = 512;

    static GenerateBossPortraitsOnce()
    {
        if (SessionState.GetBool(GuardKey, false)) return;
        SessionState.SetBool(GuardKey, true);
        EditorApplication.delayCall += Generate;
    }

    private static void Generate()
    {
        string[,] jobs =
        {
            { "Love Bomb Queen", "Assets/Prefabs/Love Bomb Area/Elites/LoveBombQueen.prefab", "LoveBombQueen" },
            { "Goblin Boss", "Assets/Prefabs/Biomes/Goblin/GoblinBoss.prefab", "GoblinBoss" },
            { "Fungi Boss", "Assets/Prefabs/Biomes/Fungi/Enemies/FungiBoss_MyceliumWarden.prefab", "FungiBoss" }
        };

        string output = "Assets/Resources/UI/BossPortraits";
        Directory.CreateDirectory(output);
        Scene preview = EditorSceneManager.NewPreviewScene();
        var cameraObject = new GameObject("PortraitCamera");
        SceneManager.MoveGameObjectToScene(cameraObject, preview);
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 1f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 1000f;
        camera.aspect = 1f;

        var keyObject = new GameObject("PortraitKeyLight");
        SceneManager.MoveGameObjectToScene(keyObject, preview);
        var key = keyObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.35f;
        key.color = new Color(1f, 0.91f, 0.78f);
        keyObject.transform.rotation = Quaternion.Euler(28f, -24f, 0f);

        var fillObject = new GameObject("PortraitFillLight");
        SceneManager.MoveGameObjectToScene(fillObject, preview);
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.55f;
        fill.color = new Color(0.72f, 0.84f, 1f);
        fillObject.transform.rotation = Quaternion.Euler(8f, 145f, 0f);

        RenderTexture renderTexture = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
        renderTexture.antiAliasing = 4;
        camera.targetTexture = renderTexture;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.52f, 0.52f);

        try
        {
            for (int i = 0; i < jobs.GetLength(0); i++)
            {
                string prefabPath = jobs[i, 1];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (!prefab)
                {
                    Debug.LogError("Boss portrait prefab missing: " + prefabPath);
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview);
                instance.name = jobs[i, 2] + "_PortraitSource";
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                {
                    animator.enabled = false;
                    if (animator.isHuman) animator.Rebind();
                }

                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                Bounds bounds = new Bounds(instance.transform.position, Vector3.one * 0.1f);
                bool hasBounds = false;
                foreach (var renderer in renderers)
                {
                    if (!renderer.enabled) continue;
                    if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                    else bounds.Encapsulate(renderer.bounds);
                }

                if (!hasBounds)
                {
                    Debug.LogError("Boss has no visible renderers: " + prefabPath);
                    Object.DestroyImmediate(instance);
                    continue;
                }

                float height = Mathf.Max(bounds.size.y, 0.5f);
                Vector3 target = new Vector3(bounds.center.x, bounds.max.y - height * 0.16f, bounds.center.z);
                camera.orthographicSize = height * 0.29f;
                float distance = Mathf.Max(bounds.size.magnitude * 2.5f, 5f);
                Vector3 viewDirection = instance.transform.forward;
                camera.transform.position = target + viewDirection * distance + Vector3.up * (height * 0.035f);
                camera.transform.rotation = Quaternion.LookRotation(-viewDirection + Vector3.down * 0.025f, Vector3.up);
                camera.farClipPlane = distance * 3f + bounds.size.magnitude;
                camera.Render();

                RenderTexture.active = renderTexture;
                var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
                image.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(output, jobs[i, 2] + ".png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
                RenderTexture.active = null;
                Object.DestroyImmediate(instance);
                Debug.Log("Generated boss portrait: " + jobs[i, 0]);
            }
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = null;
            renderTexture.Release();
            Object.DestroyImmediate(renderTexture);
            EditorSceneManager.ClosePreviewScene(preview);
            AssetDatabase.Refresh();
        }
    }
}
