using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SpeedClone.Online;

namespace SpeedClone.UI
{
    public class RaceResultOverlayController : MonoBehaviour
    {
        private const string CarSelectSceneName = "CarSelectScene";

        private Canvas canvas;
        private GameObject panel;
        private Text titleText;
        private Text summaryText;
        private Text timeText;
        private Text positionText;
        private Text lapText;
        private Button replayButton;
        private Button exitButton;

        private void Awake()
        {
            EnsureEventSystem();
            EnsureCanvas();
            canvas.gameObject.SetActive(false);
        }

        public void Show(float raceTime, int playerPosition, int participantCount, int totalLaps)
        {
            titleText.text = playerPosition <= 1 ? "VICTORY" : "RACE COMPLETE";
            summaryText.text = playerPosition <= 1 ? "You crossed the finish line in 1st place." : "Nice run. Check your result below.";
            timeText.text = $"TIME   {raceTime:0.00}s";
            positionText.text = $"POSITION   {playerPosition}/{participantCount}";
            lapText.text = $"LAPS   {totalLaps}/{totalLaps}";

            canvas.gameObject.SetActive(true);
            replayButton.Select();
        }

        private void ReplayRace()
        {
            Time.timeScale = 1f;
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.name);
        }

        private void ExitToCarSelect()
        {
            Time.timeScale = 1f;
            FusionNetworkRuntime.LeaveSessionAndLoadScene(CarSelectSceneName);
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
            GameObject canvasObject = new GameObject("RaceResultCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 3000;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject overlay = CreateImage("Overlay", canvas.transform, new Color(0f, 0f, 0f, 0.72f));
            StretchFull(overlay.GetComponent<RectTransform>());

            panel = CreateImage("ResultPanel", canvas.transform, new Color(0.07f, 0.1f, 0.12f, 0.96f));
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(720f, 560f);
            panelRect.anchoredPosition = Vector2.zero;

            titleText = CreateText("Title", panel.transform, "RACE COMPLETE", 54, new Vector2(0f, 190f), new Vector2(520f, 72f), FontStyle.Bold);
            summaryText = CreateText("Summary", panel.transform, string.Empty, 24, new Vector2(0f, 136f), new Vector2(560f, 42f), FontStyle.Normal);
            summaryText.color = new Color(0.84f, 0.9f, 0.92f, 1f);

            timeText = CreateText("Time", panel.transform, string.Empty, 30, new Vector2(0f, 48f), new Vector2(420f, 42f), FontStyle.Bold);
            positionText = CreateText("Position", panel.transform, string.Empty, 30, new Vector2(0f, -8f), new Vector2(420f, 42f), FontStyle.Bold);
            lapText = CreateText("Lap", panel.transform, string.Empty, 30, new Vector2(0f, -64f), new Vector2(420f, 42f), FontStyle.Bold);

            replayButton = CreateButton("ReplayButton", panel.transform, "RACE AGAIN", new Vector2(0f, -172f), ReplayRace, new Vector2(300f, 68f));
            exitButton = CreateButton("ExitButton", panel.transform, "EXIT", new Vector2(0f, -256f), ExitToCarSelect, new Vector2(300f, 64f));
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick, Vector2 size)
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
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            Text text = CreateText("Label", buttonObject.transform, label, 26, Vector2.zero, size, FontStyle.Bold);
            StretchFull(text.rectTransform);
            return button;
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

        private static void StretchFull(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
