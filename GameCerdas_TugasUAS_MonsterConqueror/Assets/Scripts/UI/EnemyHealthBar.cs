using MonsterConqueror.AI;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterConqueror.UI
{
    /// <summary>World-space health bar displayed above a spawned enemy.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float heightAboveGround = 1.8f;
        [SerializeField, Min(0.1f)] private float displayDistance = 12f;
        [SerializeField, Min(0f)] private float followSmoothTime = 0.06f;
        public float DisplayDistance => displayDistance;
        private CombatantHealth health;
        private RectTransform canvasRect;
        private Image fill;
        private Camera viewCamera;
        private Transform playerTarget;
        private float nextPlayerLookupTime;
        private Vector3 followVelocity;

        private void Awake()
        {
            health = GetComponent<CombatantHealth>();
            BuildBar();
        }

        private void OnEnable()
        {
            if (health == null) health = GetComponent<CombatantHealth>();
            if (health != null)
            {
                health.HealthChanged += Refresh;
                health.Died += OnDied;
                Refresh(health);
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.HealthChanged -= Refresh;
                health.Died -= OnDied;
            }
        }

        public void Configure(float enemyHeight)
        {
            heightAboveGround = Mathf.Max(0.1f, enemyHeight + 0.3f);
            if (canvasRect != null) canvasRect.localPosition = Vector3.up * heightAboveGround;
        }

        public void SetPlayerTarget(Transform target)
        {
            playerTarget = target;
            UpdateVisibility();
        }

        private void Update()
        {
            if (playerTarget == null && Time.time >= nextPlayerLookupTime)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerTarget = player.transform;
                nextPlayerLookupTime = Time.time + 1f;
            }

            UpdateVisibility();
        }

        private void LateUpdate()
        {
            if (canvasRect == null) return;

            Vector3 targetPosition = transform.position + Vector3.up * heightAboveGround;
            if (followSmoothTime <= 0f)
                canvasRect.position = targetPosition;
            else
                canvasRect.position = Vector3.SmoothDamp(
                    canvasRect.position, targetPosition, ref followVelocity, followSmoothTime);

            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) return;

            // Keep the bar parallel to the screen. Looking at the camera's position
            // tilts each bar differently as the camera or enemy moves, which makes
            // its apparent angle and width change across the view.
            canvasRect.rotation = viewCamera.transform.rotation;
        }

        private void UpdateVisibility()
        {
            if (canvasRect == null) return;
            bool show = health != null && !health.IsDead && playerTarget != null &&
                (playerTarget.position - transform.position).sqrMagnitude <= displayDistance * displayDistance;
            if (canvasRect.gameObject.activeSelf != show)
                canvasRect.gameObject.SetActive(show);
        }

        private void BuildBar()
        {
            GameObject canvasObject = new GameObject("EnemyHealthCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.localPosition = Vector3.up * heightAboveGround;
            canvasRect.localRotation = Quaternion.identity;
            canvasRect.localScale = Vector3.one * 0.01f;
            canvasRect.sizeDelta = new Vector2(150f, 18f);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            GameObject backgroundObject = new GameObject("HealthBarBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backgroundObject.transform.SetParent(canvasObject.transform, false);
            RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            Image background = backgroundObject.GetComponent<Image>();
            background.color = new Color(0.08f, 0.045f, 0.04f, 0.95f);
            background.raycastTarget = false;

            GameObject fillObject = new GameObject("HealthBarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObject.transform.SetParent(backgroundObject.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            fill = fillObject.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.color = new Color(0.36f, 0.82f, 0.28f, 1f);
            fill.raycastTarget = false;
        }

        private void Refresh(CombatantHealth currentHealth)
        {
            if (fill == null || currentHealth == null) return;
            float ratio = currentHealth.MaxHealth > 0
                ? Mathf.Clamp01((float)currentHealth.CurrentHealth / currentHealth.MaxHealth)
                : 0f;
            fill.fillAmount = ratio;
            fill.color = Color.Lerp(new Color(0.86f, 0.18f, 0.12f, 1f), new Color(0.36f, 0.82f, 0.28f, 1f), ratio);
        }

        private void OnDied(CombatantHealth _)
        {
            if (canvasRect != null) canvasRect.gameObject.SetActive(false);
        }
    }
}
