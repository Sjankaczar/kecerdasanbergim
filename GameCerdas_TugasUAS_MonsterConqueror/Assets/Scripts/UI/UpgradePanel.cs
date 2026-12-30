using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace MonsterConqueror.UI
{
    /// <summary>Attribute upgrade screen, opened with U while exploring.</summary>
    [DisallowMultipleComponent]
    public sealed class UpgradePanel : MonoBehaviour
    {
        private static readonly PlayerAttribute[] Attributes =
        {
            PlayerAttribute.Strength, PlayerAttribute.Agility, PlayerAttribute.Vitality,
            PlayerAttribute.Intelligence, PlayerAttribute.Defense, PlayerAttribute.Luck
        };
        private static readonly string[] Names =
            { "STRENGTH", "AGILITY", "VITALITY", "INTELLIGENCE", "DEFENSE", "LUCK" };
        private static readonly string[] IconPaths =
        {
            "UI/Upgrade/IconStrength", "UI/Upgrade/IconAgility", "UI/Upgrade/IconVitality",
            "UI/Upgrade/IconIntelligence", "UI/Upgrade/IconDefense", "UI/Upgrade/IconLuck"
        };
        private static readonly string[] MaterialIconPaths =
        {
            "UI/Upgrade/IconBone", "UI/Upgrade/IconMeat", "UI/Upgrade/IconHide"
        };
        // Jenis material: 0 = bone, 1 = meat, 2 = hide.
        private const int BoneMaterial = 0, MeatMaterial = 1, HideMaterial = 2;
        // Tiap atribut memakai satu jenis material saja supaya biayanya bervariasi.
        private static readonly int[] BaseCosts = { 3, 3, 4, 3, 4, 5 };
        private static readonly int[] PrimaryMaterials =
        {
            BoneMaterial, MeatMaterial, MeatMaterial, HideMaterial, BoneMaterial, HideMaterial
        };
        private static readonly Color Ink = new Color(.25f, .17f, .09f);
        private static readonly Color Green = new Color(.18f, .43f, .16f);
        private static readonly Color Red = new Color(.62f, .2f, .13f);
        public static bool Open { get; private set; }

        private DeveloperProgressState progress;
        private PlayerRuntimeStats stats;
        private GameObject canvasObject;
        private readonly Text[] materialCountTexts = new Text[3];
        private readonly Image[] materialIcons = new Image[3];
        private readonly Text[] cardTexts = new Text[6];
        private readonly Text[] costTexts = new Text[6];
        private readonly Text[] levelTexts = new Text[6];
        private readonly Text[] valueTexts = new Text[6];
        private readonly Button[] upgradeButtons = new Button[6];
        private readonly Image[] upgradeButtonImages = new Image[6];
        private readonly Text[] upgradeButtonLabels = new Text[6];
        private Sprite upgradeSprite;
        private Sprite closeSprite;
        private Sprite upgradeAllSprite;
        private readonly Sprite[] attributeSprites = new Sprite[6];
        private readonly Sprite[] materialSprites = new Sprite[3];
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;

        private void Awake()
        {
            progress = GetComponent<DeveloperProgressState>();
            stats = GetComponent<PlayerRuntimeStats>();
            Build();
            canvasObject.SetActive(false);
        }

        private void OnDestroy() { Open = false; }

        private void Update()
        {
            if (Time.timeScale <= 0f || GetComponent<CombatantHealth>()?.IsDead == true)
            {
                if (Open) SetOpen(false);
                return;
            }
            if (Open) Refresh();
            if (!PressedUpgradeKey()) return;
            SetOpen(!Open);
        }

        public static void ClosePanel()
        {
            foreach (UpgradePanel panel in FindObjectsByType<UpgradePanel>(FindObjectsSortMode.None))
                panel.SetOpen(false);
            Open = false;
        }

        private void SetOpen(bool value)
        {
            if (Open == value && canvasObject && canvasObject.activeSelf == value) return;
            if (value)
            {
                FindFirstObjectByType<MonsterConqueror.AI.PlayerCameraFollow>()?.CancelOrbit();
                previousCursorLock = Cursor.lockState;
                previousCursorVisible = Cursor.visible;
            }
            Open = value;
            if (value) CampaignPanel.ClosePanel();
            if (canvasObject) canvasObject.SetActive(value);
            if (value)
            {
                Refresh();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisible;
            }
        }

        private void Build()
        {
            EnsureEventSystem();
            upgradeSprite = LoadSprite("UI/Upgrade/UpgradeButton");
            closeSprite = LoadSprite("UI/Upgrade/UpgradeClose");
            upgradeAllSprite = LoadSprite("UI/Upgrade/UpgradeAll");
            for (int i = 0; i < attributeSprites.Length; i++)
                attributeSprites[i] = LoadSprite(IconPaths[i]);
            for (int i = 0; i < materialSprites.Length; i++)
                materialSprites[i] = LoadSprite(MaterialIconPaths[i]);
            Sprite panelSprite = LoadSprite("UI/Upgrade/UpgradePanel");

            canvasObject = new GameObject("UpgradeCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 125;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            GameObject backdrop = new GameObject("UpgradePanelArt", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            backdrop.transform.SetParent(canvasObject.transform, false);
            Image art = backdrop.GetComponent<Image>();
            art.sprite = panelSprite;
            art.preserveAspect = true;
            art.raycastTarget = false;
            RectTransform panelRect = backdrop.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            float canvasScale = Mathf.Sqrt((Screen.width / 1920f) * (Screen.height / 1080f));
            // Match the companion roster's large, centered presentation while keeping
            // the complete frame and its footer inside the viewport.
            const float panelScreenRatio = .90f;
            float scale = Mathf.Min(Screen.width * panelScreenRatio / canvasScale / 1344f,
                Screen.height * panelScreenRatio / canvasScale / 756f);
            panelRect.sizeDelta = new Vector2(1344f, 756f);
            panelRect.localScale = Vector3.one * scale;
            panelRect.anchoredPosition = new Vector2(0f,
                -Screen.height * .035f / (canvasScale * scale));

            Text heading = AddText(backdrop.transform, "AttributeUpgradeTitle", "ATTRIBUTE UPGRADE", 29, Ink);
            // Center the heading in the blue plaque, clear of its top trim.
            SetDesignRect(heading.rectTransform, 390, 116, 564, 44);
            heading.fontSize = 27;
            BuildMaterialCounters(backdrop.transform);

            for (int i = 0; i < Attributes.Length; i++)
                BuildCard(backdrop.transform, i);

            AddFooterButton(backdrop.transform, "Close", "CLOSE", closeSprite,
                new Rect(916, 605, 112, 32), () => SetOpen(false));
            AddFooterButton(backdrop.transform, "UpgradeAll", "UPGRADE ALL", upgradeAllSprite,
                new Rect(1039.92f, 605, 111.08f, 32), UpgradeAll);
        }

        private void BuildCard(Transform parent, int index)
        {
            int column = index % 3;
            int row = index / 3;
            float left = 151f + column * 352f;
            float top = 253f + row * 190f;

            GameObject iconObject = new GameObject(Names[index] + "Icon", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(parent, false);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = attributeSprites[index];
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            // Keep the icon centered in its 82x82 frame while reducing its visible size.
            SetDesignRect(icon.rectTransform, left + 28, top + (row == 1 ? 15 : 36), 57, 57);

            Text name = AddText(parent, Names[index] + "Name", Names[index], 18, Ink, TextAnchor.MiddleLeft);
            SetDesignRect(name.rectTransform, left + 110, top + (row == 1 ? 5 : 25), 220, 27);
            levelTexts[index] = AddText(parent, Names[index] + "Level", "LV. 1  →  LV. 2", 16, Ink, TextAnchor.MiddleLeft);
            SetDesignRect(levelTexts[index].rectTransform, left + 110, top + (row == 1 ? 32 : 52), 216, 22);
            valueTexts[index] = AddText(parent, Names[index] + "Value", "+0 → +0", 14, Ink, TextAnchor.MiddleLeft);
            SetDesignRect(valueTexts[index].rectTransform, left + 110, top + (row == 1 ? 54 : 74), 216, 20);

            costTexts[index] = AddText(parent, Names[index] + "Cost", "BONE  3", 12, Ink, TextAnchor.MiddleLeft);
            // Angka biaya bisa membesar di level tinggi; kecilkan otomatis bila terlalu panjang.
            costTexts[index].resizeTextForBestFit = true;
            costTexts[index].resizeTextMinSize = 8;
            costTexts[index].resizeTextMaxSize = 12;
            SetDesignRect(costTexts[index].rectTransform, left + 20, top + (row == 1 ? 97 : 120), 158, 18);
            cardTexts[index] = AddText(parent, Names[index] + "Availability", "[AFFORDABLE]", 10, Green, TextAnchor.MiddleLeft);
            SetDesignRect(cardTexts[index].rectTransform, left + 20, top + (row == 1 ? 115 : 138), 158, 14);

            upgradeButtons[index] = AddButton(parent, Names[index] + "UpgradeButton", "UPGRADE", upgradeSprite,
                new Rect(left + 190, top + (row == 1 ? 97 : 120), 126, 34), () => UpgradeOne(index), out upgradeButtonLabels[index]);
            upgradeButtonLabels[index].fontSize = 12;
            upgradeButtonImages[index] = upgradeButtons[index].GetComponent<Image>();
        }

        private void BuildMaterialCounters(Transform parent)
        {
            const float firstLeft = 538f;
            const float groupSpacing = 90f;
            for (int i = 0; i < materialCountTexts.Length; i++)
            {
                float left = firstLeft + i * groupSpacing;
                materialCountTexts[i] = AddText(parent, "MaterialCount" + i, "0", 20, Ink);
                SetDesignRect(materialCountTexts[i].rectTransform, left, 200, 44, 42);
                materialCountTexts[i].fontSize = 19;

                GameObject iconObject = new GameObject("MaterialIcon" + i, typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                iconObject.transform.SetParent(parent, false);
                materialIcons[i] = iconObject.GetComponent<Image>();
                materialIcons[i].sprite = materialSprites[i];
                materialIcons[i].preserveAspect = true;
                materialIcons[i].raycastTarget = false;
                SetDesignRect(materialIcons[i].rectTransform, left + 47, 206, 30, 30);
            }
        }

        private void AddFooterButton(Transform parent, string objectName, string label, Sprite sprite,
            Rect bounds, UnityEngine.Events.UnityAction action)
        {
            AddButton(parent, objectName, label, sprite, bounds, action, out _);
        }

        private Button AddButton(Transform parent, string objectName, string label, Sprite sprite,
            Rect bounds, UnityEngine.Events.UnityAction action, out Text labelText)
        {
            GameObject obj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = objectName == "UpgradeAll";
            Button button = obj.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(action);
            SetDesignRect(obj.GetComponent<RectTransform>(), bounds.x, bounds.y, bounds.width, bounds.height);
            labelText = AddText(obj.transform, objectName + "Label", label, 14, Ink);
            Stretch(labelText.rectTransform, new Vector2(.08f, .12f), new Vector2(.92f, .88f));
            labelText.fontSize = Mathf.RoundToInt(objectName == "UpgradeAll" ? 12f : 14f);
            return button;
        }

        private void Refresh()
        {
            if (!stats || !progress) return;
            materialCountTexts[0].text = progress.BoneMaterials.ToString("N0");
            materialCountTexts[1].text = progress.MeatMaterials.ToString("N0");
            materialCountTexts[2].text = progress.HideMaterials.ToString("N0");
            for (int i = 0; i < Attributes.Length; i++)
            {
                PlayerAttribute attribute = Attributes[i];
                int level = stats.GetUpgradeLevel(attribute);
                float current = stats.GetAttributeValue(attribute);
                float next = current + stats.GetUpgradeIncrease(attribute);
                bool capped = !stats.CanUpgrade(attribute);
                bool affordable = !capped && CanAfford(i, level);
                string unit = stats.GetAttributeUnit(attribute);
                levelTexts[i].text = capped ? $"LV. {level}  MAX" : $"LV. {level}  →  LV. {level + 1}";
                valueTexts[i].text = $"{Format(current)} {unit}  →  {Format(next)} {unit}";
                costTexts[i].text = capped ? "MAX LEVEL" : CostLabel(i, level);
                cardTexts[i].text = capped ? "[MAX LEVEL]" : affordable ? "[AFFORDABLE]" : "[NOT ENOUGH]";
                cardTexts[i].color = affordable ? Green : Red;
                upgradeButtons[i].interactable = affordable;
                upgradeButtonLabels[i].color = affordable ? Color.white : new Color(.72f, .72f, .72f);
                upgradeButtonImages[i].color = affordable ? Color.white : new Color(.58f, .58f, .58f);
            }
        }

        private void UpgradeOne(int index)
        {
            int level = stats.GetUpgradeLevel(Attributes[index]);
            if (level >= 99 || !CanAfford(index, level)) return;
            if (!stats.ApplyUpgrade(Attributes[index])) return;
            PayCost(index, level);
            Refresh();
        }

        private void UpgradeAll()
        {
            for (int i = 0; i < Attributes.Length; i++) UpgradeOne(i);
        }

        private static int GetCost(int index, int level) => BaseCosts[index] + Mathf.Max(0, level - 1) * 2;

        private static string MaterialLabel(int material) =>
            material == BoneMaterial ? "BONE" : material == MeatMaterial ? "MEAT" : "HIDE";

        private static string CostLabel(int index, int level) =>
            $"{MaterialLabel(PrimaryMaterials[index])}  {GetCost(index, level):N0}";

        private int GetMaterialCount(int material) =>
            material == BoneMaterial ? progress.BoneMaterials :
            material == MeatMaterial ? progress.MeatMaterials : progress.HideMaterials;

        private void AddMaterial(int material, int amount)
        {
            if (material == BoneMaterial) progress.AddBoneMaterials(amount);
            else if (material == MeatMaterial) progress.AddMeatMaterials(amount);
            else progress.AddHideMaterials(amount);
        }

        private bool CanAfford(int index, int level) =>
            GetMaterialCount(PrimaryMaterials[index]) >= GetCost(index, level);

        private void PayCost(int index, int level) =>
            AddMaterial(PrimaryMaterials[index], -GetCost(index, level));
        private static string Format(float value) => value.ToString(value % 1f == 0f ? "0" : "0.##");

        private static Text AddText(Transform parent, string name, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            obj.transform.SetParent(parent, false);
            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.resizeTextForBestFit = false;
            text.resizeTextMinSize = Mathf.Max(10, size - 5);
            text.resizeTextMaxSize = size;
            return text;
        }

        private static void SetDesignRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x + width * .5f - 672f, 378f - y - height * .5f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string path)
        {
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (!texture) return null;

            Rect spriteRect = new Rect(0, 0, texture.width, texture.height);
            if (path == "UI/Upgrade/UpgradeAll")
            {
                // Crop the transparent padding proportionally in case Unity's
                // texture importer resizes this non-power-of-two image.
                float scaleX = texture.width / 390f;
                float scaleY = texture.height / 160f;
                spriteRect = new Rect(15f * scaleX, 30f * scaleY,
                    361f * scaleX, 104f * scaleY);
            }

            return Sprite.Create(texture, spriteRect, new Vector2(.5f, .5f), 100f);
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject events = new GameObject("UpgradeUIEventSystem");
            events.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }

        private static bool PressedUpgradeKey()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) return Keyboard.current.uKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.U);
#else
            return false;
#endif
        }
    }
}
