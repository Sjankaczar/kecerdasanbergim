using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Small, temporary material pickup cards shown at the bottom-right of the screen.</summary>
    [DisallowMultipleComponent]
    public sealed class ItemNotificationUI : MonoBehaviour
    {
        private const float CardWidth = 460f;
        private const float CardHeight = 138f;
        private const float RightInset = 24f;
        private const float BottomInset = 24f;
        private const float Gap = 8f;
        private const float Lifetime = 4f;

        private readonly List<Entry> entries = new List<Entry>();
        private Sprite frame;
        private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        private Font font;
        private RectTransform stack;

        private sealed class Entry
        {
            public RectTransform Rect;
        }

        private void Awake()
        {
            BuildCanvas();
            frame = Resources.Load<Sprite>("UI/Items/ItemNotificationFrame");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            LoadIcon("BONE MATERIAL", "UI/Upgrade/IconBone");
            LoadIcon("MEAT", "UI/Upgrade/IconMeat");
            LoadIcon("HIDE", "UI/Upgrade/IconHide");
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Item Notification Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            var stackObject = new GameObject("Notification Stack", typeof(RectTransform));
            stackObject.transform.SetParent(canvasObject.transform, false);
            stack = stackObject.GetComponent<RectTransform>();
            stack.anchorMin = new Vector2(1f, 0f);
            stack.anchorMax = new Vector2(1f, 0f);
            stack.pivot = new Vector2(1f, 0f);
            stack.anchoredPosition = Vector2.zero;
            stack.sizeDelta = Vector2.zero;
        }

        private void LoadIcon(string label, string resourcePath)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture != null)
                icons[label] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
        }

        public void Show(string itemName, int amount)
        {
            if (amount <= 0) return;

            var card = new GameObject(itemName + " Notification", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(stack, false);
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);

            var background = card.GetComponent<Image>();
            background.sprite = frame;
            background.type = Image.Type.Simple;
            background.preserveAspect = true;
            background.raycastTarget = false;

            if (icons.TryGetValue(itemName, out var icon))
            {
                var iconObject = new GameObject("Item Icon", typeof(RectTransform), typeof(Image));
                iconObject.transform.SetParent(card.transform, false);
                var iconRect = iconObject.GetComponent<RectTransform>();
                iconRect.anchorMin = iconRect.anchorMax = new Vector2(.17f, .5f);
                iconRect.pivot = new Vector2(.5f, .5f);
                iconRect.anchoredPosition = new Vector2(-6f, 0f);
                iconRect.sizeDelta = new Vector2(72f, 72f);
                var iconImage = iconObject.GetComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
            }

            CreateLabel(card.transform, "Item Name", itemName, new Vector2(.36f, .55f), new Vector2(.93f, .88f), 25, FontStyle.Bold);
            CreateLabel(card.transform, "Item Amount", "x" + amount, new Vector2(.36f, .12f), new Vector2(.93f, .57f), 37, FontStyle.Bold);

            var entry = new Entry { Rect = rect };
            entries.Insert(0, entry);
            LayoutEntries();
            StartCoroutine(RemoveAfter(entry));
        }

        private void CreateLabel(Transform parent, string objectName, string value, Vector2 min, Vector2 max, int size, FontStyle style)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = new Color(.24f, .16f, .08f);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
        }

        private IEnumerator RemoveAfter(Entry entry)
        {
            yield return new WaitForSecondsRealtime(Lifetime);
            if (entry.Rect)
                Destroy(entry.Rect.gameObject);
            entries.Remove(entry);
            LayoutEntries();
        }

        private void LayoutEntries()
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Rect)
                    entries[i].Rect.anchoredPosition = new Vector2(-RightInset, BottomInset + i * (CardHeight + Gap));
        }
    }
}
