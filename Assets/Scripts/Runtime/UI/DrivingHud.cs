using SpeedClone.Race;
using SpeedClone.Vehicle;
using SpeedClone.Online;
using UnityEngine;

namespace SpeedClone.UI
{
    public class DrivingHud : MonoBehaviour
    {
        [SerializeField] private CarController targetCar;
        [SerializeField] private OnlineCarController onlineTargetCar;
        [SerializeField] private RaceManager raceManager;

        private GUIStyle labelStyle;
        private GUIStyle valueStyle;
        private GUIStyle centerStyle;
        private GUIStyle warningStyle;
        private GUIStyle markerStyle;
        private Texture2D whiteTexture;

        private void Awake()
        {
            if (targetCar == null)
            {
                targetCar = FindAnyObjectByType<CarController>();
                if (targetCar == null)
                {
                    onlineTargetCar = FindAnyObjectByType<OnlineCarController>();
                }
            }

            if (raceManager == null)
            {
                raceManager = FindAnyObjectByType<RaceManager>();
            }
        }

        public void SetTargetCar(CarController car)
        {
            targetCar = car;
            onlineTargetCar = null;
        }

        public void SetTargetCar(OnlineCarController car)
        {
            onlineTargetCar = car;
            targetCar = null;
        }

        public void SetRaceManager(RaceManager manager)
        {
            raceManager = manager;
        }

        private void EnsureStyles()
        {
            if (labelStyle != null && valueStyle != null && centerStyle != null && warningStyle != null && markerStyle != null)
            {
                return;
            }

            whiteTexture = Texture2D.whiteTexture;
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = 18;
            labelStyle.normal.textColor = new Color(0.85f, 0.9f, 1f);

            valueStyle = new GUIStyle(GUI.skin.label);
            valueStyle.fontSize = 30;
            valueStyle.fontStyle = FontStyle.Bold;
            valueStyle.normal.textColor = Color.white;

            centerStyle = new GUIStyle(GUI.skin.label);
            centerStyle.fontSize = 42;
            centerStyle.fontStyle = FontStyle.Bold;
            centerStyle.alignment = TextAnchor.MiddleCenter;
            centerStyle.normal.textColor = Color.white;

            warningStyle = new GUIStyle(centerStyle);
            warningStyle.fontSize = 30;
            warningStyle.normal.textColor = new Color(1f, 0.38f, 0.22f);

            markerStyle = new GUIStyle(GUI.skin.label);
            markerStyle.fontSize = 18;
            markerStyle.fontStyle = FontStyle.Bold;
            markerStyle.alignment = TextAnchor.MiddleCenter;
            markerStyle.normal.textColor = new Color(0.45f, 0.95f, 1f);
        }

        private void OnGUI()
        {
            if (ActiveControllerMissing)
            {
                return;
            }

            EnsureStyles();

            DrawPanel(new Rect(24f, 24f, 240f, 122f));
            GUI.Label(new Rect(40f, 36f, 160f, 24f), "SPEED", labelStyle);
            GUI.Label(new Rect(40f, 56f, 160f, 40f), Mathf.RoundToInt(SpeedKph) + " KM/H", valueStyle);

            GUI.Label(new Rect(40f, 96f, 160f, 24f), "NITRO", labelStyle);
            DrawBar(new Rect(40f, 122f, 190f, 18f), NitroNormalized, new Color(0.15f, 0.7f, 1f), new Color(0.08f, 0.14f, 0.18f));

            string stateText = IsBoosting ? "BOOST" : IsDrifting ? "DRIFT" : "DRIVE";
            GUI.Label(new Rect(40f, 144f, 160f, 24f), stateText, labelStyle);

            if (raceManager != null)
            {
                if (raceManager.IntroPlaying)
                {
                    GUI.Label(new Rect(Screen.width * 0.5f - 220f, 42f, 440f, 60f), "GET READY", centerStyle);
                    return;
                }

                GUI.Label(new Rect(24f, 166f, 200f, 24f), $"POS {raceManager.PlayerPosition}/{raceManager.ParticipantCount}", labelStyle);
                GUI.Label(new Rect(24f, 190f, 200f, 24f), $"LAP {raceManager.CurrentLap}/{raceManager.TotalLaps}", labelStyle);
                GUI.Label(new Rect(24f, 214f, 200f, 24f), $"TIME {raceManager.RaceTime:0.00}", labelStyle);
                DrawCheckpointMarker();

                if (!raceManager.RaceStarted)
                {
                    string countdown = Mathf.CeilToInt(Mathf.Max(1f, raceManager.CountdownValue)).ToString();
                    GUI.Label(new Rect(Screen.width * 0.5f - 120f, 42f, 240f, 60f), countdown, centerStyle);
                }
                else if (raceManager.RaceFinished)
                {
                    GUI.Label(new Rect(Screen.width * 0.5f - 180f, 42f, 360f, 60f), "FINISH", centerStyle);
                }

                if (raceManager.PlayerWrongWay)
                {
                    GUI.Label(new Rect(Screen.width * 0.5f - 220f, 112f, 440f, 42f), "WRONG WAY", warningStyle);
                }

                if (!string.IsNullOrWhiteSpace(raceManager.ActiveBannerText))
                {
                    DrawBanner(raceManager.ActiveBannerText, raceManager.BannerVisibility);
                }
            }
        }

        private bool ActiveControllerMissing => targetCar == null && onlineTargetCar == null;
        private float SpeedKph => targetCar != null ? targetCar.SpeedKph : onlineTargetCar != null ? onlineTargetCar.SpeedKph : 0f;
        private float NitroNormalized => targetCar != null ? targetCar.NitroNormalized : onlineTargetCar != null ? onlineTargetCar.NitroNormalized : 0f;
        private bool IsBoosting => targetCar != null ? targetCar.IsBoosting : onlineTargetCar != null && onlineTargetCar.IsBoosting;
        private bool IsDrifting => targetCar != null ? targetCar.IsDrifting : onlineTargetCar != null && onlineTargetCar.IsDrifting;

        private void DrawPanel(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.08f, 0.11f, 0.82f);
            GUI.DrawTexture(rect, whiteTexture);
            GUI.color = previous;
        }

        private void DrawBar(Rect rect, float value, Color fillColor, Color backgroundColor)
        {
            Color previous = GUI.color;

            GUI.color = backgroundColor;
            GUI.DrawTexture(rect, whiteTexture);

            Rect fillRect = new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * Mathf.Clamp01(value), rect.height - 4f);
            GUI.color = fillColor;
            GUI.DrawTexture(fillRect, whiteTexture);

            GUI.color = previous;
        }

        private void DrawBanner(string text, float visibility)
        {
            Color previous = GUI.color;
            float alpha = Mathf.Clamp01(visibility);

            Rect panelRect = new Rect(Screen.width * 0.5f - 220f, Screen.height * 0.18f, 440f, 58f);
            GUI.color = new Color(0.08f, 0.12f, 0.16f, 0.72f * alpha);
            GUI.DrawTexture(panelRect, whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(panelRect, text, centerStyle);
            GUI.color = previous;
        }

        private void DrawCheckpointMarker()
        {
            if (raceManager == null || targetCar == null)
            {
                return;
            }

            Transform nextCheckpoint = raceManager.GetPlayerNextCheckpointTransform();
            Camera mainCamera = Camera.main;
            if (nextCheckpoint == null || mainCamera == null)
            {
                return;
            }

            Vector3 worldPoint = nextCheckpoint.position + Vector3.up * 2.2f;
            Vector3 screenPoint = mainCamera.WorldToScreenPoint(worldPoint);
            if (screenPoint.z <= 0f)
            {
                return;
            }

            float guiX = screenPoint.x - 70f;
            float guiY = Screen.height - screenPoint.y - 40f;
            GUI.Label(new Rect(guiX, guiY, 140f, 24f), "CHECKPOINT", markerStyle);
            DrawBar(new Rect(guiX + 20f, guiY + 20f, 100f, 8f), 1f, new Color(0.3f, 0.9f, 1f), new Color(0.06f, 0.12f, 0.18f));
        }
    }
}
