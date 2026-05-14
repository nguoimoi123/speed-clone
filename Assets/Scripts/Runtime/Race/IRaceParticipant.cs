using UnityEngine;

namespace SpeedClone.Race
{
    public interface IRaceParticipant
    {
        Transform ParticipantTransform { get; }
        string ParticipantName { get; }
        bool IsPlayer { get; }
        void SetRaceControlsLocked(bool locked);
        void SetRespawnPoint(Vector3 position, Quaternion rotation);
    }
}
