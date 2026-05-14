using SpeedClone.Data;
using UnityEngine;

namespace SpeedClone.Core
{
    public static class GameFlowState
    {
        private const string SelectedCarIdKey = "SpeedClone.SelectedCarId";
        private const string SelectedMapIdKey = "SpeedClone.SelectedMapId";
        private const string TargetRaceSceneKey = "SpeedClone.TargetRaceScene";

        public static string SelectedCarId
        {
            get => PlayerPrefs.GetString(SelectedCarIdKey, string.Empty);
            private set
            {
                PlayerPrefs.SetString(SelectedCarIdKey, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        public static string TargetRaceScene
        {
            get => PlayerPrefs.GetString(TargetRaceSceneKey, "SampleScene");
            private set
            {
                PlayerPrefs.SetString(TargetRaceSceneKey, string.IsNullOrWhiteSpace(value) ? "SampleScene" : value);
                PlayerPrefs.Save();
            }
        }

        public static string SelectedMapId
        {
            get => PlayerPrefs.GetString(SelectedMapIdKey, string.Empty);
            private set
            {
                PlayerPrefs.SetString(SelectedMapIdKey, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        public static void SetSelectedCar(CarCatalogEntry carEntry)
        {
            SelectedCarId = carEntry == null ? string.Empty : carEntry.Id;
        }

        public static void SetSelectedCarId(string carId)
        {
            SelectedCarId = carId;
        }

        public static void SetSelectedMap(MapCatalogEntry mapEntry)
        {
            SelectedMapId = mapEntry == null ? string.Empty : mapEntry.Id;
        }

        public static void SetSelectedMapId(string mapId)
        {
            SelectedMapId = mapId;
        }

        public static void SetTargetRaceScene(string sceneName)
        {
            TargetRaceScene = sceneName;
        }

        public static void ClearSelection()
        {
            SelectedCarId = string.Empty;
            SelectedMapId = string.Empty;
        }
    }
}
