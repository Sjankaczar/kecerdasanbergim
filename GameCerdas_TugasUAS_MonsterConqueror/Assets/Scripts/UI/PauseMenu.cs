using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MonsterConqueror.UI
{
    /// <summary>Pause menu built from the MainMenuPanel&Tombol artwork.</summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour
    {
        public bool IsPaused { get; private set; }

        private GameObject overlay;
        private GameObject mainButtons;
        private GameObject settingsView;
        private bool previousCursorVisible;
        private CursorLockMode previousCursorLock;
        private Sprite panelSprite;
        private Sprite buttonSprite;
        private Sprite buttonHoverSprite;
        private Camera gameCamera;
        private RenderTexture pausedFrame;
        private RenderTexture previousCameraTarget;
        private RawImage blurredWorld;
        private Material blurMaterial;
        private readonly System.Collections.Generic.List<Canvas> hiddenCanvases = new System.Collections.Generic.List<Canvas>();
        private readonly System.Collections.Generic.List<bool> canvasEnabledStates = new System.Collections.Generic.List<bool>();

        private void Awake() => BuildCanvas();

        private void Update()
        {
            if (MainMenu.IsOpen) return;
            if (WasPressed()) SetPaused(!IsPaused);
        }

        private void OnDestroy()
        {
            if (IsPaused) Time.timeScale = 1f;
            RestoreOtherCanvases();
            RestoreCamera();
            if (blurMaterial != null) Destroy(blurMaterial);
        }

        private void BuildCanvas()
        {
            panelSprite = LoadSprite("UI/PausePanel");
            buttonSprite = LoadSprite("UI/PauseButton");
            buttonHoverSprite = LoadSprite("UI/PauseButtonHover");

            GameObject root = new GameObject("PauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            overlay = new GameObject("PauseOverlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.42f);

            GameObject worldImage = new GameObject("PausedWorldBlur", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            worldImage.transform.SetParent(overlay.transform, false);
            blurredWorld = worldImage.GetComponent<RawImage>();
            Stretch(blurredWorld.rectTransform, Vector2.zero, Vector2.one);
            blurredWorld.raycastTarget = false;
            Shader blurShader = Shader.Find("MonsterConqueror/Pause Background Blur");
            if (blurShader != null)
            {
                blurMaterial = new Material(blurShader);
                blurredWorld.material = blurMaterial;
            }
            // Keep the pause art crisp while the world behind it is blurred.
            overlay.GetComponent<Image>().color = Color.clear;

            Image panel = CreateImage("PausePanel", overlay.transform, panelSprite);
            SetCenteredRect(panel.rectTransform, Vector2.zero, new Vector2(600f, 740f));

            Text title = CreateText("PausedTitle", panel.transform, "PAUSED", 38);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 0.80f);
            titleRect.anchoredPosition = new Vector2(0f, -20f);
            titleRect.sizeDelta = new Vector2(350f, 64f);
            title.color = new Color(0.28f, 0.19f, 0.10f, 1f);

            mainButtons = new GameObject("PauseButtons", typeof(RectTransform));
            mainButtons.transform.SetParent(overlay.transform, false);
            Stretch(mainButtons.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            AddMenuButton(mainButtons.transform, "Resume", 100f, () => SetPaused(false));
            AddMenuButton(mainButtons.transform, "Settings", -20f, ShowSettings);
            AddMenuButton(mainButtons.transform, "Exit", -140f, ExitGame);

            BuildSettingsView(overlay.transform);
            overlay.SetActive(false);
        }

        private void BuildSettingsView(Transform parent)
        {
            settingsView = new GameObject("SettingsView", typeof(RectTransform));
            settingsView.transform.SetParent(parent, false);
            Stretch(settingsView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            settingsView.SetActive(false);

            Text heading = CreateText("SettingsTitle", settingsView.transform, "SETTINGS", 28);
            SetCenteredRect(heading.rectTransform, new Vector2(0f, 75f), new Vector2(360f, 54f));
            heading.color = new Color(0.28f, 0.19f, 0.10f, 1f);

            Text volumeLabel = CreateText("VolumeLabel", settingsView.transform, "MASTER VOLUME", 18);
            SetCenteredRect(volumeLabel.rectTransform, new Vector2(0f, 10f), new Vector2(300f, 34f));
            volumeLabel.color = new Color(0.30f, 0.21f, 0.12f, 1f);

            GameObject sliderObject = new GameObject("MasterVolumeSlider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(settingsView.transform, false);
            SetCenteredRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0f, -35f), new Vector2(300f, 24f));
            Image track = CreateImage("Track", sliderObject.transform, null);
            Stretch(track.rectTransform, Vector2.zero, Vector2.one);
            track.color = new Color(0.26f, 0.19f, 0.12f, 0.7f);
            Image fill = CreateImage("Fill", sliderObject.transform, null);
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill.color = new Color(0.80f, 0.56f, 0.19f, 1f);
            GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handleObject.transform.SetParent(sliderObject.transform, false);
            Image handle = handleObject.GetComponent<Image>();
            handle.color = new Color(0.98f, 0.83f, 0.51f, 1f);
            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = AudioListener.volume;
            slider.fillRect = fillRect;
            slider.handleRect = handleObject.GetComponent<RectTransform>();
            slider.targetGraphic = handle;
            slider.onValueChanged.AddListener(value => AudioListener.volume = value);

            AddMenuButton(settingsView.transform, "Back", -150f, HideSettings);
        }

        private void AddMenuButton(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
        {
            GameObject item = new GameObject(label + "Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            SetCenteredRect(rect, new Vector2(0f, y), new Vector2(350f, 98f));

            Image image = item.GetComponent<Image>();
            image.sprite = buttonSprite;
            // Both button sprites occupy the same RectTransform, so hover never changes button size.
            image.preserveAspect = false;
            Button button = item.GetComponent<Button>();
            button.targetGraphic = image;
            // Hover uses the gold artwork; keyboard selection stays on the normal
            // sprite so it never adds a separate outline around the button.
            button.transition = Selectable.Transition.SpriteSwap;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.spriteState = new SpriteState
            {
                highlightedSprite = buttonHoverSprite,
                pressedSprite = buttonHoverSprite,
                selectedSprite = buttonSprite
            };
            button.onClick.AddListener(action);

            Text text = CreateText(label + "Label", item.transform, label.ToUpperInvariant(), 24);
            Stretch(text.rectTransform, new Vector2(0.12f, 0.1f), new Vector2(0.88f, 0.9f));
            text.color = new Color(0.30f, 0.20f, 0.12f, 1f);
        }

        private void ShowSettings()
        {
            mainButtons.SetActive(false);
            settingsView.SetActive(true);
        }

        private void HideSettings()
        {
            settingsView.SetActive(false);
            mainButtons.SetActive(true);
        }

        private void ExitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetPaused(bool value)
        {
            if (IsPaused == value) return;
            IsPaused = value;
            Time.timeScale = value ? 0f : 1f;

            if (value)
            {
                UpgradePanel.ClosePanel();
                FindFirstObjectByType<MonsterConqueror.AI.PlayerCameraFollow>()?.CancelOrbit();
                HideOtherCanvases();
                CapturePausedWorld();
                if (overlay != null) overlay.SetActive(true);
                previousCursorVisible = Cursor.visible;
                previousCursorLock = Cursor.lockState;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                if (overlay != null) overlay.SetActive(false);
                RestoreOtherCanvases();
                RestoreCamera();
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisible;
                if (settingsView != null) settingsView.SetActive(false);
                if (mainButtons != null) mainButtons.SetActive(true);
            }
        }

        private void HideOtherCanvases()
        {
            hiddenCanvases.Clear();
            canvasEnabledStates.Clear();
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            Canvas pauseCanvas = overlay != null ? overlay.GetComponentInParent<Canvas>() : null;
            foreach (Canvas canvas in canvases)
            {
                if (canvas == null || canvas == pauseCanvas) continue;
                hiddenCanvases.Add(canvas);
                canvasEnabledStates.Add(canvas.enabled);
                canvas.enabled = false;
            }
        }

        private void RestoreOtherCanvases()
        {
            for (int i = 0; i < hiddenCanvases.Count; i++)
                if (hiddenCanvases[i] != null) hiddenCanvases[i].enabled = canvasEnabledStates[i];
            hiddenCanvases.Clear();
            canvasEnabledStates.Clear();
        }

        private void CapturePausedWorld()
        {
            gameCamera = Camera.main;
            if (gameCamera == null || blurredWorld == null) return;
            previousCameraTarget = gameCamera.targetTexture;
            pausedFrame = new RenderTexture(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height), 24, RenderTextureFormat.Default);
            pausedFrame.name = "PauseMenuWorldFrame";
            pausedFrame.antiAliasing = 1;
            gameCamera.targetTexture = pausedFrame;
            // Render one paused frame into the texture, then immediately restore the
            // camera's display target so Unity continues rendering to Display 1.
            gameCamera.Render();
            gameCamera.targetTexture = previousCameraTarget;
            blurredWorld.texture = pausedFrame;
        }

        private void RestoreCamera()
        {
            if (gameCamera != null) gameCamera.targetTexture = previousCameraTarget;
            if (blurredWorld != null) blurredWorld.texture = null;
            if (pausedFrame != null)
            {
                pausedFrame.Release();
                Destroy(pausedFrame);
                pausedFrame = null;
            }
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            return image;
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
        }

        private static Text CreateText(string name, Transform parent, string value, int size)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            item.transform.SetParent(parent, false);
            Text text = item.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size - 8);
            text.resizeTextMaxSize = size;
            return text;
        }

        private static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static bool WasPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) return Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }
    }
}
