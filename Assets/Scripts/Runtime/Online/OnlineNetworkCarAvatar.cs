using Fusion;
using SpeedClone.Cameras;
using SpeedClone.Input;
using SpeedClone.UI;
using SpeedClone.Vehicle;
using UnityEngine;

namespace SpeedClone.Online
{
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(OnlineCarController))]
    [RequireComponent(typeof(SelectedCarVisualApplier))]
    public class OnlineNetworkCarAvatar : NetworkBehaviour
    {
        private const float RemotePositionSmooth = 14f;
        private const float RemoteRotationSmooth = 18f;
        private const float RemotePredictionLead = 0.045f;
        private const float RemoteSnapDistance = 6f;
        private const float FollowAnchorSmoothTime = 0.045f;
        private const float FollowAnchorRotateSpeed = 16f;

        [Networked] public NetworkString<_32> CarId { get; set; }
        [Networked] public NetworkString<_16> DriverName { get; set; }
        [Networked] public Vector3 StatePosition { get; set; }
        [Networked] public Vector3 StateVelocity { get; set; }
        [Networked] public float StateYaw { get; set; }
        [Networked] public float StateNitroAmount { get; set; }
        [Networked] public float StateSteerInput { get; set; }
        [Networked] public NetworkBool StateDrifting { get; set; }
        [Networked] public NetworkBool StateBoosting { get; set; }
        [Networked] public NetworkBool StateGrounded { get; set; }

        private OnlineCarController onlineCarController;
        private PlayerInputReader inputReader;
        private SelectedCarVisualApplier visualApplier;
        private Rigidbody carRigidbody;
        private string pendingCarId;
        private string pendingDriverName;
        private string appliedCarId;
        private bool localPresentationBound;
        private Transform localFollowAnchor;
        private Vector3 followAnchorVelocity;

        private void Awake()
        {
            onlineCarController = GetComponent<OnlineCarController>();
            inputReader = GetComponent<PlayerInputReader>();
            visualApplier = GetComponent<SelectedCarVisualApplier>();
            carRigidbody = GetComponent<Rigidbody>();
        }

        public void SetInitialConfiguration(string selectedCarId, string playerName)
        {
            pendingCarId = string.IsNullOrWhiteSpace(selectedCarId) ? string.Empty : selectedCarId.Trim();
            pendingDriverName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
        }

        public override void Spawned()
        {
            ApplyAuthorityConfiguration();
            ApplyVisualSelection(forceApply: true);
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object || !Object.HasInputAuthority || onlineCarController == null)
            {
                return;
            }

            onlineCarController.SimulateNetworkTick(Runner.DeltaTime);
            PublishReplicatedState();
        }

        public override void Render()
        {
            ApplyAuthorityConfiguration();
            ApplyVisualSelection(forceApply: false);

            if (!Object)
            {
                return;
            }

            if (Object.HasInputAuthority)
            {
                BindLocalPresentation();
                return;
            }

            ApplyRemoteStateToRoot();
        }

        private void LateUpdate()
        {
            if (!Object || !Object.HasInputAuthority || localFollowAnchor == null || onlineCarController == null || onlineCarController.CameraTarget == null)
            {
                return;
            }

            Transform source = onlineCarController.CameraTarget;
            localFollowAnchor.position = Vector3.SmoothDamp(
                localFollowAnchor.position,
                source.position,
                ref followAnchorVelocity,
                FollowAnchorSmoothTime);

            localFollowAnchor.rotation = Quaternion.Slerp(
                localFollowAnchor.rotation,
                source.rotation,
                FollowAnchorRotateSpeed * Time.deltaTime);
        }

        public void BindLocalPresentation()
        {
            if (localPresentationBound || !Object || !Object.HasInputAuthority || onlineCarController == null)
            {
                return;
            }

            EnsureLocalFollowAnchor();

            FollowCameraController followCamera = Camera.main != null ? Camera.main.GetComponent<FollowCameraController>() : null;
            if (followCamera != null)
            {
                followCamera.SetTargetCar(onlineCarController);
                followCamera.SetFollowTargetOverride(localFollowAnchor);
            }

            DrivingHud drivingHud = FindAnyObjectByType<DrivingHud>();
            if (drivingHud != null)
            {
                drivingHud.SetTargetCar(onlineCarController);
                drivingHud.SetRaceManager(null);
            }

            localPresentationBound = true;
        }

        private void PublishReplicatedState()
        {
            StatePosition = transform.position;
            StateVelocity = onlineCarController.WorldVelocity;
            StateYaw = transform.eulerAngles.y;
            StateNitroAmount = onlineCarController.NitroAmount;
            StateSteerInput = onlineCarController.CurrentSteerInput;
            StateDrifting = onlineCarController.IsDrifting;
            StateBoosting = onlineCarController.IsBoosting;
            StateGrounded = onlineCarController.IsGrounded;
        }

        private void ApplyRemoteStateToRoot()
        {
            Vector3 desiredPosition = StatePosition + StateVelocity * RemotePredictionLead;
            Quaternion desiredRotation = Quaternion.Euler(0f, StateYaw, 0f);

            if (Vector3.Distance(transform.position, desiredPosition) > RemoteSnapDistance)
            {
                transform.SetPositionAndRotation(desiredPosition, desiredRotation);
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desiredPosition, RemotePositionSmooth * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, RemoteRotationSmooth * Time.deltaTime);
            }

            if (onlineCarController != null)
            {
                onlineCarController.ApplyReplicatedTelemetry(
                    StateVelocity,
                    StateNitroAmount,
                    StateDrifting,
                    StateBoosting,
                    StateGrounded,
                    StateSteerInput);
                onlineCarController.UpdatePresentationOnly(Time.deltaTime);
            }
        }

        private void ApplyAuthorityConfiguration()
        {
            bool ownsInput = Object != null && Object.HasInputAuthority;

            if (inputReader != null)
            {
                inputReader.enabled = ownsInput;
            }

            if (onlineCarController != null)
            {
                onlineCarController.SetRaceControlsLocked(!ownsInput);
                if (ownsInput)
                {
                    onlineCarController.SetRespawnPoint(transform.position, transform.rotation);
                }
            }

            if (carRigidbody != null)
            {
                carRigidbody.isKinematic = true;
                carRigidbody.interpolation = RigidbodyInterpolation.None;
                carRigidbody.useGravity = false;
                carRigidbody.linearVelocity = Vector3.zero;
                carRigidbody.angularVelocity = Vector3.zero;
            }
        }

        private void ApplyVisualSelection(bool forceApply)
        {
            if (HasStateAuthority)
            {
                if (!string.IsNullOrWhiteSpace(pendingCarId) && CarId.Value != pendingCarId)
                {
                    CarId = pendingCarId;
                }

                if (!string.IsNullOrWhiteSpace(pendingDriverName) && DriverName.Value != pendingDriverName)
                {
                    DriverName = pendingDriverName;
                }
            }

            string resolvedCarId = CarId.Value;
            if (string.IsNullOrWhiteSpace(resolvedCarId))
            {
                resolvedCarId = pendingCarId;
            }

            if (!forceApply && string.Equals(appliedCarId, resolvedCarId))
            {
                return;
            }

            if (visualApplier != null)
            {
                visualApplier.ApplySelection(resolvedCarId);
            }

            appliedCarId = resolvedCarId;
        }

        private void EnsureLocalFollowAnchor()
        {
            if (localFollowAnchor != null || onlineCarController == null || onlineCarController.CameraTarget == null)
            {
                return;
            }

            GameObject anchorObject = new GameObject($"{name}_LocalFollowAnchor");
            localFollowAnchor = anchorObject.transform;
            localFollowAnchor.position = onlineCarController.CameraTarget.position;
            localFollowAnchor.rotation = onlineCarController.CameraTarget.rotation;
        }
    }
}
