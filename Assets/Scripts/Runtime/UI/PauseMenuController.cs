using SpeedClone.Input;
using SpeedClone.Online;
using SpeedClone.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpeedClone.UI
{
    public class PauseMenuController : MonoBehaviour
    {
        private const string CarSelectSceneName = "CarSelectScene";
        private const string VolumePrefKey = "SpeedClone.MasterVolume";
        private const string CameraShakePrefKey = "SpeedClone.CameraShakeEnabled";

        private Canvas canvas;
        private GameObject overlay;
        private GameObject mainPanel;
        private GameObject settingsPanel;
        private Slider volumeSlider;
        private Toggle cameraShakeToggle;
        private Button resumeButton;
        private bool isPaused;
        private bool pauseBlocked;

        private void Awake()
        {
            EnsureEventSystem();
            EnsureCanvas();
            ApplySavedSettings();
        }

        private void Update()
        {
            if (pauseBlocked)
            {
                return;
            }

            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (!isPaused)
            {
                PauseGame();
                return;
            }

            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                ShowMainPanel();
                return;
            }

            ResumeGame();
        }

        private void OnDestroy()
        {
            if (isPaused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void EnsureCanvas()
        {
            GameObject canvasObject = new GameObject("PauseMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            overlay = CreateImage("Overlay", canvas.transform, new Color(0f, 0f, 0f, 0.68f));
            StretchFull(overlay.GetComponent<RectTransform>());

            mainPanel = CreatePanel("MainPanel", canvas.transform, new Vector2(520f, 520f));
            settingsPanel = CreatePanel("SettingsPanel", canvas.transform, new Vector2(580f, 520f));

            BuildMainPanel();
            BuildSettingsPanel();

            canvasObject.SetActive(false);
        }

        private void BuildMainPanel()
        {
            CreateText("Title", mainPanel.transform, "PAUSED", 46, new Vector2(0f, 170f), new Vector2(400f, 60f), FontStyle.Bold);
            resumeButton = CreateButton("ResumeButton", mainPanel.transform, "RESUME", new Vector2(0f, 70f), ResumeGame);
            CreateButton("SettingsButton", mainPanel.transform, "SETTINGS", new Vector2(0f, -10f), ShowSettingsPanel);
            CreateButton("CarSelectButton", mainPanel.transform, "BACK TO CAR SELECT", new Vector2(0f, -90f), BackToCarSelect, new Vector2(320f, 62f));
            CreateText("Hint", mainPanel.transform, "Press Esc to resume", 22, new Vector2(0f, -180f), new Vector2(360f, 40f), FontStyle.Italic);
        }

        private void BuildSettingsPanel()
        {
            CreateText("SettingsTitle", settingsPanel.transform, "SETTINGS", 42, new Vector2(0f, 180f), new Vector2(400f, 56f), FontStyle.Bold);

            CreateText("VolumeLabel", settingsPanel.transform, "MASTER VOLUME", 24, new Vector2(0f, 95f), new Vector2(280f, 36f), FontStyle.Bold);
            volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, new Vector2(0f, 35f));
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.onValueChanged.AddListener(SetMasterVolume);

            CreateText("ShakeLabel", settingsPanel.transform, "CAMERA SHAKE", 24, new Vector2(0f, -40f), new Vector2(260f, 36f), FontStyle.Bold);
            cameraShakeToggle = CreateToggle("ShakeToggle", settingsPanel.transform, "Enabled", new Vector2(0f, -92f));
            cameraShakeToggle.onValueChanged.AddListener(SetCameraShakeEnabled);

            CreateButton("BackButton", settingsPanel.transform, "BACK", new Vector2(0f, -180f), ShowMainPanel);
            settingsPanel.SetActive(false);
        }

        private void PauseGame()
        {
            isPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            canvas.gameObject.SetActive(true);
            ShowMainPanel();
            if (resumeButton != null)
            {
                resumeButton.Select();
            }
        }

        private void ResumeGame()
        {
            isPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            canvas.gameObject.SetActive(false);
            settingsPanel.SetActive(false);
            mainPanel.SetActive(true);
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
            if (resumeButton != null)
            {
                resumeButton.Select();
            }
        }

        private void BackToCarSelect()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            isPaused = false;
            FusionNetworkRuntime.LeaveSessionAndLoadScene(CarSelectSceneName);
        }

        public void SetPauseBlocked(bool blocked)
        {
            pauseBlocked = blocked;
            if (!pauseBlocked)
            {
                return;
            }

            if (isPaused)
            {
                ResumeGame();
            }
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
            GameObject panel = CreateImage(name, parent, new Color(0.08f, 0.1f, 0.12f, 0.96f));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            return panel;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick, Vector2? sizeOverride = null)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.82f, 0.16f, 0.14f, 1f);

            Button button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(onClick);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = sizeOverride ?? new Vector2(260f, 62f);
            rect.anchoredPosition = anchoredPosition;

            Text text = CreateText("Label", buttonObject.transform, label, 24, Vector2.zero, rect.sizeDelta, FontStyle.Bold);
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
            rect.sizeDelta = new Vector2(340f, 32f);
            rect.anchoredPosition = anchoredPosition;

            GameObject background = CreateImage("Background", root.transform, new Color(0.2f, 0.22f, 0.25f, 1f));
            StretchFull(background.GetComponent<RectTransform>());

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = new Vector2(12f, 0f);
            fillAreaRect.offsetMax = new Vector2(-12f, 0f);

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
            handleRect.sizeDelta = new Vector2(24f, 34f);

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
            rect.sizeDelta = new Vector2(220f, 36f);
            rect.anchoredPosition = anchoredPosition;

            GameObject background = CreateImage("Background", root.transform, new Color(0.2f, 0.22f, 0.25f, 1f));
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0f, 0.5f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(28f, 28f);
            backgroundRect.anchoredPosition = new Vector2(16f, 0f);

            GameObject checkmark = CreateImage("Checkmark", background.transform, new Color(0.3f, 0.85f, 1f, 1f));
            RectTransform checkmarkRect = checkmark.GetComponent<RectTransform>();
            checkmarkRect.anchorMin = new Vector2(0.5f, 0.5f);
            checkmarkRect.anchorMax = new Vector2(0.5f, 0.5f);
            checkmarkRect.pivot = new Vector2(0.5f, 0.5f);
            checkmarkRect.sizeDelta = new Vector2(16f, 16f);
            checkmarkRect.anchoredPosition = Vector2.zero;

            Text labelText = CreateText("Label", root.transform, label, 22, new Vector2(44f, 0f), new Vector2(160f, 36f), FontStyle.Normal);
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
            Text text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return text;
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return imageObject;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
