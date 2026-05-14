using System.Threading.Tasks;

namespace SpeedClone.Online
{
    public interface IOnlineRoomBackend
    {
        string BackendName { get; }
        bool IsConnected { get; }
        bool IsInstalled { get; }
        bool SupportsInternetRooms { get; }
        bool SupportsLanRooms { get; }
        string CurrentStatus { get; }

        void Initialize();
        Task<bool> CreateRoomAsync(string roomCode, string playerName);
        Task<bool> JoinRoomAsync(string roomCode, string playerName);
        Task<bool> StartRaceAsync(string sceneName);
        Task LeaveRoomAsync();
        void SetReady(bool ready);
    }
}
