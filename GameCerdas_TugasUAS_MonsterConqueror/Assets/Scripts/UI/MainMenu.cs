using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MonsterConqueror.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private GameObject overlay;
        private GameObject mainButtons;
        private GameObject controlsView;
        private GameObject settingsView;
        private RawImage blurredWorld;
        private Image fallbackBackground;
        private Material blurMaterial;
        private RenderTexture worldFrame;
        private Camera captureCamera;
        private RenderTexture previousCameraTarget;
        private Vector3 previousCameraPosition;
        private Quaternion previousCameraRotation;
        private float previousCameraFieldOfView;
        private bool previousCameraOrthographic;
        private float previousTimeScale = 1f;
        private bool previousCursorVisible;
        private CursorLockMode previousCursorLock;
        private bool closed;

        private Sprite panelSprite;
        private Sprite buttonSprite;
        private Sprite buttonHoverSprite;
        private Sprite logoSprite;
        private Sprite frameSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<MainMenu>() != null) return;
            new GameObject("MainMenu").AddComponent<MainMenu>();
        }

        private void Awake()
        {
            if (IsOpen)
            {
                Destroy(gameObject);
                return;
            }

            IsOpen = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            previousCursorVisible = Cursor.visible;
            previousCursorLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            BuildCanvas();
            StartCoroutine(CaptureWorldRoutine());
        }

        private void OnDestroy()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            ReleaseWorldFrame();
            if (blurMaterial != null)
            {
                Destroy(blurMaterial);
                blurMaterial = null;
            }
        }

        private void BuildCanvas()
        {
            panelSprite = LoadSprite("UI/PausePanel");
            buttonSprite = LoadSprite("UI/PauseButton");
            buttonHoverSprite = LoadSprite("UI/PauseButtonHover");
            logoSprite = LoadSprite("UI/MainMenuLogo");
            frameSprite = LoadSprite("UI/MainMenuFrame");
            EnsureEventSystem();

            GameObject root = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            overlay = new GameObject("MainMenuOverlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(root.transform, false);
            Stretch(overlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            fallbackBackground = overlay.GetComponent<Image>();
            fallbackBackground.color = new Color(0.07f, 0.06f, 0.055f, 1f);

            GameObject worldImage = new GameObject("MenuWorldBlur", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            worldImage.transform.SetParent(overlay.transform, false);
            blurredWorld = worldImage.GetComponent<RawImage>();
            Stretch(blurredWorld.rectTransform, Vector2.zero, Vector2.one);
            blurredWorld.raycastTarget = false;
            Shader blurShader = Shader.Find("MonsterConqueror/Pause Background Blur");
            if (blurShader != null)
            {
                blurMaterial = new Material(blurShader);
                blurMaterial.SetFloat("_BlurRadius", 9f);
                blurredWorld.material = blurMaterial;
            }
            worldImage.SetActive(false);

            Image shade = CreateImage("MenuWorldShade", overlay.transform, null);
            Stretch(shade.rectTransform, Vector2.zero, Vector2.one);
            shade.color = new Color(0f, 0f, 0f, 0.22f);
            shade.raycastTarget = false;

            Image logo = CreateImage("MenuLogo", overlay.transform, logoSprite);
            RectTransform logoRect = logo.rectTransform;
            logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 1f);
            logoRect.pivot = new Vector2(0.5f, 1f);
            logoRect.anchoredPosition = new Vector2(0f, -10f);
            logoRect.sizeDelta = new Vector2(680f, 364f);
            logo.raycastTarget = false;

            // Panel diperbesar agar keempat tombol punya jarak nyaman dari bingkai.
            // Logo sedikit dikecilkan supaya panel tetap muat tanpa menabrak bagian bawah layar.
            Image panel = CreateImage("MenuPanel", overlay.transform, panelSprite);
            SetCenteredRect(panel.rectTransform, new Vector2(0f, -186f), new Vector2(591f, 680f));
            panel.raycastTarget = false;

            mainButtons = new GameObject("MainButtons", typeof(RectTransform));
            mainButtons.transform.SetParent(panel.transform, false);
            Stretch(mainButtons.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            AddMenuButton(mainButtons.transform, "Play", 159f, CloseMenu);
            AddMenuButton(mainButtons.transform, "Controls", 53f, ShowControls);
            AddMenuButton(mainButtons.transform, "Settings", -53f, ShowSettings);
            AddMenuButton(mainButtons.transform, "Exit", -159f, ExitGame);

            BuildControlsView(panel.transform);
            BuildSettingsView(panel.transform);

            Image frame = CreateImage("MenuFrame", overlay.transform, frameSprite);
            Stretch(frame.rectTransform, Vector2.zero, Vector2.one);
            frame.preserveAspect = false;
            frame.raycastTarget = false;
        }

        private void BuildControlsView(Transform parent)
        {
            controlsView = new GameObject("ControlsView", typeof(RectTransform));
            controlsView.transform.SetParent(parent, false);
            Stretch(controlsView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            Text heading = CreateText("ControlsTitle", controlsView.transform, "CONTROLS", 26);
            SetCenteredRect(heading.rectTransform, new Vector2(0f, 188f), new Vector2(340f, 50f));
            heading.color = new Color(0.28f, 0.19f, 0.10f, 1f);

            string[] lines =
            {
                "MOVE   -   WASD / ARROWS",
                "SPRINT   -   SHIFT",
                "JUMP   -   SPACE",
                "ATTACK   -   LMB / J",
                "HEAVY ATTACK   -   F",
                "DODGE   -   CTRL",
                "INTERACT / EAT   -   E / H",
                "COMPANIONS   -   Q",
                "CAMERA   -   RMB / SCROLL",
                "PAUSE   -   ESC"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                Text line = CreateText("ControlLine" + i, controlsView.transform, lines[i], 15);
                SetCenteredRect(line.rectTransform, new Vector2(0f, 135f - i * 26.5f), new Vector2(400f, 24f));
                line.color = new Color(0.28f, 0.19f, 0.10f, 1f);
            }

            AddMenuButton(controlsView.transform, "Back", -185f, HideSubViews);
            controlsView.SetActive(false);
        }

        private void BuildSettingsView(Transform parent)
        {
            settingsView = new GameObject("SettingsView", typeof(RectTransform));
            settingsView.transform.SetParent(parent, false);
            Stretch(settingsView.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            Text heading = CreateText("SettingsTitle", settingsView.transform, "SETTINGS", 26);
            SetCenteredRect(heading.rectTransform, new Vector2(0f, 188f), new Vector2(340f, 50f));
            heading.color = new Color(0.28f, 0.19f, 0.10f, 1f);

            Text volumeLabel = CreateText("VolumeLabel", settingsView.transform, "MASTER VOLUME", 17);
            SetCenteredRect(volumeLabel.rectTransform, new Vector2(0f, 108f), new Vector2(300f, 32f));
            volumeLabel.color = new Color(0.30f, 0.21f, 0.12f, 1f);

            GameObject sliderObject = new GameObject("MasterVolumeSlider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(settingsView.transform, false);
            SetCenteredRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0f, 66f), new Vector2(300f, 24f));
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

            AddMenuButton(settingsView.transform, "Back", -185f, HideSubViews);
            settingsView.SetActive(false);
        }

        private void AddMenuButton(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
        {
            GameObject item = new GameObject(label + "Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            item.transform.SetParent(parent, false);
            RectTransform rect = item.GetComponent<RectTransform>();
            SetCenteredRect(rect, new Vector2(0f, y), new Vector2(350f, 98f));

            Image image = item.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.preserveAspect = false;
            Button button = item.GetComponent<Button>();
            button.targetGraphic = image;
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

        private void ShowControls()
        {
            mainButtons.SetActive(false);
            controlsView.SetActive(true);
        }

        private void ShowSettings()
        {
            mainButtons.SetActive(false);
            settingsView.SetActive(true);
        }

        private void HideSubViews()
        {
            controlsView.SetActive(false);
            settingsView.SetActive(false);
            mainButtons.SetActive(true);
        }

        private void CloseMenu()
        {
            if (closed) return;
            closed = true;
            IsOpen = false;
            if (overlay != null) overlay.SetActive(false);
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            ReleaseWorldFrame();
        }

        private void ExitGame()
        {
            closed = true;
            IsOpen = false;
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator CaptureWorldRoutine()
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (!closed && Time.realtimeSinceStartup < deadline &&
                   (GameObject.Find("Procedural_Terrain") == null ||
                    GameObject.FindGameObjectWithTag("Player") == null))
                yield return null;

            for (int i = 0; i < 2 && !closed; i++)
                yield return null;

            if (!closed) CaptureWorldView();
        }

        private void CaptureWorldView()
        {
            if (blurredWorld == null) return;
            captureCamera = Camera.main;
            if (captureCamera == null) captureCamera = FindFirstObjectByType<Camera>();
            if (captureCamera == null) return;

            Vector3 center = new Vector3(90f, 0f, 90f);
            float size = 180f;
            GameObject terrain = GameObject.Find("Procedural_Terrain");
            if (terrain != null && terrain.TryGetComponent(out Renderer terrainRenderer))
            {
                Bounds bounds = terrainRenderer.bounds;
                center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                size = Mathf.Max(bounds.size.x, bounds.size.z);
            }

            int width = Mathf.Clamp(Screen.width / 2, 320, 960);
            int height = Mathf.Clamp(Screen.height / 2, 180, 540);
            worldFrame = new RenderTexture(width, height, 24, RenderTextureFormat.Default);
            worldFrame.name = "MainMenuWorldFrame";
            worldFrame.antiAliasing = 1;

            Vector3 target = center + Vector3.up * (size * 0.015f);
            Vector3 cameraPosition = target + new Vector3(-size * 0.11f, size * 0.43f, -size * 0.30f);
            Quaternion cameraRotation = Quaternion.LookRotation(target - cameraPosition, Vector3.up);

            previousCameraTarget = captureCamera.targetTexture;
            previousCameraPosition = captureCamera.transform.position;
            previousCameraRotation = captureCamera.transform.rotation;
            previousCameraFieldOfView = captureCamera.fieldOfView;
            previousCameraOrthographic = captureCamera.orthographic;

            captureCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            captureCamera.orthographic = false;
            captureCamera.fieldOfView = 55f;
            captureCamera.targetTexture = worldFrame;
            captureCamera.Render();
            captureCamera.targetTexture = previousCameraTarget;
            captureCamera.transform.SetPositionAndRotation(previousCameraPosition, previousCameraRotation);
            captureCamera.fieldOfView = previousCameraFieldOfView;
            captureCamera.orthographic = previousCameraOrthographic;

            blurredWorld.texture = worldFrame;
            blurredWorld.gameObject.SetActive(true);
            if (fallbackBackground != null) fallbackBackground.color = Color.black;
        }

        private void ReleaseWorldFrame()
        {
            if (captureCamera != null)
            {
                captureCamera.targetTexture = previousCameraTarget;
                captureCamera = null;
            }
            if (blurredWorld != null)
            {
                blurredWorld.texture = null;
                blurredWorld.gameObject.SetActive(false);
            }
            if (worldFrame != null)
            {
                worldFrame.Release();
                Destroy(worldFrame);
                worldFrame = null;
            }
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            GameObject events = new GameObject("MainMenuEventSystem");
            events.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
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
            text.resizeTextMinSize = Mathf.Max(10, size - 8);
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
    }
}
