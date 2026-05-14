using System.Collections;
using SpeedClone.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpeedClone.UI
{
    public class LoadingSceneController : MonoBehaviour
    {
        [SerializeField] private float minimumDisplayTime = 0.75f;

        private Camera displayCamera;
        private Text statusText;
        private Image progressFill;

        private void Awake()
        {
            EnsureUi();
        }

        private void Start()
        {
            StartCoroutine(LoadRaceSceneAsync());
        }

        private void EnsureUi()
        {
            EnsureDisplayCamera();

            GameObject canvasObject = new GameObject("LoadingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasObject.transform, false);
            Image backgroundImage = background.GetComponent<Image>();
            backgroundImage.color = new Color(0.05f, 0.06f, 0.08f, 1f);
            StretchFull(background.GetComponent<RectTransform>());

            statusText = CreateText("StatusText", canvasObject.transform, "Loading race...", 42, TextAnchor.MiddleCenter);
            ConfigureRect(statusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600f, 60f), new Vector2(0f, 70f));

            GameObject barBackground = new GameObject("ProgressBarBackground", typeof(RectTransform), typeof(Image));
            barBackground.transform.SetParent(canvasObject.transform, false);
            Image barBackgroundImage = barBackground.GetComponent<Image>();
            barBackgroundImage.color = new Color(0.18f, 0.18f, 0.2f, 1f);
            ConfigureRect(barBackground.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700f, 28f), new Vector2(0f, -10f));

            GameObject barFill = new GameObject("ProgressBarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBackground.transform, false);
            progressFill = barFill.GetComponent<Image>();
            progressFill.color = new Color(0.82f, 0.16f, 0.14f, 1f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = 0;
            progressFill.fillAmount = 0f;
            StretchFull(barFill.GetComponent<RectTransform>());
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
            displayCamera.backgroundColor = new Color(0.05f, 0.06f, 0.08f, 1f);
            displayCamera.cullingMask = 0;
            displayCamera.depth = -10f;
            displayCamera.transform.position = new Vector3(0f, 0f, -10f);
        }

        private IEnumerator LoadRaceSceneAsync()
        {
            yield return new WaitForSeconds(minimumDisplayTime);

            string targetScene = GameFlowState.TargetRaceScene;
            if (string.IsNullOrWhiteSpace(targetScene))
            {
                targetScene = "SampleScene";
            }

            AsyncOperation asyncOperation = SceneManager.LoadSceneAsync(targetScene);
            asyncOperation.allowSceneActivation = false;

            while (asyncOperation.progress < 0.9f)
            {
                float progress = Mathf.Clamp01(asyncOperation.progress / 0.9f);
                progressFill.fillAmount = progress;
                statusText.text = $"Loading race... {Mathf.RoundToInt(progress * 100f)}%";
                yield return null;
            }

            progressFill.fillAmount = 1f;
            statusText.text = "Ready!";
            yield return new WaitForSeconds(0.2f);
            asyncOperation.allowSceneActivation = true;
        }

        private static Text CreateText(string name, Transform parent, string textValue, int fontSize, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.text = textValue;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            return text;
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
