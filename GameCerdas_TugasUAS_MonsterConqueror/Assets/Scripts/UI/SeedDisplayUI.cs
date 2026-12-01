using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>
    /// HUD kecil yang menampilkan seed dunia yang sedang aktif,
    /// plus hint tombol R untuk mengacak ulang dunia saat bermain.
    /// </summary>
    public class SeedDisplayUI : MonoBehaviour
    {
        private Text seedText;

        public static SeedDisplayUI CreateInstance()
        {
            GameObject root = new GameObject("SeedDisplayUI");
            return root.AddComponent<SeedDisplayUI>();
        }

        private void Awake()
        {
            BuildUI();
        }

        public void SetSeed(int seed)
        {
            if (seedText == null)
            {
                BuildUI();
            }

            seedText.text = "Seed: " + seed;
        }

        private void BuildUI()
        {
            if (seedText != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("SeedCanvas");
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            seedText = CreateLabel(canvasObject.transform, "SeedText", 32, FontStyle.Bold);
            RectTransform seedRect = seedText.rectTransform;
            seedRect.anchorMin = new Vector2(0f, 1f);
            seedRect.anchorMax = new Vector2(0f, 1f);
            seedRect.pivot = new Vector2(0f, 1f);
            seedRect.anchoredPosition = new Vector2(24f, -24f);
            seedRect.sizeDelta = new Vector2(500f, 40f);

            Text hint = CreateLabel(canvasObject.transform, "HintText", 20, FontStyle.Normal);
            hint.text = "Tekan R: acak ulang dunia (ganti seed)";
            hint.color = new Color(1f, 1f, 1f, 0.75f);
            RectTransform hintRect = hint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 1f);
            hintRect.anchorMax = new Vector2(0f, 1f);
            hintRect.pivot = new Vector2(0f, 1f);
            hintRect.anchoredPosition = new Vector2(24f, -66f);
            hintRect.sizeDelta = new Vector2(500f, 30f);
        }

        private static Text CreateLabel(Transform parent, string name, int fontSize, FontStyle style)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);

            Text label = textObject.AddComponent<Text>();
            label.font = GetBuiltinFont();
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = Color.white;
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            Outline outline = textObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);

            return label;
        }

        private static Font GetBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            return font;
        }
    }
}
