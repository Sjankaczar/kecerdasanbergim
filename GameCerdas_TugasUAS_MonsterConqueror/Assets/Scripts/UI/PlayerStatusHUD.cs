using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Player status HUD: level medallion on the left, stacked HP / stamina / EXP bars on the right.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerStatusHUD : MonoBehaviour
    {
        private const float Padding = 18f;
        private const float BoardScale = 0.68f;

        private CombatantHealth playerHealth;
        private PlayerRuntimeStats stats;
        private PlayerExperience experience;
        private PlayerInteractionController inventory;
        private DeveloperProgressState progress;
        private Text meatCount, resourceInfo;
        private bool subscribed;

        private HudPolygon healthFill;
        private HudPolygon staminaFill;
        private HudPolygon experienceFill;
        private HudPolygon healthHighlight;
        private HudPolygon staminaHighlight;
        private HudPolygon experienceHighlight;
        private HudArc experienceArc;
        private Text healthValue;
        private Text staminaValue;
        private Text staminaWarning;
        private Text experienceLabel;
        private Text levelNumber;

        private void Awake()
        {
            playerHealth = GetComponent<CombatantHealth>();
            stats = GetComponent<PlayerRuntimeStats>();
            experience = GetComponent<PlayerExperience>();
            inventory = GetComponent<PlayerInteractionController>();
            progress = GetComponent<DeveloperProgressState>();
            Build();
            if (!GetComponent<CombatFeedback>()) gameObject.AddComponent<CombatFeedback>();
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (playerHealth == null) playerHealth = GetComponent<CombatantHealth>();
            if (stats == null) stats = GetComponent<PlayerRuntimeStats>();
            if (experience == null) experience = GetComponent<PlayerExperience>();
            if (!subscribed) Subscribe();
            Refresh();
        }

        private void Subscribe()
        {
            if (playerHealth != null) playerHealth.HealthChanged += OnHealthChanged;
            if (experience != null) experience.ExperienceChanged += OnExperienceChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (playerHealth != null) playerHealth.HealthChanged -= OnHealthChanged;
            if (experience != null) experience.ExperienceChanged -= OnExperienceChanged;
            subscribed = false;
        }

        private void OnHealthChanged(CombatantHealth _)
        {
            Refresh();
        }

        private void OnExperienceChanged(PlayerExperience _)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (inventory)
            {
                meatCount.text = $"MEAT  {inventory.Meat}     [H] Makan";
                bool notice = Time.time < inventory.NoticeUntil;
                resourceInfo.text = notice ? inventory.MeatNotice : $"MATERIAL  {(progress ? progress.MonsterMaterials : 0)}";
                resourceInfo.color = !notice ? new Color(1,.85f,.56f) :
                    inventory.MeatNotice.StartsWith("+") ? new Color(.58f,1,.68f) : new Color(1,.6f,.38f);
            }
            if (playerHealth != null)
            {
                float ratio = playerHealth.MaxHealth > 0
                    ? Mathf.Clamp01((float)playerHealth.CurrentHealth / playerHealth.MaxHealth)
                    : 0f;
                healthFill.Ratio = ratio;
                healthHighlight.Ratio = ratio;
                healthValue.text = playerHealth.CurrentHealth + " / " + playerHealth.MaxHealth;
            }

            if (stats != null)
            {
                float ratio = stats.MaxStamina > 0f ? Mathf.Clamp01(stats.Stamina / stats.MaxStamina) : 0f;
                staminaFill.Ratio = ratio;
                staminaHighlight.Ratio = ratio;
                staminaValue.text = Mathf.RoundToInt(stats.Stamina) + " / " + Mathf.RoundToInt(stats.MaxStamina);
                bool low = Time.time < stats.LowStaminaUntil;
                staminaWarning.enabled = low;
                staminaValue.color = low ? new Color(1f,.54f,.33f) : Rgb(0xF5,0xF7,0xF8);
            }

            if (experience != null)
            {
                experienceFill.Ratio = experience.Progress;
                experienceHighlight.Ratio = experience.Progress;
                experienceArc.Sweep = 360f * experience.Progress;
                experienceLabel.text = "EXP " + Mathf.RoundToInt(experience.Progress * 100f) + "%";
                levelNumber.text = experience.Level.ToString();
            }
        }

        private void Build()
        {
            GameObject root = new GameObject("PlayerStatusCanvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            root.GetComponent<GraphicRaycaster>().enabled = false;

            Transform board = CreateBoard(root.transform);

            BuildTopTab(board);
            BuildHealthBar(board);
            BuildStaminaBar(board);
            BuildExperienceBar(board);
            BuildResources(board);
            BuildMedallion(board);
        }

        private void BuildResources(Transform board)
        {
            Transform row = CreateLayer(board, "Supplies");
            AddPolygon(row,"Frame",HudDesign.Polygon(240,232,782,232,758,281,240,281),GoldFrame,Border,2);
            AddPolygon(row,"Inset",HudDesign.Polygon(244,236,775,236,755,277,244,277),Slate,Border,1);
            var ivory = HudGradient.Solid(new Color(1,.94f,.76f));
            AddPolygon(row,"Bone",HudDesign.Polygon(277,265,289,253,294,258,282,270),ivory,Color.clear,0);
            AddDisc(row,"BoneL",277,266,4,ivory,false,Color.clear,0);
            AddDisc(row,"BoneR",282,271,4,ivory,false,Color.clear,0);
            AddDisc(row,"Roast",295,251,12,Vertical(new[]{new Color(1,.71f,.23f),new Color(.75f,.24f,.06f)},0,1),false,Border,1);
            meatCount = AddText(row,"Meat",318,264,TextAnchor.MiddleLeft,23);
            resourceInfo = AddText(row,"Material",735,264,TextAnchor.MiddleRight,21);
        }

        private static Transform CreateBoard(Transform parent)
        {
            GameObject board = new GameObject("PlayerStatusBoard", typeof(RectTransform));
            board.transform.SetParent(parent, false);
            RectTransform rect = board.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(Padding, -Padding);
            rect.sizeDelta = new Vector2(HudDesign.Width, HudDesign.Height);
            rect.localScale = new Vector3(BoardScale, BoardScale, 1f);
            return board.transform;
        }

        private void BuildTopTab(Transform parent)
        {
            AddPolygon(parent, "TabOuter", HudDesign.Polygon(210, 54, 468, 54, 484, 74, 210, 74), GoldFrame, Border, 2f);
            AddPolygon(parent, "TabInner", HudDesign.Polygon(215, 60, 463, 60, 474, 74, 215, 74), Slate, Color.clear, 0f);
        }

        private void BuildHealthBar(Transform parent)
        {
            Transform group = CreateLayer(parent, "ComponentHealthBar");
            AddPolygon(group, "FrameOuter", HudDesign.Polygon(225, 74, 916, 74, 938, 104, 916, 134, 225, 134), GoldFrame, Border, 2f);
            AddPolygon(group, "FrameBevel", HudDesign.Polygon(230, 80, 911, 80, 929, 104, 911, 128, 230, 128), GoldBevel, Color.clear, 0f);
            AddPolygon(group, "Track", HudDesign.Polygon(234, 83, 908, 83, 924, 104, 908, 125, 234, 125), Slate, Color.clear, 0f);

            healthFill = AddPolygon(group, "Fill", HudDesign.Polygon(234, 83, 908, 83, 924, 104, 908, 125, 234, 125),
                Vertical(new[] { Rgb(0xD1, 0x38, 0x2E), Rgb(0xB3, 0x24, 0x1D), Rgb(0x7E, 0x16, 0x11) }, 0f, 0.45f, 1f),
                Color.clear, 0f);
            healthFill.revealMinX = 234f;
            healthFill.revealMaxX = 924f;

            healthHighlight = AddPolygon(group, "Highlight", HudDesign.Polygon(236, 84, 907, 84, 912, 90, 236, 90),
                HudGradient.Solid(new Color(1f, 1f, 1f, 0.16f)), Color.clear, 0f);
            healthHighlight.revealMinX = 234f;
            healthHighlight.revealMaxX = 924f;

            Text label = AddText(group, "Label", 304f, 113f, TextAnchor.MiddleLeft, 25);
            label.text = "HP";

            healthValue = AddText(group, "Value", 875f, 113f, TextAnchor.MiddleRight, 25);
        }

        private void BuildStaminaBar(Transform parent)
        {
            Transform group = CreateLayer(parent, "ComponentStaminaBar");
            AddPolygon(group, "FrameOuter", HudDesign.Polygon(225, 134, 852, 134, 872, 160, 852, 186, 225, 186), GoldFrame, Border, 2f);
            AddPolygon(group, "FrameBevel", HudDesign.Polygon(230, 139, 848, 139, 864, 160, 848, 181, 230, 181), GoldBevel, Color.clear, 0f);
            AddPolygon(group, "Track", HudDesign.Polygon(234, 142, 845, 142, 859, 160, 845, 178, 234, 178), Slate, Color.clear, 0f);

            staminaFill = AddPolygon(group, "Fill", HudDesign.Polygon(234, 142, 845, 142, 859, 160, 845, 178, 234, 178),
                Vertical(new[] { Rgb(0x93, 0xB8, 0x32), Rgb(0x76, 0x99, 0x21), Rgb(0x4F, 0x69, 0x12) }, 0f, 0.45f, 1f),
                Color.clear, 0f);
            staminaFill.revealMinX = 234f;
            staminaFill.revealMaxX = 859f;

            staminaHighlight = AddPolygon(group, "Highlight", HudDesign.Polygon(236, 143, 844, 143, 848, 148, 236, 148),
                HudGradient.Solid(new Color(1f, 1f, 1f, 0.16f)), Color.clear, 0f);
            staminaHighlight.revealMinX = 234f;
            staminaHighlight.revealMaxX = 859f;

            Text label = AddText(group, "Label", 304f, 168f, TextAnchor.MiddleLeft, 21);
            label.text = "STAMINA";

            staminaValue = AddText(group, "Value", 822f, 168f, TextAnchor.MiddleRight, 21);
            staminaWarning = AddText(group, "LowStamina", 267f, 168f, TextAnchor.MiddleLeft, 22);
            staminaWarning.text = "STAMINA TIDAK CUKUP";
            staminaWarning.color = new Color(1f,.78f,.35f);
            staminaWarning.enabled = false;
        }

        private void BuildExperienceBar(Transform parent)
        {
            Transform group = CreateLayer(parent, "ComponentExperienceBar");
            AddPolygon(group, "FrameOuter", HudDesign.Polygon(210, 186, 806, 186, 786, 226, 210, 226), GoldFrame, Border, 2f);
            AddPolygon(group, "LabelHousing", HudDesign.Polygon(225, 191, 460, 191, 446, 219, 225, 219), Slate, Color.clear, 0f);
            AddPolygon(group, "Track", HudDesign.Polygon(467, 192, 794, 192, 779, 218, 453, 218), Slate, Rgb(0x6B, 0x59, 0x36), 1.5f);

            experienceFill = AddPolygon(group, "Fill", HudDesign.Polygon(467, 192, 794, 192, 779, 218, 453, 218),
                Vertical(new[] { Rgb(0xF7, 0xC9, 0x48), Rgb(0xE0, 0xA5, 0x26), Rgb(0xB0, 0x7A, 0x12) }, 0f, 0.5f, 1f),
                Color.clear, 0f);
            experienceFill.revealMinX = 453f;
            experienceFill.revealMaxX = 794f;

            experienceHighlight = AddPolygon(group, "Highlight", HudDesign.Polygon(469, 194, 722, 194, 722, 199, 466, 199),
                HudGradient.Solid(new Color(1f, 1f, 1f, 0.22f)), Color.clear, 0f);
            experienceHighlight.revealMinX = 453f;
            experienceHighlight.revealMaxX = 794f;

            experienceLabel = AddText(group, "Percent", 304f, 213f, TextAnchor.MiddleLeft, 19);
        }

        private void BuildMedallion(Transform parent)
        {
            Transform crest = CreateLayer(parent, "LevelMedallion");

            AddPolygon(crest, "SpikeNorth", HudDesign.Polygon(154, 18, 136, 52, 172, 52), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeEast", HudDesign.Polygon(294, 150, 260, 132, 260, 168), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeWest", HudDesign.Polygon(14, 150, 48, 132, 48, 168), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeNorthWest", HudDesign.Polygon(62, 60, 66, 88, 90, 64), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeNorthEast", HudDesign.Polygon(246, 60, 242, 88, 218, 64), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeSouthWest", HudDesign.Polygon(62, 240, 66, 212, 90, 236), GoldRing, Border, 2f);
            AddPolygon(crest, "SpikeSouthEast", HudDesign.Polygon(246, 240, 242, 212, 218, 236), GoldRing, Border, 2f);

            AddDisc(crest, "OuterRing", 154f, 150f, 108f, GoldRing, false, Border, 2.5f);
            AddDisc(crest, "InnerRecess", 154f, 150f, 93f, HudGradient.Solid(Rgb(0x18, 0x22, 0x28)), false, Rgb(0x5A, 0x49, 0x2C), 2f);

            GameObject arcObject = CreateLayer(crest, "ExperienceArc").gameObject;
            experienceArc = arcObject.AddComponent<HudArc>();
            experienceArc.raycastTarget = false;
            experienceArc.center = HudDesign.Point(154f, 150f);
            experienceArc.radius = 84f;
            experienceArc.thickness = 14f;
            experienceArc.startAngle = 90f;
            experienceArc.fill = HudGradient.Vertical(
                new[] { Rgb(0x2E, 0x8F, 0xB3), Rgb(0x56, 0xC5, 0xE6), Rgb(0x8B, 0xE3, 0xFC) },
                new[] { 0f, 0.5f, 1f });

            AddDisc(crest, "CorePlate", 154f, 150f, 75f,
                Vertical(new[] { Rgb(0x35, 0x46, 0x50), Rgb(0x23, 0x30, 0x38), Rgb(0x18, 0x22, 0x28) }, 0f, 0.75f, 1f),
                true, Rgb(0x48, 0x5B, 0x66), 2f);

            Text levelCaption = AddText(crest, "LevelCaption", 154f, 114f, TextAnchor.MiddleCenter, 25);
            levelCaption.text = "LV";

            levelNumber = AddText(crest, "LevelNumber", 154f, 182f, TextAnchor.MiddleCenter, 74);

            AddPolygon(crest, "ShieldOuter", HudDesign.Polygon(116, 228, 192, 228, 198, 254, 176, 268, 132, 268, 110, 254), GoldFrame, Border, 2f);
            AddPolygon(crest, "ShieldInner", HudDesign.Polygon(121, 233, 187, 233, 192, 251, 174, 262, 134, 262, 116, 251), Slate, Color.clear, 0f);

            Text shieldLabel = AddText(crest, "ShieldLabel", 154f, 254f, TextAnchor.MiddleCenter, 18);
            shieldLabel.text = "EXP";
        }

        private static readonly HudGradient GoldFrame = Vertical(
            new[] { Rgb(0xEF, 0xE0, 0xBE), Rgb(0xCD, 0xB6, 0x86), Rgb(0x9E, 0x87, 0x59), Rgb(0x76, 0x62, 0x3D) },
            0f, 0.35f, 0.7f, 1f);

        private static readonly HudGradient GoldBevel = Vertical(
            new[] { Rgb(0x5E, 0x4D, 0x30), Rgb(0x8C, 0x77, 0x4E), Rgb(0xDF, 0xCC, 0xA2) },
            0f, 0.5f, 1f);

        private static readonly HudGradient GoldRing = Vertical(
            new[] { Rgb(0xF3, 0xE5, 0xC5), Rgb(0xCB, 0xB3, 0x82), Rgb(0x9A, 0x83, 0x56), Rgb(0x6B, 0x59, 0x36) },
            0f, 0.3f, 0.7f, 1f);

        private static readonly HudGradient Slate = Vertical(
            new[] { Rgb(0x1E, 0x28, 0x2E), Rgb(0x2B, 0x39, 0x42), Rgb(0x22, 0x2E, 0x35) },
            0f, 0.5f, 1f);

        private static readonly Color Border = Rgb(0x3D, 0x31, 0x1C);

        private static Transform CreateLayer(Transform parent, string name)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(HudDesign.Width, HudDesign.Height);
            return item.transform;
        }

        private HudPolygon AddPolygon(Transform parent, string name, Vector2[] points, HudGradient fill,
            Color outline, float outlineWidth)
        {
            Transform layer = CreateLayer(parent, name);
            HudPolygon polygon = layer.gameObject.AddComponent<HudPolygon>();
            polygon.raycastTarget = false;
            polygon.points = points;
            polygon.fill = fill;
            polygon.outlineColor = outline;
            polygon.outlineWidth = outlineWidth;
            return polygon;
        }

        private HudDisc AddDisc(Transform parent, string name, float x, float y, float radius,
            HudGradient fill, bool radial, Color outline, float outlineWidth)
        {
            Transform layer = CreateLayer(parent, name);
            HudDisc disc = layer.gameObject.AddComponent<HudDisc>();
            disc.raycastTarget = false;
            disc.center = HudDesign.Point(x, y);
            disc.radius = radius;
            disc.fill = fill;
            disc.radial = radial;
            disc.outlineColor = outline;
            disc.outlineWidth = outlineWidth;
            return disc;
        }

        private Text AddText(Transform parent, string name, float x, float y, TextAnchor alignment, int size)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            item.transform.SetParent(parent, false);

            Text text = item.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = Rgb(0xF5, 0xF7, 0xF8);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);

            bool rightAligned = alignment == TextAnchor.MiddleRight;
            bool centered = alignment == TextAnchor.MiddleCenter;
            float pivotX = rightAligned ? 1f : centered ? 0.5f : 0f;
            rect.pivot = new Vector2(pivotX, 0.5f);
            rect.anchoredPosition = HudDesign.Point(x, y - size * 0.34f);
            rect.sizeDelta = new Vector2(280f, size + 12f);
            return text;
        }

        private static HudGradient Vertical(Color[] colors, params float[] stops)
        {
            return HudGradient.Vertical(colors, stops);
        }

        private static Color Rgb(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
