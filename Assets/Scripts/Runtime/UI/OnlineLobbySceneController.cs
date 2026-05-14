using SpeedClone.Core;
using SpeedClone.Data;
using SpeedClone.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SpeedClone.UI
{
    public class OnlineLobbySceneController : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenuScene";

        private IOnlineRoomBackend backend;
        private CarCatalog carCatalog;
        private MapCatalog mapCatalog;
        private Camera displayCamera;
        private Canvas canvas;
        private GameObject setupPanel;
        private GameObject roomPanel;
        private InputField playerNameInput;
        private InputField roomCodeInput;
        private Text setupStatusText;
        private Text roomTitleText;
        private Text roomInfoText;
        private Text carText;
        private Text mapText;
        private Text backendText;
        private Toggle readyToggle;
        private Button startRaceButton;
        private int currentCarIndex;
        private int currentMapIndex;

        private void Awake()
        {
            backend = new FusionRoomBackend();
            backend.Initialize();

            carCatalog = Resources.Load<CarCatalog>("CarCatalog");
            mapCatalog = Resources.Load<MapCatalog>("MapCatalog");

            EnsureEventSystem();
            EnsureDisplayCamera();
            EnsureCanvas();
            ResolveInitialSelections();
            RefreshAll();
        }

        private void ResolveInitialSelections()
        {
            currentCarIndex = FindSelectedCarIndex();
            currentMapIndex = FindSelectedMapIndex();
        }

        private int FindSelectedCarIndex()
        {
            if (carCatalog == null || carCatalog.Cars.Count == 0)
            {
                return 0;
            }

            for (int i = 0; i < carCatalog.Cars.Count; i++)
            {
                if (carCatalog.Cars[i].Id == GameFlowState.SelectedCarId)
                {
                    return i;
                }
            }

            return 0;
        }

        private int FindSelectedMapIndex()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return 0;
            }

            for (int i = 0; i < mapCatalog.Maps.Count; i++)
            {
                if (mapCatalog.Maps[i].Id == GameFlowState.SelectedMapId)
                {
                    return i;
                }
            }

            return 0;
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
            displayCamera.backgroundColor = new Color(0.04f, 0.07f, 0.08f, 1f);
            displayCamera.cullingMask = 0;
            displayCamera.depth = -10f;
            displayCamera.transform.position = new Vector3(0f, 0f, -10f);
        }

        private void EnsureCanvas()
        {
            GameObject canvasObject = new GameObject("OnlineLobbyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject background = CreateImage("Background", canvas.transform, new Color(0.04f, 0.07f, 0.08f, 1f));
            StretchFull(background.GetComponent<RectTransform>());

            GameObject accent = CreateImage("Accent", canvas.transform, new Color(0.12f, 0.18f, 0.16f, 0.48f));
            ConfigureRect(accent.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(2200f, 420f), new Vector2(0f, -120f));

            setupPanel = CreatePanel("SetupPanel", canvas.transform, new Vector2(760f, 640f));
            roomPanel = CreatePanel("RoomPanel", canvas.transform, new Vector2(860f, 720f));

            BuildSetupPanel();
            BuildRoomPanel();
        }

        private void BuildSetupPanel()
        {
            CreateText("Title", setupPanel.transform, "ONLINE LOBBY", 62, new Vector2(0f, 230f), new Vector2(560f, 80f), FontStyle.Bold);
            CreateText("Subtitle", setupPanel.transform, "Photon Fusion direction locked. This is the room flow scaffold.", 24, new Vector2(0f, 182f), new Vector2(620f, 42f), FontStyle.Italic);

            CreateText("PlayerNameLabel", setupPanel.transform, "PLAYER NAME", 26, new Vector2(0f, 96f), new Vector2(360f, 38f), FontStyle.Bold);
            playerNameInput = CreateInputField("PlayerNameInput", setupPanel.transform, new Vector2(0f, 38f), "Enter name", OnlineSessionState.PlayerName, 340f);
            playerNameInput.onEndEdit.AddListener(OnPlayerNameChanged);

            CreateText("RoomCodeLabel", setupPanel.transform, "ROOM CODE", 26, new Vector2(0f, -42f), new Vector2(300f, 38f), FontStyle.Bold);
            roomCodeInput = CreateInputField("RoomCodeInput", setupPanel.transform, new Vector2(0f, -100f), "ABC123", OnlineSessionState.CurrentRoomCode, 240f);

            CreateButton("CreateRoomButton", setupPanel.transform, "CREATE ROOM", new Vector2(0f, -196f), CreateRoom, new Vector2(300f, 68f));
            CreateButton("JoinRoomButton", setupPanel.transform, "JOIN ROOM", new Vector2(0f, -278f), JoinRoom, new Vector2(300f, 68f));
            CreateButton("BackButton", setupPanel.transform, "BACK", new Vector2(0f, -360f), BackToMainMenu, new Vector2(240f, 62f));

            setupStatusText = CreateText("Status", setupPanel.transform, string.Empty, 22, new Vector2(0f, -436f), new Vector2(640f, 60f), FontStyle.Normal);
            setupStatusText.color = new Color(0.84f, 0.9f, 0.92f, 1f);
        }

        private void BuildRoomPanel()
        {
            roomTitleText = CreateText("RoomTitle", roomPanel.transform, "ROOM ----", 56, new Vector2(0f, 258f), new Vector2(520f, 72f), FontStyle.Bold);
            roomInfoText = CreateText("RoomInfo", roomPanel.transform, string.Empty, 24, new Vector2(0f, 210f), new Vector2(700f, 44f), FontStyle.Italic);
            backendText = CreateText("BackendInfo", roomPanel.transform, string.Empty, 20, new Vector2(0f, 168f), new Vector2(720f, 36f), FontStyle.Normal);

            carText = CreateText("CarText", roomPanel.transform, string.Empty, 30, new Vector2(0f, 88f), new Vector2(420f, 42f), FontStyle.Bold);
            mapText = CreateText("MapText", roomPanel.transform, string.Empty, 30, new Vector2(0f, 32f), new Vector2(420f, 42f), FontStyle.Bold);

            CreateButton("PrevCarButton", roomPanel.transform, "CAR PREV", new Vector2(-210f, -52f), SelectPreviousCar, new Vector2(180f, 58f));
            CreateButton("NextCarButton", roomPanel.transform, "CAR NEXT", new Vector2(210f, -52f), SelectNextCar, new Vector2(180f, 58f));
            CreateButton("PrevMapButton", roomPanel.transform, "MAP PREV", new Vector2(-210f, -128f), SelectPreviousMap, new Vector2(180f, 58f));
            CreateButton("NextMapButton", roomPanel.transform, "MAP NEXT", new Vector2(210f, -128f), SelectNextMap, new Vector2(180f, 58f));

            readyToggle = CreateToggle("ReadyToggle", roomPanel.transform, "Ready", new Vector2(0f, -216f));
            readyToggle.onValueChanged.AddListener(SetReadyState);

            startRaceButton = CreateButton("StartRaceButton", roomPanel.transform, "START ONLINE RACE", new Vector2(0f, -304f), StartOnlinePrototype, new Vector2(380f, 68f));
            CreateButton("LeaveRoomButton", roomPanel.transform, "LEAVE ROOM", new Vector2(0f, -384f), LeaveRoom, new Vector2(280f, 62f));
        }

        private void RefreshAll()
        {
            if (playerNameInput != null)
            {
                playerNameInput.SetTextWithoutNotify(OnlineSessionState.PlayerName);
            }

            if (roomCodeInput != null)
            {
                roomCodeInput.SetTextWithoutNotify(OnlineSessionState.CurrentRoomCode);
            }

            if (setupStatusText != null)
            {
            string installHint = backend.IsInstalled
                ? backend.CurrentStatus
                : "Photon Fusion SDK is not imported yet. Import Fusion and set AppId Fusion in PhotonAppSettings.";
            setupStatusText.text = $"{OnlineSessionState.StatusMessage}\n{installHint}";
            }

            bool inRoom = OnlineSessionState.InRoom;
            setupPanel.SetActive(!inRoom);
            roomPanel.SetActive(inRoom);

            if (!inRoom)
            {
                return;
            }

            roomTitleText.text = $"ROOM {OnlineSessionState.CurrentRoomCode}";
            roomInfoText.text = OnlineSessionState.IsHost ? "You are the host. Configure the race room." : "You joined a room. Waiting for host state.";
            backendText.text = backend.CurrentStatus;

            if (carCatalog != null && carCatalog.Cars.Count > 0)
            {
                CarCatalogEntry entry = carCatalog.GetAt(currentCarIndex);
                OnlineSessionState.SelectCar(entry);
                carText.text = $"CAR   {entry.DisplayName}";
            }
            else
            {
                carText.text = "CAR   NONE";
            }

            if (mapCatalog != null && mapCatalog.Maps.Count > 0)
            {
                MapCatalogEntry entry = mapCatalog.GetAt(currentMapIndex);
                OnlineSessionState.SelectMap(entry);
                mapText.text = $"MAP   {entry.DisplayName}";
            }
            else
            {
                mapText.text = "MAP   NONE";
            }

            readyToggle.SetIsOnWithoutNotify(OnlineSessionState.IsReady);
            startRaceButton.interactable = OnlineSessionState.IsHost && OnlineSessionState.IsReady;
        }

        private void OnPlayerNameChanged(string newName)
        {
            OnlineSessionState.SetPlayerName(newName);
            OnlineSessionState.SetStatusMessage("Player name saved.");
            RefreshAll();
        }

        private async void CreateRoom()
        {
            string roomCode = OnlineSessionState.GenerateRoomCode();
            bool success = await backend.CreateRoomAsync(roomCode, OnlineSessionState.PlayerName);
            if (!success)
            {
                OnlineSessionState.SetStatusMessage(backend.CurrentStatus);
                RefreshAll();
                return;
            }

            OnlineSessionState.CreateRoom(roomCode);
            OnlineSessionState.SetBackendName(backend.BackendName);
            currentCarIndex = FindSelectedCarIndex();
            currentMapIndex = FindSelectedMapIndex();
            RefreshAll();
        }

        private async void JoinRoom()
        {
            string roomCode = roomCodeInput != null ? roomCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrWhiteSpace(roomCode))
            {
                OnlineSessionState.SetStatusMessage("Enter a room code first.");
                RefreshAll();
                return;
            }

            bool success = await backend.JoinRoomAsync(roomCode, OnlineSessionState.PlayerName);
            if (!success)
            {
                OnlineSessionState.SetStatusMessage(backend.CurrentStatus);
                RefreshAll();
                return;
            }

            OnlineSessionState.JoinRoom(roomCode);
            OnlineSessionState.SetBackendName(backend.BackendName);
            currentCarIndex = FindSelectedCarIndex();
            currentMapIndex = FindSelectedMapIndex();
            RefreshAll();
        }

        private async void LeaveRoom()
        {
            await backend.LeaveRoomAsync();
            OnlineSessionState.LeaveRoom();
            RefreshAll();
        }

        private async void BackToMainMenu()
        {
            if (OnlineSessionState.InRoom)
            {
                await backend.LeaveRoomAsync();
                OnlineSessionState.LeaveRoom();
            }

            SceneManager.LoadScene(mainMenuSceneName);
        }

        private void SetReadyState(bool isReady)
        {
            backend.SetReady(isReady);
            OnlineSessionState.SetReady(isReady);
            RefreshAll();
        }

        private void SelectPreviousCar()
        {
            if (carCatalog == null || carCatalog.Cars.Count == 0)
            {
                return;
            }

            currentCarIndex = (currentCarIndex - 1 + carCatalog.Cars.Count) % carCatalog.Cars.Count;
            RefreshAll();
        }

        private void SelectNextCar()
        {
            if (carCatalog == null || carCatalog.Cars.Count == 0)
            {
                return;
            }

            currentCarIndex = (currentCarIndex + 1) % carCatalog.Cars.Count;
            RefreshAll();
        }

        private void SelectPreviousMap()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return;
            }

            currentMapIndex = (currentMapIndex - 1 + mapCatalog.Maps.Count) % mapCatalog.Maps.Count;
            RefreshAll();
        }

        private void SelectNextMap()
        {
            if (mapCatalog == null || mapCatalog.Maps.Count == 0)
            {
                return;
            }

            currentMapIndex = (currentMapIndex + 1) % mapCatalog.Maps.Count;
            RefreshAll();
        }

        private async void StartOnlinePrototype()
        {
            if (!OnlineSessionState.InRoom || !OnlineSessionState.IsHost || !OnlineSessionState.IsReady)
            {
                return;
            }

            bool success = await backend.StartRaceAsync(GameFlowState.TargetRaceScene);
            OnlineSessionState.SetStatusMessage(success ? backend.CurrentStatus : $"Could not start race: {backend.CurrentStatus}");
            RefreshAll();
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

            Text text = CreateText("Label", buttonObject.transform, label, 24, Vector2.zero, size, FontStyle.Bold);
            StretchFull(text.rectTransform);
            return button;
        }

        private static InputField CreateInputField(string name, Transform parent, Vector2 anchoredPosition, string placeholder, string value, float width)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = new Color(0.15f, 0.18f, 0.2f, 1f);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, 58f);
            rect.anchoredPosition = anchoredPosition;

            Text text = CreateText("Text", root.transform, value, 24, new Vector2(0f, 0f), new Vector2(width - 24f, 48f), FontStyle.Normal);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            Text placeholderText = CreateText("Placeholder", root.transform, placeholder, 24, new Vector2(0f, 0f), new Vector2(width - 24f, 48f), FontStyle.Italic);
            placeholderText.alignment = TextAnchor.MiddleLeft;
            placeholderText.color = new Color(1f, 1f, 1f, 0.35f);

            InputField inputField = root.GetComponent<InputField>();
            inputField.textComponent = text;
            inputField.placeholder = placeholderText;
            inputField.text = value;
            inputField.lineType = InputField.LineType.SingleLine;
            return inputField;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 anchoredPosition)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            root.transform.SetParent(parent, false);

            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(240f, 42f);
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

            Text labelText = CreateText("Label", root.transform, label, 24, new Vector2(52f, 0f), new Vector2(150f, 40f), FontStyle.Bold);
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
