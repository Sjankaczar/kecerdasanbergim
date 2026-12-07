using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Runtime combat HUD built from regular uGUI objects under a screen-space Canvas.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombatHUD : MonoBehaviour
    {
        private CombatantHealth playerHealth;
        private PlayerRuntimeStats stats;
        private PlayerInteractionController interaction;
        private Canvas canvas;
        private Text healthText;
        private Text staminaText;
        private Text controlsText;
        private Text interactionText;
        private Image interactionPanel;

        private void Awake()
        {
            playerHealth = GetComponent<CombatantHealth>();
            stats = GetComponent<PlayerRuntimeStats>();
            interaction = GetComponent<PlayerInteractionController>();
            BuildCanvas();
        }

        private void Update()
        {
            if (playerHealth == null) playerHealth = GetComponent<CombatantHealth>();
            if (stats == null) stats = GetComponent<PlayerRuntimeStats>();
            if (interaction == null) interaction = GetComponent<PlayerInteractionController>();

            if (playerHealth != null)
                healthText.text = $"HP  {playerHealth.CurrentHealth} / {playerHealth.MaxHealth}";
            staminaText.text = stats != null ? $"Stamina  {stats.Stamina:0} / {stats.MaxStamina:0}" : "";

            bool hasInteraction = interaction != null && interaction.CurrentTarget != null;
            interactionPanel.gameObject.SetActive(hasInteraction);
            if (hasInteraction)
                interactionText.text = $"[E] {interaction.CurrentTarget.InteractionPrompt}";
        }

        private void BuildCanvas()
        {
            GameObject root = new GameObject("PlayerCombatCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.GetComponent<GraphicRaycaster>().enabled = false;

            Image panel = CreateImage("PlayerStatusPanel", root.transform, new Color(0.035f, 0.045f, 0.065f, 0.78f));
            SetRect(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -104f), new Vector2(360f, 112f));
            healthText = CreateLabel("HealthText", panel.transform, 22, TextAnchor.MiddleLeft);
            SetRect(healthText.rectTransform, new Vector2(0f, 0.72f), Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, 0f));
            staminaText = CreateLabel("StaminaText", panel.transform, 20, TextAnchor.MiddleLeft);
            SetRect(staminaText.rectTransform, new Vector2(0f, 0.43f), new Vector2(1f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, 0f));
            controlsText = CreateLabel("ControlsText", panel.transform, 15, TextAnchor.MiddleLeft);
            controlsText.text = "J Attack  ·  K Heavy  ·  Space Jump  ·  Ctrl Dodge\nShift Sprint  ·  E Interact  ·  Q Commands";
            SetRect(controlsText.rectTransform, Vector2.zero, new Vector2(1f, 0.43f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(-28f, -4f));

            interactionPanel = CreateImage("InteractionPromptPanel", root.transform, new Color(0.035f, 0.045f, 0.065f, 0.88f));
            SetRect(interactionPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(420f, 44f));
            interactionText = CreateLabel("InteractionPromptText", interactionPanel.transform, 20, TextAnchor.MiddleCenter);
            SetRect(interactionText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, -4f));
            interactionPanel.gameObject.SetActive(false);
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateLabel(string name, Transform parent, int size, TextAnchor alignment)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            item.transform.SetParent(parent, false);
            Text label = item.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null) label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            Outline outline = item.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.025f, 0.04f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);
            return label;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
