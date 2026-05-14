using SpeedClone.Input;
using SpeedClone.Data;
using UnityEngine;

using SpeedClone.Race;

namespace SpeedClone.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour, IRaceParticipant
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CarHandlingSettings handling = new CarHandlingSettings();

        [Header("Movement")]
        [SerializeField] private float maxForwardSpeed = 32f;
        [SerializeField] private float maxReverseSpeed = 10f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float reverseAcceleration = 10f;
        [SerializeField] private float brakeForce = 24f;
        [SerializeField] private float steerAngleAtLowSpeed = 110f;
        [SerializeField] private float steerAngleAtHighSpeed = 48f;

        [Header("Grip")]
        [SerializeField] private float normalLateralGrip = 4.5f;
        [SerializeField] private float driftLateralGrip = 1.8f;
        [SerializeField] private float driftSteerMultiplier = 1.2f;
        [SerializeField] private float minimumDriftSpeed = 8f;

        [Header("Nitro")]
        [SerializeField] private float maxNitro = 100f;
        [SerializeField] private float nitroGainPerSecond = 18f;
        [SerializeField] private float nitroDrainPerSecond = 30f;
        [SerializeField] private float minimumNitroToBoost = 5f;
        [SerializeField] private float nitroAccelerationBonus = 10f;
        [SerializeField] private float nitroTopSpeedBonus = 8f;

        [Header("Visuals")]
        [SerializeField] private float visualDriftLeanAngle = 12f;
        [SerializeField] private float visualLeanSmoothing = 8f;

        [Header("Setup")]
        [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.6f, 0f);

        private Rigidbody carRigidbody;
        private float currentNitro;
        private float lastGroundedTime;
        private Vector3 respawnPosition;
        private Quaternion respawnRotation;
        private bool controlsLocked = true;

        public Transform CameraTarget => cameraTarget;
        public Transform VisualRoot => visualRoot;
        public Transform ParticipantTransform => transform;
        public string ParticipantName => "Player";
        public bool IsPlayer => true;
        public float SpeedKph => carRigidbody == null ? 0f : carRigidbody.linearVelocity.magnitude * 3.6f;
        public float NormalizedSpeed => carRigidbody == null || maxForwardSpeed <= 0f
            ? 0f
            : Mathf.Clamp01(carRigidbody.linearVelocity.magnitude / (maxForwardSpeed + nitroTopSpeedBonus));
        public float NitroNormalized => maxNitro <= 0f ? 0f : currentNitro / maxNitro;
        public float NitroAmount => currentNitro;
        public float CurrentSteerInput => inputReader == null ? 0f : inputReader.Steering;
        public bool IsDrifting { get; private set; }
        public bool IsBoosting { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool ControlsLocked => controlsLocked;
        public CarHandlingSettings Handling => handling;

        private void Reset()
        {
            inputReader = GetComponent<PlayerInputReader>();
            carRigidbody = GetComponent<Rigidbody>();
            carRigidbody.mass = 1200f;
            carRigidbody.linearDamping = 0.05f;
            carRigidbody.angularDamping = 2f;
            carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            carRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            visualRoot = transform;
            EnsureColliderFromRenderers();
            EnsureCameraTarget();
        }

        private void Awake()
        {
            carRigidbody = GetComponent<Rigidbody>();
            currentNitro = maxNitro * 0.35f;

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (visualRoot == null)
            {
                visualRoot = transform.Find("SelectedCarVisualRoot");
                if (visualRoot == null)
                {
                    visualRoot = transform.Find("PlayerCarVisual");
                }

                if (visualRoot == null)
                {
                    visualRoot = transform;
                }
            }

            EnsureCameraTarget();
            ApplyCenterOfMass();
            ApplyHandlingSettings(handling, false);
            SetRespawnPoint(transform.position, transform.rotation);
        }

        private void Update()
        {
            if (controlsLocked || inputReader == null)
            {
                return;
            }

            if (inputReader.RespawnPressed)
            {
                RespawnAtLastCheckpoint();
            }
        }

        private void FixedUpdate()
        {
            if (inputReader == null)
            {
                return;
            }

            float steerInput = inputReader.Steering;
            float throttleInput = inputReader.Throttle;
            bool brakeHeld = inputReader.BrakeHeld;

            if (controlsLocked)
            {
                steerInput = 0f;
                throttleInput = 0f;
                brakeHeld = false;
                IsBoosting = false;
                IsDrifting = false;
            }

            UpdateGroundedState();
            UpdateDriftState(steerInput);
            UpdateNitroState();
            ApplyMotorForce(throttleInput, brakeHeld);
            ApplySteering(steerInput);
            ApplyLateralGrip();
            StabilizeUpright();
            UpdateVisuals();
        }

        private void ApplyMotorForce(float throttleInput, bool brakeHeld)
        {
            Vector3 localVelocity = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float forwardSpeed = localVelocity.z;
            float maxSpeed = maxForwardSpeed + (IsBoosting ? nitroTopSpeedBonus : 0f);
            float accel = acceleration + (IsBoosting ? nitroAccelerationBonus : 0f);

            if (throttleInput > 0.01f && forwardSpeed < maxSpeed)
            {
                carRigidbody.AddForce(transform.forward * throttleInput * accel, ForceMode.Acceleration);
            }

            if (brakeHeld)
            {
                if (forwardSpeed > 0.5f)
                {
                    carRigidbody.AddForce(-transform.forward * brakeForce, ForceMode.Acceleration);
                }
                else if (forwardSpeed > -maxReverseSpeed)
                {
                    carRigidbody.AddForce(-transform.forward * reverseAcceleration, ForceMode.Acceleration);
                }
            }
        }

        private void ApplySteering(float steerInput)
        {
            if (Mathf.Abs(steerInput) < 0.001f)
            {
                return;
            }

            float speedFactor = Mathf.Clamp01(carRigidbody.linearVelocity.magnitude / maxForwardSpeed);
            float steerAngle = Mathf.Lerp(steerAngleAtLowSpeed, steerAngleAtHighSpeed, speedFactor);

            if (IsDrifting)
            {
                steerAngle *= driftSteerMultiplier;
            }

            float deltaYaw = steerInput * steerAngle * Time.fixedDeltaTime;
            Quaternion targetRotation = Quaternion.Euler(0f, carRigidbody.rotation.eulerAngles.y + deltaYaw, 0f);
            carRigidbody.MoveRotation(targetRotation);
        }

        private void ApplyLateralGrip()
        {
            Vector3 localVelocity = transform.InverseTransformDirection(carRigidbody.linearVelocity);
            float targetGrip = IsDrifting ? driftLateralGrip : normalLateralGrip;
            localVelocity.x = Mathf.Lerp(localVelocity.x, 0f, targetGrip * Time.fixedDeltaTime);
            carRigidbody.linearVelocity = transform.TransformDirection(localVelocity);
        }

        private void UpdateDriftState(float steerInput)
        {
            float planarSpeed = new Vector3(carRigidbody.linearVelocity.x, 0f, carRigidbody.linearVelocity.z).magnitude;
            IsDrifting = IsGrounded && inputReader.DriftHeld && planarSpeed >= minimumDriftSpeed && Mathf.Abs(steerInput) > 0.15f;

            if (!IsDrifting)
            {
                return;
            }

            float slipAmount = Mathf.Abs(transform.InverseTransformDirection(carRigidbody.linearVelocity).x);
            float gainFactor = Mathf.InverseLerp(0.5f, 6f, slipAmount) * Mathf.Clamp01(planarSpeed / maxForwardSpeed);
            currentNitro = Mathf.Min(maxNitro, currentNitro + nitroGainPerSecond * gainFactor * Time.fixedDeltaTime);
        }

        private void UpdateNitroState()
        {
            IsBoosting = inputReader.NitroHeld && currentNitro > minimumNitroToBoost && carRigidbody.linearVelocity.z >= 0f;

            if (!IsBoosting)
            {
                return;
            }

            currentNitro = Mathf.Max(0f, currentNitro - nitroDrainPerSecond * Time.fixedDeltaTime);
            if (currentNitro <= 0f)
            {
                IsBoosting = false;
            }
        }

        private void UpdateGroundedState()
        {
            Vector3 rayOrigin = transform.position + Vector3.up * 0.25f;
            IsGrounded = Physics.Raycast(rayOrigin, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore);

            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
            }
        }

        private void StabilizeUpright()
        {
            Vector3 currentEuler = carRigidbody.rotation.eulerAngles;
            Quaternion flatRotation = Quaternion.Euler(0f, currentEuler.y, 0f);
            carRigidbody.MoveRotation(Quaternion.Slerp(carRigidbody.rotation, flatRotation, 4f * Time.fixedDeltaTime));
        }

        private void UpdateVisuals()
        {
            if (visualRoot == null || visualRoot == transform)
            {
                return;
            }

            float leanTarget = 0f;
            if (IsDrifting)
            {
                leanTarget = -CurrentSteerInput * visualDriftLeanAngle;
            }

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, leanTarget);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, visualLeanSmoothing * Time.fixedDeltaTime);
        }

        private void ApplyCenterOfMass()
        {
            carRigidbody.centerOfMass = centerOfMassOffset;
        }

        public void SetControlsLocked(bool locked)
        {
            controlsLocked = locked;
            if (!locked)
            {
                return;
            }

            IsBoosting = false;
            IsDrifting = false;
        }

        public void SetRaceControlsLocked(bool locked)
        {
            SetControlsLocked(locked);
        }

        public void SetRespawnPoint(Vector3 position, Quaternion rotation)
        {
            respawnPosition = position;
            respawnRotation = rotation;
        }

        public void RespawnAtLastCheckpoint()
        {
            carRigidbody.linearVelocity = Vector3.zero;
            carRigidbody.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(respawnPosition, respawnRotation);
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
            maxForwardSpeed = settings.MaxForwardSpeed;
            maxReverseSpeed = settings.MaxReverseSpeed;
            acceleration = settings.Acceleration;
            reverseAcceleration = settings.ReverseAcceleration;
            brakeForce = settings.BrakeForce;
            steerAngleAtLowSpeed = settings.SteerAngleAtLowSpeed;
            steerAngleAtHighSpeed = settings.SteerAngleAtHighSpeed;
            normalLateralGrip = settings.NormalLateralGrip;
            driftLateralGrip = settings.DriftLateralGrip;
            driftSteerMultiplier = settings.DriftSteerMultiplier;
            minimumDriftSpeed = settings.MinimumDriftSpeed;
            maxNitro = settings.MaxNitro;
            nitroGainPerSecond = settings.NitroGainPerSecond;
            nitroDrainPerSecond = settings.NitroDrainPerSecond;
            minimumNitroToBoost = settings.MinimumNitroToBoost;
            nitroAccelerationBonus = settings.NitroAccelerationBonus;
            nitroTopSpeedBonus = settings.NitroTopSpeedBonus;
            visualDriftLeanAngle = settings.VisualDriftLeanAngle;
            visualLeanSmoothing = settings.VisualLeanSmoothing;

            if (refillNitro)
            {
                currentNitro = maxNitro * 0.35f;
            }
            else
            {
                currentNitro = Mathf.Clamp(currentNitro, 0f, maxNitro);
            }
        }

        public BoxCollider EnsureRootBoxCollider()
        {
            BoxCollider rootCollider = GetComponent<BoxCollider>();
            if (rootCollider == null)
            {
                rootCollider = gameObject.AddComponent<BoxCollider>();
            }

            rootCollider.enabled = true;
            return rootCollider;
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
