using SpeedClone.Race;
using SpeedClone.Vehicle;
using UnityEngine;

namespace SpeedClone.AI
{
    [RequireComponent(typeof(Rigidbody))]
    public class AIDriverController : MonoBehaviour, IRaceParticipant
    {
        private enum AISkillLevel
        {
            Auto,
            Easy,
            Normal,
            Hard
        }

        [SerializeField] private string participantName = "AI";
        [SerializeField] private AISkillLevel skillLevel = AISkillLevel.Auto;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float maxSpeed = 26f;
        [SerializeField] private float acceleration = 15f;
        [SerializeField] private float steerStrength = 95f;
        [SerializeField] private float waypointReachDistance = 6f;
        [SerializeField] private float lateralGrip = 4f;
        [SerializeField] private float driftLateralGrip = 2.4f;
        [SerializeField] private float cornerSlowdownAngle = 30f;
        [SerializeField] private float heavyCornerAngle = 65f;
        [SerializeField] private float minimumCornerSpeed = 11f;
        [SerializeField] private float lookAheadDistance = 5f;
        [SerializeField] private float stuckSpeedThreshold = 1.5f;
        [SerializeField] private float stuckTimeBeforeRespawn = 2.5f;
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.6f, 0f);
        [SerializeField] private float visualDriftLeanAngle = 9f;
        [SerializeField] private float visualLeanSmoothing = 7f;

        private Rigidbody carRigidbody;
        private RaceManager raceManager;
        private int targetCheckpointIndex = 1;
        private bool controlsLocked = true;
        private float stuckTimer;
        private Vector3 respawnPosition;
        private Quaternion respawnRotation;
        private float skillSpeedMultiplier = 1f;
        private float skillAccelerationMultiplier = 1f;
        private float skillGripMultiplier = 1f;
        private float skillCornerBias = 1f;
        private string defaultParticipantName = "AI";

        public Transform ParticipantTransform => transform;
        public string ParticipantName => participantName;
        public bool IsPlayer => false;
        public bool IsDrifting { get; private set; }

        private void Reset()
        {
            carRigidbody = GetComponent<Rigidbody>();
            carRigidbody.mass = 1200f;
            carRigidbody.linearDamping = 0.05f;
            carRigidbody.angularDamping = 2f;
            carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            carRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            EnsureColliderFromRenderers();
        }

        private void Awake()
        {
            carRigidbody = GetComponent<Rigidbody>();
            carRigidbody.centerOfMass = centerOfMassOffset;
            respawnPosition = transform.position;
            respawnRotation = transform.rotation;
            defaultParticipantName = participantName;
            ApplySkillProfile();

            if (visualRoot == null)
            {
                visualRoot = transform.Find("CarVisual");
                if (visualRoot == null)
                {
                    visualRoot = transform;
                }
            }

            ImportedCarCleanupUtility.RemoveEditorOnlyChildren(visualRoot.gameObject);
            ImportedCarCleanupUtility.ApplyStandardCarPresentation(visualRoot.gameObject, false);
        }

        private void Start()
        {
            raceManager = FindAnyObjectByType<RaceManager>();
        }

        private void FixedUpdate()
        {
            if (controlsLocked || raceManager == null || raceManager.CheckpointCount == 0)
            {
                return;
            }

            Transform target = raceManager.GetCheckpointTransform(targetCheckpointIndex);
            if (target == null)
            {
                return;
            }

            Vector3 targetOnPlane = new Vector3(target.position.x, transform.position.y, target.position.z);
            Vector3 toTarget = targetOnPlane - transform.position;

            if (toTarget.magnitude <= waypointReachDistance)
            {
                targetCheckpointIndex = (targetCheckpointIndex + 1) % raceManager.CheckpointCount;
                target = raceManager.GetCheckpointTransform(targetCheckpointIndex);
                if (target == null)
                {
                    return;
                }

                targetOnPlane = new Vector3(target.position.x, transform.position.y, target.position.z);
                toTarget = targetOnPlane - transform.position;
            }

            Vector3 desiredPoint = GetLookAheadPoint(targetOnPlane, toTarget);
            Vector3 localTarget = transform.InverseTransformPoint(desiredPoint);
            float steer = Mathf.Clamp(localTarget.x / Mathf.Max(1f, localTarget.magnitude), -1f, 1f);
            float cornerAngle = Vector3.Angle(transform.forward, toTarget.normalized);
            float desiredSpeed = CalculateDesiredSpeed(cornerAngle);
            float currentSpeed = carRigidbody.linearVelocity.magnitude;
            IsDrifting = cornerAngle >= cornerSlowdownAngle && currentSpeed >= minimumCornerSpeed * 0.9f;

            if (currentSpeed < desiredSpeed)
            {
                carRigidbody.AddForce(transform.forward * acceleration * skillAccelerationMultiplier, ForceMode.Acceleration);
            }
            else
            {
                carRigidbody.AddForce(-transform.forward * acceleration * 0.45f, ForceMode.Acceleration);
            }

            float steerMultiplier = Mathf.Lerp(1f, 1.35f, Mathf.InverseLerp(cornerSlowdownAngle, heavyCornerAngle, cornerAngle));
            if (IsDrifting)
            {
                steerMultiplier *= 1.12f;
            }

            float deltaYaw = steer * steerStrength * steerMultiplier * Time.fixedDeltaTime;
            Quaternion targetRotation = Quaternion.Euler(0f, carRigidbody.rotation.eulerAngles.y + deltaYaw, 0f);
            carRigidbody.MoveRotation(targetRotation);

            Vector3 localVelocity = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float targetGrip = IsDrifting ? driftLateralGrip : lateralGrip;
            localVelocity.x = Mathf.Lerp(localVelocity.x, 0f, targetGrip * skillGripMultiplier * Time.fixedDeltaTime);
            carRigidbody.linearVelocity = transform.TransformDirection(localVelocity);

            UpdateVisuals(steer);
            UpdateStuckRecovery(currentSpeed);
        }

        public void SetRaceControlsLocked(bool locked)
        {
            controlsLocked = locked;
            if (locked)
            {
                stuckTimer = 0f;
                IsDrifting = false;
            }
        }

        public void SetRespawnPoint(Vector3 position, Quaternion rotation)
        {
            respawnPosition = position;
            respawnRotation = rotation;
        }

        public void SetTargetCheckpointIndex(int index)
        {
            targetCheckpointIndex = index;
        }

        private Vector3 GetLookAheadPoint(Vector3 checkpointPosition, Vector3 toCheckpoint)
        {
            Vector3 direction = toCheckpoint.sqrMagnitude > 0.001f ? toCheckpoint.normalized : transform.forward;
            float distance = Mathf.Min(lookAheadDistance, toCheckpoint.magnitude * 0.5f);
            return checkpointPosition - direction * distance;
        }

        private float CalculateDesiredSpeed(float cornerAngle)
        {
            if (cornerAngle <= cornerSlowdownAngle)
            {
                return maxSpeed * skillSpeedMultiplier;
            }

            float adjustedHeavyCornerAngle = Mathf.Lerp(cornerSlowdownAngle + 10f, heavyCornerAngle, skillCornerBias);
            float turnFactor = Mathf.InverseLerp(cornerSlowdownAngle, adjustedHeavyCornerAngle, cornerAngle);
            return Mathf.Lerp(maxSpeed * skillSpeedMultiplier, minimumCornerSpeed, turnFactor);
        }

        private void UpdateStuckRecovery(float currentSpeed)
        {
            if (currentSpeed > stuckSpeedThreshold)
            {
                stuckTimer = 0f;
                return;
            }

            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer < stuckTimeBeforeRespawn)
            {
                return;
            }

            stuckTimer = 0f;
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
            carRigidbody.position = respawnPosition;
            carRigidbody.rotation = respawnRotation;
            carRigidbody.MovePosition(respawnPosition);
            carRigidbody.MoveRotation(respawnRotation);
        }

        public void SnapToPose(Vector3 position, Quaternion rotation)
        {
            respawnPosition = position;
            respawnRotation = rotation;
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(position, rotation);
        }

        private void ApplySkillProfile()
        {
            AISkillLevel resolvedSkill = ResolveSkillLevel();

            switch (resolvedSkill)
            {
                case AISkillLevel.Easy:
                    skillSpeedMultiplier = 0.9f;
                    skillAccelerationMultiplier = 0.9f;
                    skillGripMultiplier = 0.92f;
                    skillCornerBias = 0.82f;
                    ApplyDefaultName("AI Easy");
                    break;
                case AISkillLevel.Hard:
                    skillSpeedMultiplier = 1.08f;
                    skillAccelerationMultiplier = 1.07f;
                    skillGripMultiplier = 1.12f;
                    skillCornerBias = 1.15f;
                    ApplyDefaultName("AI Hard");
                    break;
                default:
                    skillSpeedMultiplier = 1f;
                    skillAccelerationMultiplier = 1f;
                    skillGripMultiplier = 1f;
                    skillCornerBias = 1f;
                    ApplyDefaultName("AI Normal");
                    break;
            }
        }

        private void ApplyDefaultName(string fallbackName)
        {
            if (string.IsNullOrWhiteSpace(defaultParticipantName) || defaultParticipantName == "AI")
            {
                participantName = fallbackName;
            }
        }

        private AISkillLevel ResolveSkillLevel()
        {
            if (skillLevel != AISkillLevel.Auto)
            {
                return skillLevel;
            }

            string objectName = gameObject.name.ToLowerInvariant();
            if (objectName.Contains("01"))
            {
                return AISkillLevel.Easy;
            }

            if (objectName.Contains("03"))
            {
                return AISkillLevel.Hard;
            }

            return AISkillLevel.Normal;
        }

        private void UpdateVisuals(float steerInput)
        {
            if (visualRoot == null || visualRoot == transform)
            {
                return;
            }

            float leanTarget = IsDrifting ? -steerInput * visualDriftLeanAngle : 0f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, leanTarget);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, visualLeanSmoothing * Time.fixedDeltaTime);
        }

        private void EnsureColliderFromRenderers()
        {
            if (GetComponent<Collider>() != null)
            {
                return;
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                gameObject.AddComponent<BoxCollider>();
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
            boxCollider.center = transform.InverseTransformPoint(bounds.center);
            boxCollider.size = bounds.size;
        }
    }
}
