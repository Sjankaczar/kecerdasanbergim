using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MonsterConqueror.UI
{
    public sealed class WorldMapUI : MonoBehaviour
    {
        private RectTransform canvasRect;
        private RectTransform card;
        private RawImage mapImage;
        private RectTransform marker;
        private Text areaLabel;
        private Text coordinatesLabel;
        private Image backdrop;
        private Sprite frameSprite;
        private Transform terrain;
        private Transform player;
        private Bounds mapBounds;
        private int[,] areaMap;
        private float tileSize = 1f;
        private string[] areaNames = { "AREA 1", "AREA 2", "AREA 3" };
        private const float MapViewFraction = 0.42f;
        private Vector2 lastCanvasSize;
        private bool expanded;
        private RenderTexture mapTexture;
        private Camera captureCamera;
        private Coroutine captureRoutine;
        private bool charactersHidden;
        private bool fogWasEnabled;
        private bool fogRestorePending;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();

        public void SetTerrain(GameObject terrainObject)
        {
            terrain = terrainObject.transform;
            mapBounds = terrainObject.GetComponent<MeshFilter>().sharedMesh.bounds;
            // Tekstur tanah dipakai sebagai cadangan sampai snapshot 3D selesai dirender.
            mapImage.texture = terrainObject.GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
            UpdateLayout();
        }

        /// <summary>
        /// Mengambil snapshot tampak atas seluruh dunia (tanah + prefab di atasnya)
        /// ke RenderTexture yang dipakai panel peta.
        /// </summary>
        public void RequestCapture()
        {
            if (!isActiveAndEnabled || terrain == null)
                return;
            if (captureRoutine != null)
            {
                StopCoroutine(captureRoutine);
                captureRoutine = null;
                RestoreCaptureState();
            }
            captureRoutine = StartCoroutine(CaptureWorldRoutine());
        }

        private IEnumerator CaptureWorldRoutine()
        {
            // Tunggu satu frame agar seluruh prefab hasil generate selesai dibuat.
            yield return null;

            EnsureCaptureCamera();
            PositionCaptureCamera();

            // Peta tidak perlu kabut; karakter disembunyikan karena penanda pemain
            // sudah digambar terpisah di panel.
            fogWasEnabled = RenderSettings.fog;
            fogRestorePending = true;
            RenderSettings.fog = false;
            HideCharacters();
            captureCamera.enabled = true;
            // Biarkan render pipeline menggambar satu frame ke texture.
            yield return null;
            captureCamera.enabled = false;
            RestoreCaptureState();

            mapImage.texture = mapTexture;
            captureRoutine = null;
        }

        private void RestoreCaptureState()
        {
            if (charactersHidden)
                RestoreCharacters();
            if (fogRestorePending)
            {
                RenderSettings.fog = fogWasEnabled;
                fogRestorePending = false;
            }
        }

        private void EnsureCaptureCamera()
        {
            if (captureCamera != null && mapTexture != null)
                return;

            const int resolution = 1024;
            mapTexture = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.Default)
            {
                name = "WorldMapSnapshot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            mapTexture.Create();

            GameObject cameraObject = new GameObject("WorldMapCaptureCamera");
            cameraObject.transform.SetParent(transform, false);
            captureCamera = cameraObject.AddComponent<Camera>();
            captureCamera.enabled = false;
            captureCamera.orthographic = true;
            captureCamera.clearFlags = CameraClearFlags.SolidColor;
            captureCamera.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);
            captureCamera.nearClipPlane = 0.1f;
            captureCamera.farClipPlane = 1000f;
            captureCamera.allowHDR = false;
            captureCamera.allowMSAA = false;
            captureCamera.useOcclusionCulling = false;
            captureCamera.depth = -100f;
            captureCamera.targetTexture = mapTexture;
        }

        private void PositionCaptureCamera()
        {
            Vector3 center = terrain.TransformPoint(mapBounds.center);
            Vector3 size = terrain.TransformVector(mapBounds.size);
            float footprint = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));
            captureCamera.transform.position = new Vector3(center.x, center.y + 200f, center.z);
            // Menghadap ke bawah dengan up +Z agar orientasi snapshot sama dengan UV peta.
            captureCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            captureCamera.orthographicSize = footprint * 0.5f;
            captureCamera.aspect = 1f;
        }

        private void HideCharacters()
        {
            hiddenRenderers.Clear();
            if (player != null)
                HideRenderers(player);

            GameObject enemyRoot = GameObject.Find("Forest_Enemy_Packs");
            if (enemyRoot != null)
                HideRenderers(enemyRoot.transform);

            charactersHidden = true;
        }

        private void HideRenderers(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                // Lewati renderer yang memang sudah dimatikan (misalnya capsule bawaan
                // player yang disembunyikan oleh PlayerModelVisual) agar tidak ikut menyala lagi.
                if (!renderer.enabled)
                    continue;
                renderer.enabled = false;
                hiddenRenderers.Add(renderer);
            }
        }

        private void RestoreCharacters()
        {
            foreach (Renderer renderer in hiddenRenderers)
            {
                if (renderer != null)
                    renderer.enabled = true;
            }
            hiddenRenderers.Clear();
            charactersHidden = false;
        }

        public void SetPlayer(Transform newPlayer)
        {
            player = newPlayer;
            marker.gameObject.SetActive(player != null);
        }

        public void SetAreaData(int[,] areas, float worldTileSize, string[] names)
        {
            areaMap = areas;
            tileSize = Mathf.Max(0.01f, worldTileSize);
            if (names != null && names.Length == 3)
                areaNames = names;
        }

        private void Awake()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            canvasRect = (RectTransform)canvas.transform;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject events = new GameObject("MapEventSystem");
                events.transform.SetParent(transform, false);
                events.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }

            backdrop = CreateChild<Image>(transform, "MapBackdrop");
            backdrop.color = new Color(0.03f, 0.04f, 0.06f, 0.77f);
            Stretch(backdrop.rectTransform, Vector2.zero, Vector2.zero);
            backdrop.gameObject.SetActive(false);

            Image panel = CreateChild<Image>(transform, "MapPanel");
            panel.color = Color.clear;
            card = panel.rectTransform;

            CircleMaskGraphic circle = CreateChild<CircleMaskGraphic>(card, "MapViewport");
            circle.color = Color.white;
            circle.raycastTarget = false;
            circle.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
            circle.rectTransform.anchorMax = new Vector2(0.84f, 0.84f);
            circle.rectTransform.offsetMin = Vector2.zero;
            circle.rectTransform.offsetMax = Vector2.zero;
            Mask circleMask = circle.gameObject.AddComponent<Mask>();
            circleMask.showMaskGraphic = false;

            mapImage = CreateChild<RawImage>(circle.transform, "TerrainMap");
            mapImage.raycastTarget = false;
            Stretch(mapImage.rectTransform, Vector2.zero, Vector2.zero);

            Image frame = CreateChild<Image>(card, "MapFrame");
            frame.raycastTarget = true;
            Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
            Texture2D frameTexture = Resources.Load<Texture2D>("UI/WorldMapFrame");
            if (frameTexture != null)
            {
                frameSprite = Sprite.Create(frameTexture,
                    new Rect(0f, 0f, frameTexture.width, frameTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                frame.sprite = frameSprite;
                frame.preserveAspect = true;
            }

            Button toggle = frame.gameObject.AddComponent<Button>();
            toggle.targetGraphic = frame;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            toggle.onClick.AddListener(ToggleExpanded);

            // The frame has two separate text plates below the circular map:
            // biome name on the light plate, coordinates on the dark plate.
            areaLabel = CreateLabel(card, "MapAreaName", 10, TextAnchor.MiddleCenter);
            SetLabelRegion(areaLabel.rectTransform, 0.22f, 0.105f, 0.78f, 0.17f);
            areaLabel.color = new Color(0.24f, 0.15f, 0.07f, 1f);
            areaLabel.text = "AREA";

            coordinatesLabel = CreateLabel(card, "MapCoordinates", 8, TextAnchor.MiddleCenter);
            SetLabelRegion(coordinatesLabel.rectTransform, 0.29f, 0.025f, 0.71f, 0.09f);
            coordinatesLabel.color = new Color(0.96f, 0.91f, 0.79f, 1f);
            coordinatesLabel.text = "X: 0  Y: 0";

            // Keep the player marker fixed at the viewport center; the terrain texture pans.
            MapPlayerArrow arrow = CreateChild<MapPlayerArrow>(circle.transform, "PlayerMarker");
            arrow.color = new Color(1f, 0.96f, 0.72f);
            arrow.raycastTarget = false;
            marker = arrow.rectTransform;
            marker.sizeDelta = new Vector2(24f, 24f);
            marker.anchorMin = marker.anchorMax = new Vector2(0.5f, 0.5f);
            marker.anchoredPosition = Vector2.zero;
            marker.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (terrain == null)
                return;

            if (canvasRect.rect.size != lastCanvasSize)
                UpdateLayout();

            if (player == null)
            {
                marker.gameObject.SetActive(false);
                return;
            }

            Vector3 position = terrain.InverseTransformPoint(player.position);
            Vector2 uv = new Vector2(Mathf.InverseLerp(mapBounds.min.x, mapBounds.max.x, position.x),
                Mathf.InverseLerp(mapBounds.min.z, mapBounds.max.z, position.z));
            float uvSize = MapViewFraction;
            // Let UVs extend past the map at world edges so the player arrow remains
            // centered on the actual player position there as well.
            Vector2 uvMin = uv - Vector2.one * (uvSize * 0.5f);
            mapImage.uvRect = new Rect(uvMin, new Vector2(uvSize, uvSize));

            int gridX = Mathf.Clamp(Mathf.RoundToInt(position.x / tileSize), 0, areaMap != null ? areaMap.GetLength(0) - 1 : 0);
            int gridY = Mathf.Clamp(Mathf.RoundToInt(position.z / tileSize), 0, areaMap != null ? areaMap.GetLength(1) - 1 : 0);
            if (areaMap != null)
            {
                string currentAreaName = areaNames[Mathf.Clamp(areaMap[gridX, gridY], 0, areaNames.Length - 1)];
                areaLabel.text = currentAreaName;
                float areaFontScale = currentAreaName == "LOVE BOMB AREA" ? 8f : 10f;
                areaLabel.fontSize = Mathf.Max(1, Mathf.RoundToInt(areaFontScale * (card.rect.width / 184f)));
            }
            coordinatesLabel.text = $"X: {gridX}  Y: {gridY}";
            Vector3 forward = terrain.InverseTransformDirection(player.forward);
            marker.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg);
        }

        private void ToggleExpanded()
        {
            expanded = !expanded;
            backdrop.gameObject.SetActive(expanded);
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            lastCanvasSize = canvasRect.rect.size;
            float size = expanded
                ? Mathf.Min(lastCanvasSize.x, lastCanvasSize.y) * 0.82f
                : 184f;
            Vector2 anchor = expanded ? new Vector2(0.5f, 0.5f) : Vector2.one;
            card.anchorMin = card.anchorMax = card.pivot = anchor;
            card.anchoredPosition = expanded ? Vector2.zero : new Vector2(-16f, -16f);
            card.sizeDelta = new Vector2(size, size);
            float labelScale = size / 184f;
            areaLabel.fontSize = Mathf.RoundToInt(10f * labelScale);
            coordinatesLabel.fontSize = Mathf.RoundToInt(8f * labelScale);
        }

        private void OnDestroy()
        {
            if (captureRoutine != null)
            {
                StopCoroutine(captureRoutine);
                captureRoutine = null;
            }
            RestoreCaptureState();
            if (mapImage != null)
                mapImage.texture = null;
            if (mapTexture != null)
            {
                mapTexture.Release();
                Destroy(mapTexture);
            }
        }

        private static void SetLabelRegion(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static T CreateChild<T>(Transform parent, string name) where T : Graphic
        {
            GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        private static Text CreateLabel(Transform parent, string name, int size, TextAnchor alignment)
        {
            Text label = CreateChild<Text>(parent, name);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CircleMaskGraphic : MaskableGraphic
    {
        private const int Segments = 64;

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
            vertices.AddVert(center, color, new Vector2(0.5f, 0.5f));

            for (int i = 0; i < Segments; i++)
            {
                float angle = (i / (float)Segments) * Mathf.PI * 2f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vertices.AddVert(point, color, new Vector2(0.5f + Mathf.Cos(angle) * 0.5f,
                    0.5f + Mathf.Sin(angle) * 0.5f));
            }

            for (int i = 0; i < Segments; i++)
                vertices.AddTriangle(0, i + 1, (i + 1) % Segments + 1);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapPlayerArrow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            AddTriangle(vertices, 10f, new Color32(30, 18, 42, 255));
            AddTriangle(vertices, 7f, color);
        }

        private static void AddTriangle(VertexHelper vertices, float size, Color32 color)
        {
            int first = vertices.currentVertCount;
            vertices.AddVert(new Vector3(0f, size, 0f), color, Vector2.zero);
            vertices.AddVert(new Vector3(size * 0.75f, -size * 0.7f, 0f), color, Vector2.zero);
            vertices.AddVert(new Vector3(-size * 0.75f, -size * 0.7f, 0f), color, Vector2.zero);
            vertices.AddTriangle(first, first + 1, first + 2);
        }
    }
}
