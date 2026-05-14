using System.Collections;
using System.Collections.Generic;
using SpeedClone.Core;
using SpeedClone.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SpeedClone.Vehicle;
using SpeedClone.Online;

namespace SpeedClone.UI
{
    public class CarSelectionSceneController : MonoBehaviour
    {
        [SerializeField] private CarCatalog catalog;
        [SerializeField] private MapCatalog mapCatalog;
        [SerializeField] private string loadingSceneName = "LoadingScene";
        [SerializeField] private string raceSceneName = "SampleScene";
        [SerializeField] private string mainMenuSceneName = "MainMenuScene";

        private readonly List<Button> buttons = new List<Button>();
        private Transform previewRoot;
        private Transform previewSpinRoot;
        private Camera previewCamera;
        private Camera displayCamera;
        private RenderTexture previewTexture;
        private Text titleText;
        private Text nameText;
        private Text countText;
        private Text mapNameText;
        private Text mapCountText;
        private Button previousButton;
        private Button nextButton;
        private Button previousMapButton;
        private Button nextMapButton;
        private Button startButton;
        private Button backToMenuButton;
        private GameObject currentPreviewInstance;
        private int currentIndex;
        private int currentMapIndex;

        private void Awake()
        {
            FusionNetworkRuntime.CleanupStaleLocalStateIfPresent();

            if (catalog == null)
            {
                catalog = Resources.Load<CarCatalog>("CarCatalog");
            }

            if (mapCatalog == null)
            {
                mapCatalog = Resources.Load<MapCatalog>("MapCatalog");
            }

            EnsureSceneRig();
        }

        private void Start()
        {
            if (catalog == null || catalog.Cars.Count == 0)
            {
                nameText.text = "No cars found in Assets/Modals";
                countText.text = "Add .fbx cars and rebuild catalog.";
                startButton.interactable = false;
                return;
            }

            currentIndex = GetInitialIndex();
            currentMapIndex = GetInitialMapIndex();
            RefreshSelection();
        }

        private void Update()
        {
            if (previewSpinRoot != null)
            {
                previewSpinRoot.Rotate(0f, 22f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private int GetInitialIndex()
        {
            string selectedCarId = GameFlowState.SelectedCarId;
            for (int i = 0; i < catalog.Cars.Count; i++)
            {
                if (catalog.Cars[i].Id == selectedCarId)
                {
                    return i;
                }
            }

            GameFlowState.SetSelectedCar(catalog.Cars[0]);
            return 0;
        }

        private int GetInitialMapIndex()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return 0;
            }

            string selectedMapId = GameFlowState.SelectedMapId;
            for (int i = 0; i < mapCatalog.Maps.Count; i++)
            {
                if (mapCatalog.Maps[i].Id == selectedMapId)
                {
                    return i;
                }
            }

            GameFlowState.SetSelectedMap(mapCatalog.Maps[0]);
            return 0;
        }

        private void EnsureSceneRig()
        {
            EnsureEventSystem();
            EnsureDisplayCamera();
            EnsurePreviewRig();
            EnsureCanvas();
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
            displayCamera.backgroundColor = new Color(0.05f, 0.07f, 0.09f, 1f);
            displayCamera.cullingMask = 0;
            displayCamera.depth = -10f;
            displayCamera.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void EnsurePreviewRig()
        {
            GameObject previewRootObject = new GameObject("CarPreviewRoot");
            previewRootObject.transform.SetParent(transform, false);
            previewRootObject.transform.position = new Vector3(0f, 0.25f, 0f);
            previewRoot = previewRootObject.transform;

            GameObject spinRootObject = new GameObject("CarPreviewSpinRoot");
            spinRootObject.transform.SetParent(previewRoot, false);
            spinRootObject.transform.localPosition = Vector3.zero;
            spinRootObject.transform.localRotation = Quaternion.identity;
            previewSpinRoot = spinRootObject.transform;

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "PreviewPedestal";
            pedestal.transform.SetParent(previewRoot, false);
            pedestal.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            pedestal.transform.localScale = new Vector3(2.6f, 0.2f, 2.6f);
            Collider pedestalCollider = pedestal.GetComponent<Collider>();
            if (pedestalCollider != null)
            {
                pedestalCollider.enabled = false;
            }

            GameObject cameraObject = new GameObject("PreviewCamera", typeof(Camera));
            previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.transform.position = new Vector3(0f, 1.2f, -7.1f);
            previewCamera.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
            previewCamera.fieldOfView = 36f;
            previewTexture = new RenderTexture(1280, 720, 24)
            {
                name = "CarSelectionPreviewTexture"
            };
            previewCamera.targetTexture = previewTexture;

            GameObject lightObject = new GameObject("PreviewDirectionalLight", typeof(Light));
            Light previewLight = lightObject.GetComponent<Light>();
            previewLight.type = LightType.Directional;
            previewLight.color = new Color(1f, 0.93f, 0.85f);
            previewLight.intensity = 1.3f;
            previewLight.transform.rotation = Quaternion.Euler(30f, -35f, 0f);
        }

        private void EnsureCanvas()
        {
            GameObject canvasObject = new GameObject("CarSelectionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject background = CreateImage("Background", canvasObject.transform, new Color(0.05f, 0.07f, 0.09f, 1f));
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            StretchFull(backgroundRect);

            GameObject previewFrame = CreateImage("PreviewFrame", canvasObject.transform, new Color(0.11f, 0.12f, 0.14f, 1f));
            ConfigureRect(previewFrame.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900f, 500f), new Vector2(0f, 86f));

            GameObject previewViewport = new GameObject("PreviewViewport", typeof(RectTransform), typeof(RawImage));
            previewViewport.transform.SetParent(previewFrame.transform, false);
            RawImage previewImage = previewViewport.GetComponent<RawImage>();
            previewImage.texture = previewTexture;
            previewImage.color = Color.white;
            ConfigureRect(previewViewport.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(852f, 456f), new Vector2(0f, 0f));

            titleText = CreateText("Title", canvasObject.transform, "SELECT YOUR CAR", 52, TextAnchor.UpperCenter, FontStyle.Bold);
            ConfigureRect(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(900f, 80f), new Vector2(0f, -48f));

            nameText = CreateText("CarName", canvasObject.transform, "Loading Cars...", 42, TextAnchor.MiddleCenter, FontStyle.Bold);
            ConfigureRect(nameText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(640f, 60f), new Vector2(0f, 222f));

            countText = CreateText("CarCount", canvasObject.transform, string.Empty, 24, TextAnchor.MiddleCenter, FontStyle.Normal);
            ConfigureRect(countText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(500f, 40f), new Vector2(0f, 182f));

            mapNameText = CreateText("MapName", canvasObject.transform, "Loading Maps...", 34, TextAnchor.MiddleCenter, FontStyle.Bold);
            ConfigureRect(mapNameText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(640f, 48f), new Vector2(0f, 118f));

            mapCountText = CreateText("MapCount", canvasObject.transform, string.Empty, 22, TextAnchor.MiddleCenter, FontStyle.Normal);
            ConfigureRect(mapCountText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(500f, 34f), new Vector2(0f, 84f));

            previousButton = CreateButton("PreviousButton", canvasObject.transform, "PREV", new Vector2(-220f, 132f));
            nextButton = CreateButton("NextButton", canvasObject.transform, "NEXT", new Vector2(220f, 132f));
            previousMapButton = CreateButton("PreviousMapButton", canvasObject.transform, "MAP PREV", new Vector2(-220f, 60f), new Vector2(180f, 56f));
            nextMapButton = CreateButton("NextMapButton", canvasObject.transform, "MAP NEXT", new Vector2(220f, 60f), new Vector2(180f, 56f));
            startButton = CreateButton("StartButton", canvasObject.transform, "START RACE", new Vector2(118f, -8f), new Vector2(260f, 68f));
            backToMenuButton = CreateButton("BackToMenuButton", canvasObject.transform, "BACK TO MENU", new Vector2(-118f, -8f), new Vector2(260f, 68f));

            previousButton.onClick.AddListener(SelectPrevious);
            nextButton.onClick.AddListener(SelectNext);
            previousMapButton.onClick.AddListener(SelectPreviousMap);
            nextMapButton.onClick.AddListener(SelectNextMap);
            startButton.onClick.AddListener(StartRace);
            backToMenuButton.onClick.AddListener(BackToMainMenu);

            buttons.Add(previousButton);
            buttons.Add(nextButton);
            buttons.Add(previousMapButton);
            buttons.Add(nextMapButton);
            buttons.Add(startButton);
            buttons.Add(backToMenuButton);
        }

        private void RefreshSelection()
        {
            CarCatalogEntry entry = catalog.GetAt(currentIndex);
            if (entry == null)
            {
                return;
            }

            GameFlowState.SetSelectedCar(entry);
            nameText.text = entry.DisplayName;
            countText.text = $"{currentIndex + 1} / {catalog.Cars.Count}";

            RefreshMapSelection();
            BuildPreview(entry);
        }

        private void RefreshMapSelection()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                mapNameText.text = "No maps found";
                mapCountText.text = "Add .fbx maps to Assets/Modals/Map";
                startButton.interactable = false;
                return;
            }

            MapCatalogEntry mapEntry = mapCatalog.GetAt(currentMapIndex);
            if (mapEntry == null)
            {
                return;
            }

            GameFlowState.SetSelectedMap(mapEntry);
            mapNameText.text = mapEntry.DisplayName;
            mapCountText.text = $"{currentMapIndex + 1} / {mapCatalog.Maps.Count}";
            startButton.interactable = true;
        }

        private void BuildPreview(CarCatalogEntry entry)
        {
            if (currentPreviewInstance != null)
            {
                Destroy(currentPreviewInstance);
            }

            previewRoot.position = new Vector3(0f, 0.25f, 0f);
            if (previewSpinRoot != null)
            {
                previewSpinRoot.localPosition = Vector3.zero;
                previewSpinRoot.localRotation = Quaternion.identity;
            }

            currentPreviewInstance = Instantiate(entry.ModelPrefab, previewSpinRoot);
            currentPreviewInstance.name = "PreviewCar";
            currentPreviewInstance.transform.localPosition = Vector3.zero;
            currentPreviewInstance.transform.localRotation = Quaternion.identity;
            currentPreviewInstance.transform.localScale = Vector3.one;

            ImportedCarCleanupUtility.RemoveEditorOnlyChildren(currentPreviewInstance);
            ImportedCarCleanupUtility.ApplyStandardCarPresentation(currentPreviewInstance, true, entry.SourceAssetPath ?? entry.DisplayName);
            foreach (Collider collider in currentPreviewInstance.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            FramePreview();
        }

        private void FramePreview()
        {
            if (currentPreviewInstance == null || previewSpinRoot == null)
            {
                return;
            }

            Bounds bounds = ImportedCarCleanupUtility.CalculateRendererBoundsInLocalSpace(previewSpinRoot, currentPreviewInstance);
            Vector3 centeredPosition = new Vector3(-bounds.center.x, -bounds.min.y + 0.22f, -bounds.center.z);
            currentPreviewInstance.transform.localPosition = centeredPosition;

            Bounds reframedBounds = ImportedCarCleanupUtility.CalculateRendererBoundsInLocalSpace(previewSpinRoot, currentPreviewInstance);
            float radius = Mathf.Max(reframedBounds.extents.x, reframedBounds.extents.y * 0.92f, reframedBounds.extents.z);
            Vector3 lookPoint = new Vector3(0f, reframedBounds.center.y + reframedBounds.extents.y * 0.28f, 0f);

            previewCamera.transform.position = new Vector3(0f, radius * 0.92f + 0.56f, -(radius * 3.4f + 0.72f));
            previewCamera.transform.LookAt(lookPoint);
        }

        private void SelectPrevious()
        {
            if (catalog == null || catalog.Cars.Count == 0)
            {
                return;
            }

            currentIndex = (currentIndex - 1 + catalog.Cars.Count) % catalog.Cars.Count;
            RefreshSelection();
        }

        private void SelectNext()
        {
            if (catalog == null || catalog.Cars.Count == 0)
            {
                return;
            }

            currentIndex = (currentIndex + 1) % catalog.Cars.Count;
            RefreshSelection();
        }

        private void SelectPreviousMap()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return;
            }

            currentMapIndex = (currentMapIndex - 1 + mapCatalog.Maps.Count) % mapCatalog.Maps.Count;
            RefreshMapSelection();
        }

        private void SelectNextMap()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return;
            }

            currentMapIndex = (currentMapIndex + 1) % mapCatalog.Maps.Count;
            RefreshMapSelection();
        }

        private void StartRace()
        {
            string targetSceneName = raceSceneName;
            if (mapCatalog != null && mapCatalog.Maps.Count > 0)
            {
                MapCatalogEntry mapEntry = mapCatalog.GetAt(currentMapIndex);
                if (mapEntry != null && !string.IsNullOrWhiteSpace(mapEntry.RaceSceneName))
                {
                    targetSceneName = mapEntry.RaceSceneName;
                }
            }

            GameFlowState.SetTargetRaceScene(targetSceneName);
            SceneManager.LoadScene(loadingSceneName);
        }

        private void BackToMainMenu()
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }

        private static GameObject CreateImage(string name, Transform parent, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return imageObject;
        }

        private static Text CreateText(string name, Transform parent, string textValue, int fontSize, TextAnchor anchor, FontStyle fontStyle)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            text.text = textValue;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = anchor;
            text.fontStyle = fontStyle;
            text.color = Color.white;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, Vector2? sizeOverride = null)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.82f, 0.16f, 0.14f, 1f);

            Button button = buttonObject.GetComponent<Button>();
            ConfigureRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), sizeOverride ?? new Vector2(180f, 60f), anchoredPosition);

            Text labelText = CreateText("Label", buttonObject.transform, label, 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            StretchFull(labelText.rectTransform);
            return button;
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

        private void OnDestroy()
        {
            if (previewTexture == null)
            {
                return;
            }

            previewTexture.Release();
            Destroy(previewTexture);
        }
    }
}
