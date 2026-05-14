using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using SpeedClone.AI;
using SpeedClone.Cameras;
using SpeedClone.Core;
using SpeedClone.Race;
using SpeedClone.UI;
using SpeedClone.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedClone.Online
{
    public class FusionNetworkRuntime : MonoBehaviour, INetworkRunnerCallbacks
    {
        private const string OnlineCarPrefabPath = "Online/OnlineCarPlayer";
        private const string OnlineLobbySceneName = "OnlineLobbyScene";

        private static FusionNetworkRuntime instance;

        private NetworkRunner runner;
        private NetworkSceneManagerDefault sceneManager;
        private NetworkObject onlineCarPrefab;
        private bool terminatingSession;

        public static FusionNetworkRuntime Instance
        {
            get
            {
                if (instance != null)
                {
                    return instance;
                }

                GameObject root = new GameObject("FusionNetworkRuntime");
                instance = root.AddComponent<FusionNetworkRuntime>();
                DontDestroyOnLoad(root);
                return instance;
            }
        }

        public bool IsFusionInstalled => true;
        public bool IsSessionRunning => runner != null && runner.IsRunning;
        public string LastStatus { get; private set; } = "Fusion runtime not initialized.";

        public static void CleanupStaleLocalStateIfPresent()
        {
            CleanupOnlineSceneArtifacts();

            if (instance == null)
            {
                return;
            }

            if (instance.runner == null || !instance.runner.IsRunning)
            {
                if (instance.sceneManager != null)
                {
                    Destroy(instance.sceneManager);
                    instance.sceneManager = null;
                }

                Destroy(instance.gameObject);
                instance = null;
            }
        }

        public static async void LeaveSessionAndLoadScene(string sceneName)
        {
            if (instance != null && instance.runner != null && instance.runner.IsRunning)
            {
                await instance.TerminateRoomAsync("Left online session.", sceneName);
                return;
            }

            CleanupStaleLocalStateIfPresent();
            OnlineSessionState.LeaveRoom();

            if (!string.IsNullOrWhiteSpace(sceneName) && SceneManager.GetActiveScene().name != sceneName)
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public async Task<bool> StartHostAsync(string roomCode)
        {
            return await StartSharedSessionAsync(roomCode, true);
        }

        public async Task<bool> StartClientAsync(string roomCode)
        {
            return await StartSharedSessionAsync(roomCode, false);
        }

        public async Task<bool> StartRaceSceneAsync(string sceneName)
        {
            if (runner == null || !runner.IsRunning)
            {
                LastStatus = "Fusion runner is not active yet.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                LastStatus = "Target race scene is empty.";
                return false;
            }

            _ = runner.LoadScene(sceneName, LoadSceneMode.Single, LocalPhysicsMode.None, true);
            LastStatus = $"Loading online race scene {sceneName}...";
            await Task.Yield();
            return true;
        }

        public async Task ShutdownAsync()
        {
            if (terminatingSession)
            {
                return;
            }

            terminatingSession = true;

            if (runner == null)
            {
                CleanupOnlineSceneArtifacts();
                OnlineSessionState.LeaveRoom();
                LastStatus = "No active Fusion runner.";
                terminatingSession = false;
                return;
            }

            NetworkRunner runnerToShutdown = runner;
            runner = null;

            runnerToShutdown.RemoveCallbacks(this);
            await runnerToShutdown.Shutdown();

            if (sceneManager != null)
            {
                Destroy(sceneManager);
                sceneManager = null;
            }

            CleanupOnlineSceneArtifacts();
            Destroy(runnerToShutdown);
            OnlineSessionState.LeaveRoom();
            LastStatus = "Fusion runner shut down.";
            terminatingSession = false;
        }

        private async Task<bool> StartSharedSessionAsync(string roomCode, bool createdByHostButton)
        {
            if (!HasPhotonAppSettingsAsset())
            {
                LastStatus = "PhotonAppSettings / AppId Fusion is missing.";
                return false;
            }

            if (runner != null)
            {
                await ShutdownAsync();
            }

            runner = GetComponent<NetworkRunner>();
            if (runner == null)
            {
                runner = gameObject.AddComponent<NetworkRunner>();
            }

            runner.name = "FusionRunner";
            runner.ProvideInput = false;
            runner.AddCallbacks(this);

            sceneManager = GetComponent<NetworkSceneManagerDefault>();
            if (sceneManager == null)
            {
                sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();
            }

            Scene activeScene = SceneManager.GetActiveScene();
            NetworkSceneInfo sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(SceneRef.FromIndex(activeScene.buildIndex), LoadSceneMode.Additive);

            StartGameArgs args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = roomCode,
                PlayerCount = 8,
                SceneManager = sceneManager,
                Scene = sceneInfo,
                EnableClientSessionCreation = createdByHostButton
            };

            StartGameResult result = await runner.StartGame(args);
            if (!result.Ok)
            {
                LastStatus = string.IsNullOrWhiteSpace(result.ShutdownReason.ToString())
                    ? "Fusion session failed to start."
                    : $"Fusion session failed: {result.ShutdownReason}";
                return false;
            }

            LastStatus = createdByHostButton
                ? $"Shared session {roomCode} created."
                : $"Joined shared session {roomCode}.";
            return true;
        }

        private void PrepareOnlineRaceScene()
        {
            foreach (RaceManager raceManager in FindObjectsByType<RaceManager>())
            {
                raceManager.enabled = false;
            }

            foreach (AIDriverController aiDriver in FindObjectsByType<AIDriverController>())
            {
                aiDriver.gameObject.SetActive(false);
            }

            foreach (CarController carController in FindObjectsByType<CarController>())
            {
                if (carController.GetComponent<NetworkObject>() == null)
                {
                    carController.gameObject.SetActive(false);
                }
            }
        }

        private void TrySpawnLocalPlayerCar()
        {
            if (runner == null || !runner.IsRunning)
            {
                return;
            }

            if (runner.TryGetPlayerObject(runner.LocalPlayer, out NetworkObject existing) && existing != null)
            {
                OnlineNetworkCarAvatar existingAvatar = existing.GetComponent<OnlineNetworkCarAvatar>();
                if (existingAvatar != null)
                {
                    existingAvatar.BindLocalPresentation();
                }

                return;
            }

            if (onlineCarPrefab == null)
            {
                onlineCarPrefab = Resources.Load<NetworkObject>(OnlineCarPrefabPath);
            }

            if (onlineCarPrefab == null)
            {
                LastStatus = "Online car prefab was not found. Re-open Unity and let the online asset bootstrap create it.";
                return;
            }

            ResolveSpawnPose(runner.LocalPlayer, out Vector3 spawnPosition, out Quaternion spawnRotation);

            NetworkObject spawnedObject = runner.Spawn(
                onlineCarPrefab,
                spawnPosition,
                spawnRotation,
                runner.LocalPlayer,
                (spawnRunner, spawned) =>
                {
                    OnlineNetworkCarAvatar avatar = spawned.GetComponent<OnlineNetworkCarAvatar>();
                    if (avatar != null)
                    {
                        avatar.SetInitialConfiguration(
                            GameFlowState.SelectedCarId,
                            OnlineSessionState.PlayerName);
                    }
                });

            if (spawnedObject == null)
            {
                LastStatus = "Fusion failed to spawn the local online car.";
                return;
            }

            runner.SetPlayerObject(runner.LocalPlayer, spawnedObject);

            OnlineNetworkCarAvatar localAvatar = spawnedObject.GetComponent<OnlineNetworkCarAvatar>();
            if (localAvatar != null)
            {
                localAvatar.BindLocalPresentation();
            }

            LastStatus = $"Spawned online car for player {runner.LocalPlayer.PlayerId}.";
        }

        private static void ResolveSpawnPose(PlayerRef player, out Vector3 position, out Quaternion rotation)
        {
            StartGridDefinition grid = UnityEngine.Object.FindAnyObjectByType<StartGridDefinition>();
            if (grid != null && grid.SpawnPointCount > 0)
            {
                int playerIndex = Mathf.Max(0, player.PlayerId);
                Transform spawnPoint = grid.GetSpawnPoint(playerIndex % grid.SpawnPointCount);
                if (spawnPoint != null)
                {
                    position = spawnPoint.position;
                    rotation = spawnPoint.rotation;
                    return;
                }
            }

            Checkpoint[] checkpoints = UnityEngine.Object.FindObjectsByType<Checkpoint>();
            if (checkpoints != null && checkpoints.Length > 0)
            {
                Checkpoint startCheckpoint = null;
                for (int i = 0; i < checkpoints.Length; i++)
                {
                    if (checkpoints[i] != null && checkpoints[i].CheckpointIndex == 0)
                    {
                        startCheckpoint = checkpoints[i];
                        break;
                    }
                }

                startCheckpoint ??= checkpoints[0];
                Transform anchor = startCheckpoint.transform;

                int playerIndex = Mathf.Max(0, player.PlayerId);
                int row = playerIndex / 2;
                int lane = playerIndex % 2;
                float lateralOffset = lane == 0 ? -1.3f : 1.3f;

                position = anchor.position - anchor.forward * (3f + row * 5.5f) + anchor.right * lateralOffset + Vector3.up * 0.5f;
                rotation = anchor.rotation;
                return;
            }

            position = new Vector3(player.PlayerId * 3f, 0.5f, 0f);
            rotation = Quaternion.identity;
        }

        private static bool LooksLikeRaceScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return false;
            }

            if (UnityEngine.Object.FindAnyObjectByType<StartGridDefinition>() != null)
            {
                return true;
            }

            if (UnityEngine.Object.FindAnyObjectByType<RaceManager>() != null)
            {
                return true;
            }

            return false;
        }

        private static bool HasPhotonAppSettingsAsset()
        {
            return Resources.Load("PhotonAppSettings") != null;
        }

        private async Task TerminateRoomAsync(string reason, string targetSceneName)
        {
            if (terminatingSession)
            {
                return;
            }

            LastStatus = reason;
            await ShutdownAsync();

            if (!string.IsNullOrWhiteSpace(targetSceneName) && SceneManager.GetActiveScene().name != targetSceneName)
            {
                SceneManager.LoadScene(targetSceneName);
            }
        }

        private static void CleanupOnlineSceneArtifacts()
        {
            foreach (OnlineNetworkCarAvatar avatar in FindObjectsByType<OnlineNetworkCarAvatar>())
            {
                if (avatar != null)
                {
                    Destroy(avatar.gameObject);
                }
            }
        }

        public void OnConnectedToServer(NetworkRunner runner)
        {
            LastStatus = "Connected to Photon Fusion session.";
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            LastStatus = $"Player {player.PlayerId} joined room.";
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            LastStatus = $"Player {player.PlayerId} left room.";
            _ = TerminateRoomAsync($"Player {player.PlayerId} left. Room closed.", OnlineLobbySceneName);
        }

        public void OnSceneLoadDone(NetworkRunner runner)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            LastStatus = $"Scene {activeScene.name} loaded through Fusion.";

            if (!LooksLikeRaceScene(activeScene))
            {
                return;
            }

            PrepareOnlineRaceScene();
            TrySpawnLocalPlayerCar();
        }

        public void OnSceneLoadStart(NetworkRunner runner)
        {
            LastStatus = "Fusion scene load started.";
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            LastStatus = $"Fusion shutdown: {shutdownReason}";
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            LastStatus = $"Disconnected from server: {reason}";
            _ = TerminateRoomAsync($"Disconnected from room: {reason}", OnlineLobbySceneName);
        }

        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            LastStatus = $"Fusion connect failed: {reason}";
        }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}
