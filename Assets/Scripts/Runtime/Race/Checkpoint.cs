using SpeedClone.Vehicle;
using SpeedClone.AI;
using UnityEngine;

namespace SpeedClone.Race
{
    [RequireComponent(typeof(BoxCollider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private int checkpointIndex;

        public int CheckpointIndex => checkpointIndex;

        private void Reset()
        {
            EnsureTrigger();
        }

        private void Awake()
        {
            EnsureTrigger();
        }

        private void OnTriggerEnter(Collider other)
        {
            CarController car = other.GetComponentInParent<CarController>();
            if (car != null)
            {
                RaceManager raceManager = FindAnyObjectByType<RaceManager>();
                if (raceManager != null)
                {
                    raceManager.RegisterCheckpoint(this, car);
                }
                return;
            }

            AIDriverController aiDriver = other.GetComponentInParent<AIDriverController>();
            if (aiDriver != null)
            {
                RaceManager raceManager = FindAnyObjectByType<RaceManager>();
                if (raceManager != null)
                {
                    raceManager.RegisterCheckpoint(this, aiDriver);
                }
            }
        }

        private void EnsureTrigger()
        {
            BoxCollider boxCollider = GetComponent<BoxCollider>();
            boxCollider.isTrigger = true;
            boxCollider.size = Vector3.one;
        }
    }
}
