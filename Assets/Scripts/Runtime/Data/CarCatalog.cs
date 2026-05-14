using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpeedClone.Data
{
    [CreateAssetMenu(fileName = "CarCatalog", menuName = "Speed Clone/Car Catalog")]
    public class CarCatalog : ScriptableObject
    {
        [SerializeField] private List<CarCatalogEntry> cars = new List<CarCatalogEntry>();

        public IReadOnlyList<CarCatalogEntry> Cars => cars;

        public CarCatalogEntry GetById(string carId)
        {
            if (string.IsNullOrWhiteSpace(carId))
            {
                return null;
            }

            return cars.Find(entry => string.Equals(entry.Id, carId, StringComparison.OrdinalIgnoreCase));
        }

        public CarCatalogEntry GetAt(int index)
        {
            if (index < 0 || index >= cars.Count)
            {
                return null;
            }

            return cars[index];
        }
    }

    [Serializable]
    public class CarCatalogEntry
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string sourceAssetPath;
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private CarHandlingSettings handling = new CarHandlingSettings();
        [SerializeField] private Color nitroColor = new Color(0.35f, 0.85f, 1f, 1f);
        [SerializeField] private Color driftSmokeColor = new Color(0.82f, 0.88f, 1f, 0.9f);

        public string Id => id;
        public string DisplayName => displayName;
        public string SourceAssetPath => sourceAssetPath;
        public GameObject ModelPrefab => modelPrefab;
        public CarHandlingSettings Handling => handling;
        public Color NitroColor => nitroColor;
        public Color DriftSmokeColor => driftSmokeColor;
        public CarHandlingSettings ResolvedHandling => CarCatalogDefaults.ResolveHandling(this);
        public Color ResolvedNitroColor => CarCatalogDefaults.ResolveNitroColor(this);
        public Color ResolvedDriftSmokeColor => CarCatalogDefaults.ResolveDriftColor(this);

        public void SetValues(
            string newId,
            string newDisplayName,
            string newSourceAssetPath,
            GameObject newModelPrefab,
            CarHandlingSettings newHandling,
            Color newNitroColor,
            Color newDriftSmokeColor)
        {
            id = newId;
            displayName = newDisplayName;
            sourceAssetPath = newSourceAssetPath;
            modelPrefab = newModelPrefab;
            handling = newHandling ?? new CarHandlingSettings();
            nitroColor = newNitroColor;
            driftSmokeColor = newDriftSmokeColor;
        }
    }

    [Serializable]
    public class CarHandlingSettings
    {
        [SerializeField] private float maxForwardSpeed = 32f;
        [SerializeField] private float maxReverseSpeed = 10f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float reverseAcceleration = 10f;
        [SerializeField] private float brakeForce = 24f;
        [SerializeField] private float steerAngleAtLowSpeed = 110f;
        [SerializeField] private float steerAngleAtHighSpeed = 48f;
        [SerializeField] private float normalLateralGrip = 4.5f;
        [SerializeField] private float driftLateralGrip = 1.8f;
        [SerializeField] private float driftSteerMultiplier = 1.2f;
        [SerializeField] private float minimumDriftSpeed = 8f;
        [SerializeField] private float maxNitro = 100f;
        [SerializeField] private float nitroGainPerSecond = 18f;
        [SerializeField] private float nitroDrainPerSecond = 30f;
        [SerializeField] private float minimumNitroToBoost = 5f;
        [SerializeField] private float nitroAccelerationBonus = 10f;
        [SerializeField] private float nitroTopSpeedBonus = 8f;
        [SerializeField] private float visualDriftLeanAngle = 12f;
        [SerializeField] private float visualLeanSmoothing = 8f;

        public float MaxForwardSpeed => maxForwardSpeed;
        public float MaxReverseSpeed => maxReverseSpeed;
        public float Acceleration => acceleration;
        public float ReverseAcceleration => reverseAcceleration;
        public float BrakeForce => brakeForce;
        public float SteerAngleAtLowSpeed => steerAngleAtLowSpeed;
        public float SteerAngleAtHighSpeed => steerAngleAtHighSpeed;
        public float NormalLateralGrip => normalLateralGrip;
        public float DriftLateralGrip => driftLateralGrip;
        public float DriftSteerMultiplier => driftSteerMultiplier;
        public float MinimumDriftSpeed => minimumDriftSpeed;
        public float MaxNitro => maxNitro;
        public float NitroGainPerSecond => nitroGainPerSecond;
        public float NitroDrainPerSecond => nitroDrainPerSecond;
        public float MinimumNitroToBoost => minimumNitroToBoost;
        public float NitroAccelerationBonus => nitroAccelerationBonus;
        public float NitroTopSpeedBonus => nitroTopSpeedBonus;
        public float VisualDriftLeanAngle => visualDriftLeanAngle;
        public float VisualLeanSmoothing => visualLeanSmoothing;

        public void SetValues(
            float newMaxForwardSpeed,
            float newMaxReverseSpeed,
            float newAcceleration,
            float newReverseAcceleration,
            float newBrakeForce,
            float newSteerAngleAtLowSpeed,
            float newSteerAngleAtHighSpeed,
            float newNormalLateralGrip,
            float newDriftLateralGrip,
            float newDriftSteerMultiplier,
            float newMinimumDriftSpeed,
            float newMaxNitro,
            float newNitroGainPerSecond,
            float newNitroDrainPerSecond,
            float newMinimumNitroToBoost,
            float newNitroAccelerationBonus,
            float newNitroTopSpeedBonus,
            float newVisualDriftLeanAngle,
            float newVisualLeanSmoothing)
        {
            maxForwardSpeed = newMaxForwardSpeed;
            maxReverseSpeed = newMaxReverseSpeed;
            acceleration = newAcceleration;
            reverseAcceleration = newReverseAcceleration;
            brakeForce = newBrakeForce;
            steerAngleAtLowSpeed = newSteerAngleAtLowSpeed;
            steerAngleAtHighSpeed = newSteerAngleAtHighSpeed;
            normalLateralGrip = newNormalLateralGrip;
            driftLateralGrip = newDriftLateralGrip;
            driftSteerMultiplier = newDriftSteerMultiplier;
            minimumDriftSpeed = newMinimumDriftSpeed;
            maxNitro = newMaxNitro;
            nitroGainPerSecond = newNitroGainPerSecond;
            nitroDrainPerSecond = newNitroDrainPerSecond;
            minimumNitroToBoost = newMinimumNitroToBoost;
            nitroAccelerationBonus = newNitroAccelerationBonus;
            nitroTopSpeedBonus = newNitroTopSpeedBonus;
            visualDriftLeanAngle = newVisualDriftLeanAngle;
            visualLeanSmoothing = newVisualLeanSmoothing;
        }
    }

    internal static class CarCatalogDefaults
    {
        private static readonly Color DefaultNitroColor = new Color(0.35f, 0.85f, 1f, 1f);
        private static readonly Color DefaultDriftColor = new Color(0.82f, 0.88f, 1f, 0.9f);

        public static CarHandlingSettings ResolveHandling(CarCatalogEntry entry)
        {
            if (entry == null)
            {
                return new CarHandlingSettings();
            }

            if (!LooksUntuned(entry.Handling))
            {
                return entry.Handling;
            }

            return CreatePreset(GetProfileIndex(entry));
        }

        public static Color ResolveNitroColor(CarCatalogEntry entry)
        {
            if (entry == null || entry.NitroColor != DefaultNitroColor)
            {
                return entry?.NitroColor ?? DefaultNitroColor;
            }

            return GetNitroColor(GetProfileIndex(entry));
        }

        public static Color ResolveDriftColor(CarCatalogEntry entry)
        {
            if (entry == null || entry.DriftSmokeColor != DefaultDriftColor)
            {
                return entry?.DriftSmokeColor ?? DefaultDriftColor;
            }

            return GetDriftColor(GetProfileIndex(entry));
        }

        private static bool LooksUntuned(CarHandlingSettings handling)
        {
            if (handling == null)
            {
                return true;
            }

            return Mathf.Approximately(handling.MaxForwardSpeed, 32f)
                && Mathf.Approximately(handling.Acceleration, 18f)
                && Mathf.Approximately(handling.DriftLateralGrip, 1.8f)
                && Mathf.Approximately(handling.MaxNitro, 100f)
                && Mathf.Approximately(handling.NitroTopSpeedBonus, 8f);
        }

        private static int GetProfileIndex(CarCatalogEntry entry)
        {
            string sourcePath = entry.SourceAssetPath ?? string.Empty;
            string folderName = Path.GetFileName(Path.GetDirectoryName(sourcePath) ?? string.Empty);
            if (int.TryParse(folderName, out int folderIndex))
            {
                return Mathf.Clamp(folderIndex - 1, 0, 3);
            }

            string displayName = entry.DisplayName ?? string.Empty;
            for (int i = 1; i <= 4; i++)
            {
                if (displayName.IndexOf(i.ToString(), StringComparison.Ordinal) >= 0)
                {
                    return i - 1;
                }
            }

            return 0;
        }

        private static CarHandlingSettings CreatePreset(int index)
        {
            CarHandlingSettings settings = new CarHandlingSettings();
            switch (index % 4)
            {
                case 0:
                    settings.SetValues(34f, 11f, 19f, 10.5f, 25f, 112f, 50f, 4.8f, 1.95f, 1.2f, 8f, 105f, 18f, 30f, 5f, 10f, 8f, 12f, 8f);
                    break;
                case 1:
                    settings.SetValues(32.5f, 10f, 18f, 10f, 24f, 118f, 54f, 4.2f, 1.45f, 1.35f, 7f, 95f, 20f, 28f, 4f, 9f, 7f, 14f, 9f);
                    break;
                case 2:
                    settings.SetValues(35.5f, 10f, 20f, 10f, 24f, 104f, 46f, 5f, 2.1f, 1.15f, 8.5f, 90f, 16f, 34f, 5f, 12f, 10f, 11f, 8f);
                    break;
                default:
                    settings.SetValues(37f, 10.5f, 17.5f, 9f, 23f, 98f, 42f, 5.4f, 2.4f, 1.05f, 9f, 110f, 15f, 26f, 6f, 9f, 11f, 10f, 7f);
                    break;
            }

            return settings;
        }

        private static Color GetNitroColor(int index)
        {
            switch (index % 4)
            {
                case 0: return new Color(0.35f, 0.85f, 1f, 1f);
                case 1: return new Color(1f, 0.55f, 0.22f, 1f);
                case 2: return new Color(0.55f, 1f, 0.42f, 1f);
                default: return new Color(0.9f, 0.42f, 1f, 1f);
            }
        }

        private static Color GetDriftColor(int index)
        {
            switch (index % 4)
            {
                case 0: return new Color(0.82f, 0.9f, 1f, 0.9f);
                case 1: return new Color(1f, 0.88f, 0.76f, 0.9f);
                case 2: return new Color(0.86f, 1f, 0.82f, 0.9f);
                default: return new Color(0.95f, 0.82f, 1f, 0.9f);
            }
        }
    }
}
