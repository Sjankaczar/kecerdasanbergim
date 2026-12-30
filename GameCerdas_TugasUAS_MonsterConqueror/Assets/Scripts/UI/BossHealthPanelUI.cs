using System.Globalization;
using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>Top-center status panel for the nearest enemy. World-space bars remain independent.</summary>
    [DisallowMultipleComponent]
    public sealed class BossHealthPanelUI : MonoBehaviour
    {
        private const float DefaultEnemyDisplayDistance = 12f;
        private const float SearchInterval = 0.35f;

        private RectTransform panelRect;
        private GameObject panelObject;
        private Image healthFill;
        private Image threatIcon;
        private Text nameLabel;
        private Text healthLabel;
        private Text threatLabel;
        private Transform player;
        private CombatantHealth trackedEnemy;
        private float nextSearchTime;
        private float defeatedAt = -1f;

        public static BossHealthPanelUI EnsureExists(Transform parent)
        {
            BossHealthPanelUI existing = parent.GetComponentInChildren<BossHealthPanelUI>();
            if (existing != null)
                return existing;

            GameObject manager = new GameObject("BossHealthPanelUI");
            manager.transform.SetParent(parent, false);
            return manager.AddComponent<BossHealthPanelUI>();
        }

        private void Awake()
        {
            BuildPanel();
        }

        private void Update()
        {
            if (Time.time >= nextSearchTime)
                FindPlayerAndEnemy();

            if (trackedEnemy == null)
            {
                SetPanelVisible(false);
                return;
            }

            if (trackedEnemy.IsDead && defeatedAt < 0f)
                defeatedAt = Time.time;
            if (trackedEnemy.IsDead && Time.time - defeatedAt >= 3f)
            {
                trackedEnemy = null;
                SetPanelVisible(false);
                return;
            }

            float displayDistance = GetDisplayDistance(trackedEnemy);
            bool inRange = player != null &&
                (player.position - trackedEnemy.transform.position).sqrMagnitude <= displayDistance * displayDistance;
            SetPanelVisible(inRange);
            if (inRange)
                RefreshHealth(trackedEnemy);
        }

        private void FindPlayerAndEnemy()
        {
            nextSearchTime = Time.time + SearchInterval;
            if (player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject == null)
                    playerObject = GameObject.Find("Player");
                if (playerObject != null)
                    player = playerObject.transform;
            }

            CombatantHealth nearestEnemy = null;
            float nearestDistance = float.MaxValue;
            CombatantHealth[] enemies = FindObjectsByType<CombatantHealth>();
            foreach (CombatantHealth candidate in enemies)
            {
                if (candidate == null || (candidate.IsDead && candidate != trackedEnemy) ||
                    !candidate.gameObject.activeInHierarchy || candidate.GetComponent<EnemyCombatAI>() == null)
                    continue;

                float displayDistance = GetDisplayDistance(candidate);
                float distance = player != null
                    ? (player.position - candidate.transform.position).sqrMagnitude
                    : float.MaxValue;
                if (distance <= displayDistance * displayDistance && distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestEnemy = candidate;
                }
            }

            if (trackedEnemy != nearestEnemy)
            {
                trackedEnemy = nearestEnemy;
                defeatedAt = -1f;
                if (trackedEnemy != null)
                {
                    EnemyCombatAI enemyAI = trackedEnemy.GetComponent<EnemyCombatAI>();
                    nameLabel.text = FormatEnemyName(trackedEnemy.name, enemyAI != null ? enemyAI.Level : 1);
                    RefreshHealth(trackedEnemy);
                }
            }
        }

        private void BuildPanel()
        {
            Texture2D backgroundTexture = Resources.Load<Texture2D>("UI/BossPanelBackground");
            Texture2D fillTexture = Resources.Load<Texture2D>("UI/BossPanelHealthFill");
            Texture2D threatIconTexture = Resources.Load<Texture2D>("UI/BossPanelThreatIcon");
            if (backgroundTexture == null || fillTexture == null || threatIconTexture == null)
            {
                Debug.LogWarning("Boss panel art is missing from Resources/UI.", this);
                enabled = false;
                return;
            }

            GameObject canvasObject = new GameObject("BossHealthPanelCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 130;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite backgroundSprite = Sprite.Create(backgroundTexture,
                new Rect(0f, 0f, backgroundTexture.width, backgroundTexture.height), new Vector2(0.5f, 0.5f), 100f);
            Sprite fillSprite = Sprite.Create(fillTexture,
                new Rect(0f, 0f, fillTexture.width, fillTexture.height), new Vector2(0.5f, 0.5f), 100f);
            Sprite threatIconSprite = Sprite.Create(threatIconTexture,
                new Rect(0f, 0f, threatIconTexture.width, threatIconTexture.height), new Vector2(0.5f, 0.5f), 100f);

            panelObject = new GameObject("BossHealthPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObject.transform.SetParent(canvasObject.transform, false);
            panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -8f);
            panelRect.sizeDelta = new Vector2(270f, 270f * 410f / 1242f);
            Image background = panelObject.GetComponent<Image>();
            background.sprite = backgroundSprite;
            background.preserveAspect = true;
            background.raycastTarget = false;

            GameObject fillObject = new GameObject("BossHealthFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObject.transform.SetParent(panelObject.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(77f / 1242f, (410f - 256f) / 410f);
            fillRect.anchorMax = new Vector2(1165f / 1242f, (410f - 185f) / 410f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            healthFill = fillObject.GetComponent<Image>();
            healthFill.sprite = fillSprite;
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFill.raycastTarget = false;

            nameLabel = CreateLabel(panelRect, "BossName", 9, new Color(0.945f, 0.902f, 0.769f, 1f));
            nameLabel.resizeTextForBestFit = true;
            nameLabel.resizeTextMinSize = 5;
            nameLabel.resizeTextMaxSize = 9;
            nameLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameLabel.rectTransform.anchorMin = new Vector2(0.13f, 0.58f);
            nameLabel.rectTransform.anchorMax = new Vector2(0.87f, 0.81f);
            nameLabel.rectTransform.offsetMin = nameLabel.rectTransform.offsetMax = Vector2.zero;

            healthLabel = CreateLabel(panelRect, "BossHealthText", 16, new Color(1f, 0.953f, 0.933f, 1f));
            healthLabel.resizeTextForBestFit = false;
            healthLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            healthLabel.rectTransform.anchorMin = new Vector2(0.25f, 0.34f);
            healthLabel.rectTransform.anchorMax = new Vector2(0.75f, 0.59f);
            healthLabel.rectTransform.offsetMin = healthLabel.rectTransform.offsetMax = Vector2.zero;

            GameObject iconObject = new GameObject("ThreatIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(panelRect, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(418f / 1242f, (410f - 349f) / 410f);
            iconRect.anchorMax = new Vector2(488f / 1242f, (410f - 288f) / 410f);
            iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
            threatIcon = iconObject.GetComponent<Image>();
            threatIcon.sprite = threatIconSprite;
            threatIcon.preserveAspect = true;
            threatIcon.raycastTarget = false;

            Color iconMarkColor = new Color(0.42f, 0.165f, 0.141f, 1f);
            CreateSolidMark(panelRect, "ThreatIconStem", new Vector2(448.5f / 1242f, (410f - 330f) / 410f),
                new Vector2(455.5f / 1242f, (410f - 311f) / 410f), iconMarkColor);
            GameObject dotObject = new GameObject("ThreatIconDot", typeof(RectTransform), typeof(ThreatDotGraphic));
            dotObject.transform.SetParent(panelRect, false);
            RectTransform dotRect = dotObject.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(448f / 1242f, (410f - 342f) / 410f);
            dotRect.anchorMax = new Vector2(456f / 1242f, (410f - 334f) / 410f);
            dotRect.offsetMin = dotRect.offsetMax = Vector2.zero;
            ThreatDotGraphic threatDot = dotObject.GetComponent<ThreatDotGraphic>();
            threatDot.color = iconMarkColor;
            threatDot.raycastTarget = false;

            threatLabel = CreateLabel(panelRect, "ThreatText", 8, new Color(0.91f, 0.44f, 0.37f, 1f));
            threatLabel.resizeTextForBestFit = true;
            threatLabel.resizeTextMinSize = 5;
            threatLabel.resizeTextMaxSize = 8;
            threatLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            threatLabel.fontStyle = FontStyle.Normal;
            threatLabel.alignment = TextAnchor.MiddleLeft;
            threatLabel.rectTransform.anchorMin = new Vector2(510f / 1242f, (410f - 354f) / 410f);
            threatLabel.rectTransform.anchorMax = new Vector2(840f / 1242f, (410f - 298f) / 410f);
            threatLabel.rectTransform.offsetMin = threatLabel.rectTransform.offsetMax = Vector2.zero;
            panelObject.SetActive(false);
        }

        private static Text CreateLabel(Transform parent, string objectName, int fontSize, Color color)
        {
            GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private static void CreateSolidMark(Transform parent, string objectName, Vector2 anchorMin,
            Vector2 anchorMax, Color color)
        {
            GameObject mark = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            mark.transform.SetParent(parent, false);
            RectTransform rect = mark.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = mark.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private void RefreshHealth(CombatantHealth health)
        {
            if (health == null)
                return;

            healthFill.fillAmount = health.MaxHealth > 0
                ? Mathf.Clamp01((float)health.CurrentHealth / health.MaxHealth)
                : 0f;
            healthLabel.text = $"{health.CurrentHealth.ToString("N0", CultureInfo.InvariantCulture)} / {health.MaxHealth.ToString("N0", CultureInfo.InvariantCulture)}";

            EnemyCombatAI enemyAI = health.GetComponent<EnemyCombatAI>();
            CombatantHealth playerHealth = player != null ? player.GetComponent<CombatantHealth>() : null;
            int effectiveDamage = enemyAI != null && playerHealth != null
                ? Mathf.Max(1, enemyAI.AttackDamage - playerHealth.Defense)
                : 0;
            int hitsToKillPlayer = effectiveDamage > 0 && playerHealth.MaxHealth > 0
                ? Mathf.CeilToInt((float)playerHealth.MaxHealth / effectiveDamage)
                : int.MaxValue;

            string level = health.IsDead ? "DEFEATED"
                : hitsToKillPlayer <= 4 ? "DANGER"
                : hitsToKillPlayer <= 10 ? "MEDIUM"
                : "LOW";
            threatLabel.text = $"LV {enemyAI.Level}   {level}";
            Color levelColor = level == "DANGER"
                ? new Color(0.91f, 0.44f, 0.37f, 1f)
                : level == "MEDIUM"
                    ? new Color(0.941f, 0.694f, 0.29f, 1f)
                    : new Color(0.498f, 0.831f, 0.541f, 1f);
            threatLabel.color = levelColor;
            threatIcon.color = levelColor;
        }

        private sealed class ThreatDotGraphic : MaskableGraphic
        {
            private const int Segments = 20;

            protected override void OnPopulateMesh(VertexHelper vertexHelper)
            {
                vertexHelper.Clear();
                Rect rect = GetPixelAdjustedRect();
                Vector2 center = rect.center;
                float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
                UIVertex vertex = UIVertex.simpleVert;
                vertex.color = color;
                vertex.position = center;
                vertexHelper.AddVert(vertex);

                for (int i = 0; i < Segments; i++)
                {
                    float angle = (i / (float)Segments) * Mathf.PI * 2f;
                    vertex.position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    vertexHelper.AddVert(vertex);
                }

                for (int i = 0; i < Segments; i++)
                    vertexHelper.AddTriangle(0, i + 1, (i + 1) % Segments + 1);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelObject != null && panelObject.activeSelf != visible)
                panelObject.SetActive(visible);
        }

        private static string FormatEnemyName(string objectName, int level)
        {
            string[] parts = objectName.Split('_');
            int end = parts.Length;
            while (end > 0 && int.TryParse(parts[end - 1], out _))
                end--;

            string rawName = string.Join(" ", parts, 0, end);
            var spacedName = new System.Text.StringBuilder(rawName.Length + 8);
            for (int i = 0; i < rawName.Length; i++)
            {
                if (i > 0 && char.IsUpper(rawName[i]) && char.IsLower(rawName[i - 1]))
                    spacedName.Append(' ');
                spacedName.Append(rawName[i]);
            }

            return spacedName.ToString().ToUpperInvariant() + " - LV " + level;
        }

        private static float GetDisplayDistance(CombatantHealth enemy)
        {
            EnemyHealthBar healthBar = enemy != null ? enemy.GetComponent<EnemyHealthBar>() : null;
            return healthBar != null ? healthBar.DisplayDistance : DefaultEnemyDisplayDistance;
        }
    }
}
