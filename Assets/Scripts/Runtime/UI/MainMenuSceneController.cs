using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SpeedClone.Online;

namespace SpeedClone.UI
{
    public class MainMenuSceneController : MonoBehaviour
    {
        private const string CarSelectSceneName = "CarSelectScene";
        private const string OnlineLobbySceneName = "OnlineLobbyScene";
        private const string VolumePrefKey = "SpeedClone.MasterVolume";
        private const string CameraShakePrefKey = "SpeedClone.CameraShakeEnabled";

        [SerializeField] private string offlineSceneName = CarSelectSceneName;
        [SerializeField] private string onlineSceneName = OnlineLobbySceneName;

        private Camera displayCamera;
        private Canvas canvas;
        private GameObject mainPanel;
        private GameObject settingsPanel;
        private Text statusText;
        private Slider volumeSlider;
        private Toggle cameraShakeToggle;
        private Button offlineButton;

        private void Awake()
        {
            FusionNetworkRuntime.CleanupStaleLocalStateIfPresent();
            EnsureEventSystem();
            EnsureDisplayCamera();
            EnsureCanvas();
            ApplySavedSettings();
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void EnsureDisplayCamera()
        {
            if (Camera.main != null)
            {
                displayCamera = Camera.main;
                return;
            }

            GameObject cameraObject = new GameObject("DisplayCamera", typeof(Camera));
            displayCamera = cameraObject.GetComponent<Camera>();
            displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = new Color(0.05f, 0.09f, 0.1f, 1f);
            displayCamera.cullingMask = 0;
            displayCamera.depth = -10f;
            displayCamera.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void EnsureCanvas()
        {
            GameObject canvasObject = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject background = CreateImage("Background", canvas.transform, new Color(0.04f, 0.08f, 0.08f, 1f));
            StretchFull(background.GetComponent<RectTransform>());

            GameObject topGlow = CreateImage("TopGlow", canvas.transform, new Color(0.12f, 0.18f, 0.16f, 0.55f));
            ConfigureRect(topGlow.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(2200f, 420f), new Vector2(0f, -120f));

            mainPanel = CreatePanel("MainPanel", canvas.transform, new Vector2(760f, 700f));
            settingsPanel = CreatePanel("SettingsPanel", canvas.transform, new Vector2(760f, 700f));

            BuildMainPanel();
            BuildSettingsPanel();
            ShowMainPanel();
        }

        private void BuildMainPanel()
        {
            CreateText("Title", mainPanel.transform, "SPEED CLONE", 72, new Vector2(0f, 238f), new Vector2(620f, 90f), FontStyle.Bold);
            CreateText("Subtitle", mainPanel.transform, "Arcade Racing Prototype", 28, new Vector2(0f, 184f), new Vector2(520f, 40f), FontStyle.Italic);

            offlineButton = CreateButton("OfflineButton", mainPanel.transform, "OFFLINE GAME", new Vector2(0f, 68f), StartOfflineGame, new Vector2(360f, 72f));
            CreateButton("OnlineButton", mainPanel.transform, "ONLINE GAME", new Vector2(0f, -24f), StartOnlineGame, new Vector2(360f, 72f));
            CreateButton("SettingsButton", mainPanel.transform, "SETTINGS", new Vector2(0f, -116f), ShowSettingsPanel, new Vector2(360f, 72f));
            CreateButton("QuitButton", mainPanel.transform, "EXIT", new Vector2(0f, -208f), ExitGame, new Vector2(360f, 72f));

            statusText = CreateText("StatusText", mainPanel.transform, "Choose a mode to continue.", 24, new Vector2(0f, -294f), new Vector2(560f, 46f), FontStyle.Normal);
            statusText.color = new Color(0.82f, 0.88f, 0.9f, 1f);
        }

        private void BuildSettingsPanel()
        {
            CreateText("SettingsTitle", settingsPanel.transform, "SETTINGS", 60, new Vector2(0f, 238f), new Vector2(620f, 80f), FontStyle.Bold);

            CreateText("VolumeLabel", settingsPanel.transform, "MASTER VOLUME", 28, new Vector2(0f, 106f), new Vector2(360f, 40f), FontStyle.Bold);
            volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, new Vector2(0f, 40f));
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.onValueChanged.AddListener(SetMasterVolume);

            CreateText("ShakeLabel", settingsPanel.transform, "CAMERA SHAKE", 28, new Vector2(0f, -62f), new Vector2(320f, 40f), FontStyle.Bold);
            cameraShakeToggle = CreateToggle("ShakeToggle", settingsPanel.transform, "Enabled", new Vector2(0f, -128f));
            cameraShakeToggle.onValueChanged.AddListener(SetCameraShakeEnabled);

            CreateButton("SettingsBackButton", settingsPanel.transform, "BACK", new Vector2(0f, -244f), ShowMainPanel, new Vector2(280f, 68f));
        }

        private void StartOfflineGame()
        {
            if (string.IsNullOrWhiteSpace(offlineSceneName))
            {
                offlineSceneName = CarSelectSceneName;
            }

            SceneManager.LoadScene(offlineSceneName);
        }

        private void StartOnlineGame()
        {
            if (string.IsNullOrWhiteSpace(onlineSceneName))
            {
                onlineSceneName = OnlineLobbySceneName;
            }

            SceneManager.LoadScene(onlineSceneName);
        }

        private void ShowSettingsPanel()
        {
            mainPanel.SetActive(false);
            settingsPanel.SetActive(true);
        }

        private void ShowMainPanel()
        {
            settingsPanel.SetActive(false);
            mainPanel.SetActive(true);
            if (statusText != null)
            {
                statusText.text = "Choose a mode to continue.";
            }

            if (offlineButton != null)
            {
                offlineButton.Select();
            }
        }

        private void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ApplySavedSettings()
        {
            float savedVolume = PlayerPrefs.GetFloat(VolumePrefKey, 1f);
            bool cameraShakeEnabled = PlayerPrefs.GetInt(CameraShakePrefKey, 1) == 1;
            AudioListener.volume = savedVolume;

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(savedVolume);
            }

            if (cameraShakeToggle != null)
            {
                cameraShakeToggle.SetIsOnWithoutNotify(cameraShakeEnabled);
            }
        }

        private void SetMasterVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumePrefKey, value);
            PlayerPrefs.Save();
        }

        private void SetCameraShakeEnabled(bool isEnabled)
        {
            PlayerPrefs.SetInt(CameraShakePrefKey, isEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 size)
        {
            GameObject panel = CreateImage(name, parent, new Color(0.07f, 0.1f, 0.11f, 0.95f));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            return panel;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick, Vector2 size)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.83f, 0.18f, 0.15f, 1f);

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(onClick);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            Text text = CreateText("Label", buttonObject.transform, label, 28, Vector2.zero, size, FontStyle.Bold);
            StretchFull(text.rectTransform);
            return button;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 anchoredPosition)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420f, 34f);
            rect.anchoredPosition = anchoredPosition;

            GameObject background = CreateImage("Background", root.transform, new Color(0.18f, 0.21f, 0.24f, 1f));
            StretchFull(background.GetComponent<RectTransform>());

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(14f, 0f);
            fillAreaRect.offsetMax = new Vector2(-14f, 0f);

            GameObject fill = CreateImage("Fill", fillArea.transform, new Color(0.3f, 0.85f, 1f, 1f));
            StretchFull(fill.GetComponent<RectTransform>());

            GameObject handleSlideArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleSlideArea.transform.SetParent(root.transform, false);
            RectTransform handleAreaRect = handleSlideArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(10f, 0f);
            handleAreaRect.offsetMax = new Vector2(-10f, 0f);

            GameObject handle = CreateImage("Handle", handleSlideArea.transform, Color.white);
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(28f, 36f);

            Slider slider = root.GetComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRect;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 anchoredPosition)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            root.transform.SetParent(parent, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(240f, 40f);
            rect.anchoredPosition = anchoredPosition;

            GameObject background = CreateImage("Background", root.transform, new Color(0.2f, 0.22f, 0.25f, 1f));
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0f, 0.5f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(30f, 30f);
            backgroundRect.anchoredPosition = new Vector2(18f, 0f);

            GameObject checkmark = CreateImage("Checkmark", background.transform, new Color(0.3f, 0.85f, 1f, 1f));
            RectTransform checkmarkRect = checkmark.GetComponent<RectTransform>();
            checkmarkRect.anchorMin = new Vector2(0.5f, 0.5f);
            checkmarkRect.anchorMax = new Vector2(0.5f, 0.5f);
            checkmarkRect.pivot = new Vector2(0.5f, 0.5f);
            checkmarkRect.sizeDelta = new Vector2(16f, 16f);
            checkmarkRect.anchoredPosition = Vector2.zero;

            Text labelText = CreateText("Label", root.transform, label, 24, new Vector2(52f, 0f), new Vector2(160f, 40f), FontStyle.Normal);
            labelText.alignment = TextAnchor.MiddleLeft;

            Toggle toggle = root.GetComponent<Toggle>();
            toggle.targetGraphic = background.GetComponent<Image>();
            toggle.graphic = checkmark.GetComponent<Image>();
            return toggle;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize, Vector2 anchoredPosition, Vector2 size, FontStyle fontStyle)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            Text text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            imageObject.GetComponent<Image>().color = color;
            return imageObject;
        }

        private static void ConfigureRect(RectTransform rectTransform, Vector2 minAnchor, Vector2 maxAnchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            rectTransform.anchorMin = minAnchor;
            rectTransform.anchorMax = maxAnchor;
            rectTransform.pivot = pivot;
            rectTransform.sizeDelta = size;
            rectTransform.anchoredPosition = position;
        }

        private static void StretchFull(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
