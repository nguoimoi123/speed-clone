using SpeedClone.Data;
using SpeedClone.Input;
using UnityEngine;

namespace SpeedClone.Online
{
    [RequireComponent(typeof(Rigidbody))]
    public class OnlineCarController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CarHandlingSettings handling = new CarHandlingSettings();

        [Header("Setup")]
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.6f, 0f);
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionSkin = 0.04f;
        [SerializeField] private float groundSnapDistance = 3f;

        private Rigidbody carRigidbody;
        private BoxCollider rootCollider;
        private Vector3 worldVelocity;
        private float currentNitro;
        private float currentSteerInput;
        private Vector3 respawnPosition;
        private Quaternion respawnRotation;
        private bool controlsLocked = true;

        public Transform CameraTarget => cameraTarget;
        public Transform VisualRoot => visualRoot;
        public float SpeedKph => worldVelocity.magnitude * 3.6f;
        public float NormalizedSpeed => handling == null || handling.MaxForwardSpeed <= 0f
            ? 0f
            : Mathf.Clamp01(worldVelocity.magnitude / (handling.MaxForwardSpeed + handling.NitroTopSpeedBonus));
        public float NitroNormalized => handling == null || handling.MaxNitro <= 0f ? 0f : currentNitro / handling.MaxNitro;
        public float NitroAmount => currentNitro;
        public float CurrentSteerInput => currentSteerInput;
        public bool IsDrifting { get; private set; }
        public bool IsBoosting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool ControlsLocked => controlsLocked;
        public CarHandlingSettings Handling => handling;
        public Vector3 WorldVelocity => worldVelocity;

        private void Reset()
        {
            inputReader = GetComponent<PlayerInputReader>();
            carRigidbody = GetComponent<Rigidbody>();
            carRigidbody.mass = 1200f;
            carRigidbody.linearDamping = 0f;
            carRigidbody.angularDamping = 0f;
            carRigidbody.useGravity = false;
            carRigidbody.isKinematic = true;
            EnsureCameraTarget();
        }

        private void Awake()
        {
            carRigidbody = GetComponent<Rigidbody>();
            rootCollider = GetComponent<BoxCollider>();
            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (visualRoot == null)
            {
                visualRoot = transform.Find("SelectedCarVisualRoot");
                if (visualRoot == null)
                {
                    visualRoot = transform;
                }
            }

            EnsureCameraTarget();
            ApplyCenterOfMass();
            ApplyHandlingSettings(handling, true);
            SetRespawnPoint(transform.position, transform.rotation);

            carRigidbody.useGravity = false;
            carRigidbody.isKinematic = true;
        }

        public void SimulateNetworkTick(float deltaTime)
        {
            if (inputReader == null || handling == null)
            {
                return;
            }

            float steerInput = controlsLocked ? 0f : inputReader.Steering;
            float throttleInput = controlsLocked ? 0f : inputReader.Throttle;
            bool brakeHeld = !controlsLocked && inputReader.BrakeHeld;
            currentSteerInput = steerInput;

            UpdateGroundedState();
            UpdateDriftState(steerInput, deltaTime);
            UpdateNitroState(deltaTime);

            Vector3 localVelocity = transform.InverseTransformDirection(worldVelocity);
            float forwardSpeed = localVelocity.z;
            float lateralSpeed = localVelocity.x;

            float maxForwardSpeed = handling.MaxForwardSpeed + (IsBoosting ? handling.NitroTopSpeedBonus : 0f);
            float targetForwardSpeed = forwardSpeed;
            float accel = handling.Acceleration + (IsBoosting ? handling.NitroAccelerationBonus : 0f);

            if (throttleInput > 0.01f)
            {
                targetForwardSpeed = Mathf.MoveTowards(forwardSpeed, maxForwardSpeed, accel * throttleInput * deltaTime);
            }
            else if (brakeHeld)
            {
                if (forwardSpeed > 0.2f)
                {
                    targetForwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, handling.BrakeForce * deltaTime);
                }
                else
                {
                    targetForwardSpeed = Mathf.MoveTowards(forwardSpeed, -handling.MaxReverseSpeed, handling.ReverseAcceleration * deltaTime);
                }
            }
            else
            {
                targetForwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, handling.BrakeForce * 0.25f * deltaTime);
            }

            float planarSpeed = new Vector2(localVelocity.x, localVelocity.z).magnitude;
            float speedFactor = handling.MaxForwardSpeed <= 0f ? 0f : Mathf.Clamp01(planarSpeed / handling.MaxForwardSpeed);
            float steerAngle = Mathf.Lerp(handling.SteerAngleAtLowSpeed, handling.SteerAngleAtHighSpeed, speedFactor);
            if (IsDrifting)
            {
                steerAngle *= handling.DriftSteerMultiplier;
            }

            float yawDelta = steerInput * steerAngle * deltaTime;
            Quaternion nextRotation = Quaternion.Euler(0f, transform.eulerAngles.y + yawDelta, 0f);
            carRigidbody.MoveRotation(nextRotation);

            float grip = IsDrifting ? handling.DriftLateralGrip : handling.NormalLateralGrip;
            float lateralDamp = Mathf.Clamp01(grip * deltaTime);
            lateralSpeed = Mathf.Lerp(lateralSpeed, 0f, lateralDamp);

            Vector3 nextLocalVelocity = new Vector3(lateralSpeed, 0f, targetForwardSpeed);
            worldVelocity = transform.TransformDirection(nextLocalVelocity);

            Vector3 displacement = worldVelocity * deltaTime;
            Vector3 nextPosition = ResolveCollisions(transform.position, nextRotation, displacement);
            nextPosition = SnapToGround(nextPosition);
            carRigidbody.MovePosition(nextPosition);

            UpdateVisuals(deltaTime);
        }

        public void ApplyReplicatedTelemetry(
            Vector3 replicatedVelocity,
            float nitroAmount,
            bool drifting,
            bool boosting,
            bool grounded,
            float steerInput)
        {
            worldVelocity = replicatedVelocity;
            currentNitro = Mathf.Clamp(nitroAmount, 0f, handling != null ? handling.MaxNitro : 100f);
            IsDrifting = drifting;
            IsBoosting = boosting;
            IsGrounded = grounded;
            currentSteerInput = steerInput;
        }

        public void UpdatePresentationOnly(float deltaTime)
        {
            UpdateVisuals(deltaTime);
        }

        public void SetRaceControlsLocked(bool locked)
        {
            controlsLocked = locked;
            if (locked)
            {
                IsBoosting = false;
                IsDrifting = false;
                worldVelocity = Vector3.zero;
            }
        }

        public void SetRespawnPoint(Vector3 position, Quaternion rotation)
        {
            respawnPosition = position;
            respawnRotation = rotation;
        }

        public void RespawnAtLastCheckpoint()
        {
            worldVelocity = Vector3.zero;
            transform.SetPositionAndRotation(respawnPosition, respawnRotation);
            if (carRigidbody != null)
            {
                carRigidbody.position = respawnPosition;
                carRigidbody.rotation = respawnRotation;
            }
        }

        public void SetVisualRoot(Transform newVisualRoot)
        {
            if (newVisualRoot != null)
            {
                visualRoot = newVisualRoot;
            }
        }

        public void ApplyHandlingSettings(CarHandlingSettings settings, bool refillNitro = true)
        {
            if (settings == null)
            {
                return;
            }

            handling = settings;
            currentNitro = refillNitro ? settings.MaxNitro * 0.35f : Mathf.Clamp(currentNitro, 0f, settings.MaxNitro);
        }

        public BoxCollider EnsureRootBoxCollider()
        {
            rootCollider = GetComponent<BoxCollider>();
            if (rootCollider == null)
            {
                rootCollider = gameObject.AddComponent<BoxCollider>();
            }

            rootCollider.enabled = true;
            return rootCollider;
        }

        private Vector3 ResolveCollisions(Vector3 currentPosition, Quaternion nextRotation, Vector3 displacement)
        {
            EnsureRootBoxCollider();

            if (rootCollider == null)
            {
                return currentPosition + displacement;
            }

            float distance = displacement.magnitude;
            if (distance <= 0.0001f)
            {
                return currentPosition;
            }

            Vector3 direction = displacement / distance;
            Vector3 worldCenter = currentPosition + nextRotation * Vector3.Scale(rootCollider.center, transform.lossyScale);
            Vector3 halfExtents = Vector3.Max(
                Vector3.Scale(rootCollider.size * 0.5f, transform.lossyScale) - Vector3.one * collisionSkin,
                Vector3.one * 0.02f);

            bool previousEnabled = rootCollider.enabled;
            rootCollider.enabled = false;
            bool hitSomething = Physics.BoxCast(worldCenter, halfExtents, direction, out RaycastHit hit, nextRotation, distance + collisionSkin, collisionMask, QueryTriggerInteraction.Ignore);
            rootCollider.enabled = previousEnabled;

            if (hitSomething)
            {
                worldVelocity = Vector3.zero;
                float allowedDistance = Mathf.Max(0f, hit.distance - collisionSkin);
                return currentPosition + direction * allowedDistance;
            }

            return currentPosition + displacement;
        }

        private Vector3 SnapToGround(Vector3 targetPosition)
        {
            EnsureRootBoxCollider();

            if (rootCollider == null)
            {
                return targetPosition;
            }

            float halfHeight = Mathf.Abs(rootCollider.size.y * transform.lossyScale.y * 0.5f);
            float centerYOffset = rootCollider.center.y * transform.lossyScale.y;
            Vector3 rayOrigin = targetPosition + Vector3.up * groundSnapDistance;

            bool previousEnabled = rootCollider.enabled;
            rootCollider.enabled = false;
            bool hitGround = Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, groundSnapDistance * 2f + halfHeight, collisionMask, QueryTriggerInteraction.Ignore);
            rootCollider.enabled = previousEnabled;

            if (hitGround)
            {
                targetPosition.y = hit.point.y + halfHeight - centerYOffset + collisionSkin;
            }

            return targetPosition;
        }

        private void UpdateGroundedState()
        {
            Vector3 rayOrigin = transform.position + Vector3.up * 0.25f;
            IsGrounded = Physics.Raycast(rayOrigin, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore);
        }

        private void UpdateDriftState(float steerInput, float deltaTime)
        {
            float planarSpeed = new Vector3(worldVelocity.x, 0f, worldVelocity.z).magnitude;
            IsDrifting = IsGrounded && inputReader.DriftHeld && planarSpeed >= handling.MinimumDriftSpeed && Mathf.Abs(steerInput) > 0.15f;

            if (!IsDrifting)
            {
                return;
            }

            float slipAmount = Mathf.Abs(transform.InverseTransformDirection(worldVelocity).x);
            float gainFactor = Mathf.InverseLerp(0.5f, 6f, slipAmount) * Mathf.Clamp01(planarSpeed / handling.MaxForwardSpeed);
            currentNitro = Mathf.Min(handling.MaxNitro, currentNitro + handling.NitroGainPerSecond * gainFactor * deltaTime);
        }

        private void UpdateNitroState(float deltaTime)
        {
            IsBoosting = inputReader.NitroHeld && currentNitro > handling.MinimumNitroToBoost && Vector3.Dot(worldVelocity, transform.forward) >= 0f;
            if (!IsBoosting)
            {
                return;
            }

            currentNitro = Mathf.Max(0f, currentNitro - handling.NitroDrainPerSecond * deltaTime);
            if (currentNitro <= 0f)
            {
                IsBoosting = false;
            }
        }

        private void UpdateVisuals(float deltaTime)
        {
            if (visualRoot == null || visualRoot == transform)
            {
                return;
            }

            float leanTarget = IsDrifting ? -CurrentSteerInput * handling.VisualDriftLeanAngle : 0f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, leanTarget);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, handling.VisualLeanSmoothing * deltaTime);
        }

        private void ApplyCenterOfMass()
        {
            if (carRigidbody != null)
            {
                carRigidbody.centerOfMass = centerOfMassOffset;
            }
        }

        private void EnsureCameraTarget()
        {
            if (cameraTarget != null)
            {
                return;
            }

            Transform existing = transform.Find("CameraTarget");
            if (existing != null)
            {
                cameraTarget = existing;
                return;
            }

            GameObject target = new GameObject("CameraTarget");
            target.transform.SetParent(transform, false);
            target.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            cameraTarget = target.transform;
        }
    }
}
