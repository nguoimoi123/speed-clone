using System;
using SpeedClone.Core;
using SpeedClone.Data;
using UnityEngine;

namespace SpeedClone.Online
{
    public static class OnlineSessionState
    {
        private const string PlayerNameKey = "SpeedClone.Online.PlayerName";
        private const string LastRoomCodeKey = "SpeedClone.Online.LastRoomCode";
        private const string LastBackendKey = "SpeedClone.Online.Backend";

        public static string PlayerName
        {
            get => PlayerPrefs.GetString(PlayerNameKey, "Player");
            private set
            {
                PlayerPrefs.SetString(PlayerNameKey, string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim());
                PlayerPrefs.Save();
            }
        }

        public static string CurrentRoomCode
        {
            get => PlayerPrefs.GetString(LastRoomCodeKey, string.Empty);
            private set
            {
                PlayerPrefs.SetString(LastRoomCodeKey, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        public static string BackendName
        {
            get => PlayerPrefs.GetString(LastBackendKey, "Photon Fusion");
            private set
            {
                PlayerPrefs.SetString(LastBackendKey, string.IsNullOrWhiteSpace(value) ? "Photon Fusion" : value);
                PlayerPrefs.Save();
            }
        }

        public static bool InRoom { get; private set; }
        public static bool IsHost { get; private set; }
        public static bool IsReady { get; private set; }
        public static string StatusMessage { get; private set; } = "Prepare your online race setup.";

        public static string SelectedCarId => GameFlowState.SelectedCarId;
        public static string SelectedMapId => GameFlowState.SelectedMapId;
        public static string TargetRaceScene => GameFlowState.TargetRaceScene;

        public static void SetPlayerName(string playerName)
        {
            PlayerName = playerName;
        }

        public static void SetBackendName(string backendName)
        {
            BackendName = backendName;
        }

        public static void CreateRoom(string roomCode)
        {
            InRoom = true;
            IsHost = true;
            IsReady = false;
            CurrentRoomCode = roomCode;
            StatusMessage = $"Room {roomCode} created. Fusion host is running.";
        }

        public static void JoinRoom(string roomCode)
        {
            InRoom = true;
            IsHost = false;
            IsReady = false;
            CurrentRoomCode = roomCode;
            StatusMessage = $"Joined room {roomCode}. Fusion client is connected.";
        }

        public static void LeaveRoom()
        {
            InRoom = false;
            IsHost = false;
            IsReady = false;
            CurrentRoomCode = string.Empty;
            StatusMessage = "Left room. You can create or join a new one.";
        }

        public static void SetReady(bool ready)
        {
            IsReady = ready;
            StatusMessage = ready ? "Ready to race." : "Not ready.";
        }

        public static void SetStatusMessage(string message)
        {
            StatusMessage = string.IsNullOrWhiteSpace(message) ? string.Empty : message;
        }

        public static string GenerateRoomCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
            char[] buffer = new char[6];
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] = alphabet[random.Next(alphabet.Length)];
            }

            return new string(buffer);
        }

        public static void SelectCar(CarCatalogEntry entry)
        {
            GameFlowState.SetSelectedCar(entry);
        }

        public static void SelectMap(MapCatalogEntry entry)
        {
            GameFlowState.SetSelectedMap(entry);
            if (entry != null && !string.IsNullOrWhiteSpace(entry.RaceSceneName))
            {
                GameFlowState.SetTargetRaceScene(entry.RaceSceneName);
            }
        }
    }
}
