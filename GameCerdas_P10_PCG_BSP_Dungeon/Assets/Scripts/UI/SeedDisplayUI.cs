using UnityEngine;
using UnityEngine.UI;

public class SeedDisplayUI : MonoBehaviour
{
    private Text seedText;
    private Text goalReachedText;
    private GameObject goalPanelObject;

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

        seedText.text = "seed: " + seed;
    }

    public void ShowGoalReached()
    {
        if (goalReachedText == null)
        {
            BuildUI();
        }

        goalPanelObject.SetActive(true);
    }

    public void HideGoalReached()
    {
        if (goalPanelObject != null)
        {
            goalPanelObject.SetActive(false);
        }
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

        GameObject textObject = new GameObject("SeedText");
        textObject.transform.SetParent(canvasObject.transform, false);

        seedText = textObject.AddComponent<Text>();
        seedText.font = GetBuiltinFont();
        seedText.fontSize = 32;
        seedText.color = Color.white;
        seedText.alignment = TextAnchor.UpperLeft;
        seedText.horizontalOverflow = HorizontalWrapMode.Overflow;
        seedText.verticalOverflow = VerticalWrapMode.Overflow;
        seedText.raycastTarget = false;

        RectTransform rect = seedText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, -24f);
        rect.sizeDelta = new Vector2(400f, 60f);

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);

        goalPanelObject = new GameObject("GoalReachedPanel");
        goalPanelObject.transform.SetParent(canvasObject.transform, false);

        Image goalPanel = goalPanelObject.AddComponent<Image>();
        goalPanel.color = new Color(0.02f, 0.08f, 0.1f, 0.88f);
        goalPanel.raycastTarget = false;

        RectTransform panelRect = goalPanel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(900f, 150f);

        GameObject goalTextObject = new GameObject("GoalReachedText");
        goalTextObject.transform.SetParent(goalPanelObject.transform, false);

        goalReachedText = goalTextObject.AddComponent<Text>();
        goalReachedText.font = GetBuiltinFont();
        goalReachedText.fontSize = 48;
        goalReachedText.fontStyle = FontStyle.Bold;
        goalReachedText.color = Color.white;
        goalReachedText.alignment = TextAnchor.MiddleCenter;
        goalReachedText.horizontalOverflow = HorizontalWrapMode.Overflow;
        goalReachedText.verticalOverflow = VerticalWrapMode.Overflow;
        goalReachedText.raycastTarget = false;
        goalReachedText.text = "GOAL BERHASIL DICAPAI!";

        RectTransform goalRect = goalReachedText.rectTransform;
        goalRect.anchorMin = Vector2.zero;
        goalRect.anchorMax = Vector2.one;
        goalRect.offsetMin = new Vector2(24f, 12f);
        goalRect.offsetMax = new Vector2(-24f, -12f);

        Outline goalOutline = goalTextObject.AddComponent<Outline>();
        goalOutline.effectColor = Color.black;
        goalOutline.effectDistance = new Vector2(3f, -3f);
        goalPanelObject.SetActive(false);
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
