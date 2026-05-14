using System.Threading.Tasks;

namespace SpeedClone.Online
{
    public class FusionRoomBackend : IOnlineRoomBackend
    {
        private readonly FusionNetworkRuntime runtime;

        public FusionRoomBackend()
        {
            runtime = FusionNetworkRuntime.Instance;
        }

        public string BackendName => "Photon Fusion";
        public bool IsConnected { get; private set; }
        public bool IsInstalled => runtime != null && runtime.IsFusionInstalled;
        public bool SupportsInternetRooms => true;
        public bool SupportsLanRooms => true;
        public string CurrentStatus => runtime == null ? "Fusion runtime unavailable." : runtime.LastStatus;

        public void Initialize()
        {
            IsConnected = false;
        }

        public async Task<bool> CreateRoomAsync(string roomCode, string playerName)
        {
            bool success = runtime != null && await runtime.StartHostAsync(roomCode);
            IsConnected = success;
            return success;
        }

        public async Task<bool> JoinRoomAsync(string roomCode, string playerName)
        {
            bool success = runtime != null && await runtime.StartClientAsync(roomCode);
            IsConnected = success;
            return success;
        }

        public async Task<bool> StartRaceAsync(string sceneName)
        {
            bool success = runtime != null && await runtime.StartRaceSceneAsync(sceneName);
            IsConnected = runtime != null && runtime.IsSessionRunning;
            return success;
        }

        public async Task LeaveRoomAsync()
        {
            if (runtime != null)
            {
                await runtime.ShutdownAsync();
            }

            IsConnected = false;
        }

        public void SetReady(bool ready)
        {
            // Ready state is tracked locally now; networked ready RPC will be wired next.
        }
    }
}
