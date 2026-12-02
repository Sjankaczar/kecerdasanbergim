using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Bottom-centre EXP bar bound to the active PlayerExperience component.</summary>
    [DisallowMultipleComponent]
    public sealed class ExperienceBarUI : MonoBehaviour
    {
        private Image fillImage;
        private RectTransform fillRect;
        private Text levelText;
        private Text experienceText;
        private PlayerExperience source;

        public static ExperienceBarUI EnsureInstance(PlayerExperience experience)
        {
            ExperienceBarUI ui = FindAnyObjectByType<ExperienceBarUI>();
            if (ui == null)
                ui = new GameObject("ExperienceBarUI").AddComponent<ExperienceBarUI>();
            ui.Bind(experience);
            return ui;
        }

        private void Awake()
        {
            BuildUI();
        }

        private void OnDestroy()
        {
            if (source != null)
                source.ExperienceChanged -= Refresh;
        }

        public void Bind(PlayerExperience experience)
        {
            if (source == experience)
            {
                if (source != null)
                {
                    source.ExperienceChanged -= Refresh;
                    source.ExperienceChanged += Refresh;
                }
                Refresh(source);
                return;
            }

            if (source != null)
                source.ExperienceChanged -= Refresh;

            source = experience;
            if (source != null)
                source.ExperienceChanged += Refresh;
            Refresh(source);
        }

        private void BuildUI()
        {
            if (fillImage != null && fillRect != null && levelText != null && experienceText != null) return;

            Transform existingCanvas = transform.Find("ExperienceCanvas");
            if (existingCanvas != null)
            {
                Transform existingFill = existingCanvas.Find("ExperienceFrame/ExperienceTrack/ExperienceFill");
                Transform existingLevel = existingCanvas.Find("ExperienceFrame/ExperienceLevel");
                Transform existingValue = existingCanvas.Find("ExperienceFrame/ExperienceValue");
                if (existingFill != null && existingLevel != null && existingValue != null)
                {
                    fillImage = existingFill.GetComponent<Image>();
                    fillRect = existingFill.GetComponent<RectTransform>();
                    levelText = existingLevel.GetComponent<Text>();
                    experienceText = existingValue.GetComponent<Text>();
                    return;
                }
            }

            GameObject canvasObject = new GameObject("ExperienceCanvas");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 101;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject frame = CreateImage("ExperienceFrame", canvasObject.transform,
                new Color(0.105f, 0.075f, 0.14f, 0.94f));
            RectTransform frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.5f, 0f);
            frameRect.anchorMax = new Vector2(0.5f, 0f);
            frameRect.pivot = new Vector2(0.5f, 0f);
            frameRect.anchoredPosition = new Vector2(0f, 34f);
            frameRect.sizeDelta = new Vector2(560f, 42f);
            Outline frameOutline = frame.AddComponent<Outline>();
            frameOutline.effectColor = new Color(0.42f, 0.3f, 0.58f, 0.9f);
            frameOutline.effectDistance = new Vector2(1.5f, -1.5f);
            frameOutline.useGraphicAlpha = true;

            GameObject track = CreateImage("ExperienceTrack", frame.transform,
                new Color(0.045f, 0.04f, 0.06f, 1f));
            RectTransform trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = Vector2.zero;
            trackRect.anchorMax = Vector2.one;
            trackRect.offsetMin = new Vector2(4f, 4f);
            trackRect.offsetMax = new Vector2(-4f, -4f);

            GameObject fill = CreateImage("ExperienceFill", track.transform,
                new Color(0.27f, 0.72f, 0.67f, 1f));
            fillImage = fill.GetComponent<Image>();
            fillImage.type = Image.Type.Simple;
            fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            levelText = CreateLabel("ExperienceLevel", frame.transform, 20, TextAnchor.MiddleLeft);
            RectTransform levelRect = levelText.rectTransform;
            levelRect.anchorMin = new Vector2(0f, 0f);
            levelRect.anchorMax = new Vector2(0f, 1f);
            levelRect.pivot = new Vector2(0f, 0.5f);
            levelRect.anchoredPosition = new Vector2(14f, 0f);
            levelRect.sizeDelta = new Vector2(86f, 34f);

            experienceText = CreateLabel("ExperienceValue", frame.transform, 18, TextAnchor.MiddleCenter);
            RectTransform xpRect = experienceText.rectTransform;
            xpRect.anchorMin = Vector2.zero;
            xpRect.anchorMax = Vector2.one;
            xpRect.offsetMin = new Vector2(88f, 0f);
            xpRect.offsetMax = new Vector2(-8f, 0f);
        }

        private void Refresh(PlayerExperience experience)
        {
            if (experience == null) return;
            if (fillImage == null || fillRect == null || levelText == null || experienceText == null)
                BuildUI();
            fillRect.anchorMax = new Vector2(experience.Progress, 1f);
            levelText.text = "LV " + experience.Level;
            experienceText.text = $"EXP  {experience.CurrentExperience} / {experience.ExperienceToNextLevel}";
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return item;
        }

        private static Text CreateLabel(string name, Transform parent, int size, TextAnchor alignment)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            item.transform.SetParent(parent, false);
            Text label = item.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            Outline outline = item.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.025f, 0.06f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);
            return label;
        }
    }
}
