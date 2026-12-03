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
        private const float Padding = 8f;
        private const float HeaderHeight = 28f;
        private RectTransform canvasRect;
        private RectTransform card;
        private RawImage mapImage;
        private RectTransform marker;
        private Text title;
        private Image backdrop;
        private Transform terrain;
        private Transform player;
        private Bounds mapBounds;
        private Vector2 lastCanvasSize;
        private bool expanded;

        public void SetTerrain(GameObject terrainObject)
        {
            terrain = terrainObject.transform;
            mapBounds = terrainObject.GetComponent<MeshFilter>().sharedMesh.bounds;
            mapImage.texture = terrainObject.GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
            UpdateLayout();
        }

        public void SetPlayer(Transform newPlayer)
        {
            player = newPlayer;
            marker.gameObject.SetActive(player != null);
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
            panel.color = new Color(0.09f, 0.10f, 0.15f, 0.98f);
            card = panel.rectTransform;
            Button toggle = panel.gameObject.AddComponent<Button>();
            toggle.targetGraphic = panel;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            toggle.onClick.AddListener(ToggleExpanded);

            mapImage = CreateChild<RawImage>(card, "TerrainMap");
            mapImage.raycastTarget = false;
            Stretch(mapImage.rectTransform, new Vector2(Padding, Padding), new Vector2(-Padding, -HeaderHeight));

            title = CreateLabel(card, "MapTitle", 15, TextAnchor.UpperLeft);
            Stretch(title.rectTransform, new Vector2(Padding, 0f), new Vector2(-Padding, -4f));

            MapPlayerArrow arrow = CreateChild<MapPlayerArrow>(mapImage.transform, "PlayerMarker");
            arrow.color = new Color(1f, 0.96f, 0.72f);
            arrow.raycastTarget = false;
            marker = arrow.rectTransform;
            marker.sizeDelta = new Vector2(24f, 24f);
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
            marker.anchorMin = marker.anchorMax = uv;
            marker.anchoredPosition = Vector2.zero;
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
            Vector2 mapSize = new Vector2(mapBounds.size.x, mapBounds.size.z);
            Vector2 limit = expanded ? lastCanvasSize * 0.82f : new Vector2(196f, 166f);
            limit -= new Vector2(Padding * 2f, HeaderHeight + Padding);
            float scale = Mathf.Min(limit.x / mapSize.x, limit.y / mapSize.y);
            Vector2 anchor = expanded ? new Vector2(0.5f, 0.5f) : Vector2.one;
            card.anchorMin = card.anchorMax = card.pivot = anchor;
            card.anchoredPosition = expanded ? Vector2.zero : new Vector2(-16f, -16f);
            card.sizeDelta = mapSize * scale + new Vector2(Padding * 2f, HeaderHeight + Padding);
            title.text = expanded ? "Peta dunia · Kecilkan" : "Peta · Perbesar";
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
