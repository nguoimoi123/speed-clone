using SpeedClone.Vehicle;
using SpeedClone.Online;
using UnityEngine;

namespace SpeedClone.Cameras
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class FollowCameraController : MonoBehaviour
    {
        private const string CameraShakePrefKey = "SpeedClone.CameraShakeEnabled";

        [SerializeField] private CarController targetCar;
        [SerializeField] private OnlineCarController onlineTargetCar;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 0.9f, -2.3f);
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.4f, 2.55f);
        [SerializeField] private float followSmoothTime = 0.14f;
        [SerializeField] private float rotationSmoothSpeed = 9f;
        [SerializeField] private float collisionProbeRadius = 0.35f;
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float normalFov = 74f;
        [SerializeField] private float boostFov = 84f;
        [SerializeField] private float fovLerpSpeed = 4f;
        [SerializeField] private float driftYawOffset = 6f;
        [SerializeField] private float boostShakePositionAmplitude = 0.08f;
        [SerializeField] private float boostShakeRotationAmplitude = 1.2f;
        [SerializeField] private float boostShakeFrequency = 20f;

        private UnityEngine.Camera attachedCamera;
        private Vector3 currentVelocity;
        private Transform followTargetOverride;

        private void Awake()
        {
            attachedCamera = GetComponent<UnityEngine.Camera>();
            TryResolveTargetCar();
        }

        private void LateUpdate()
        {
            TryResolveTargetCar();

            Transform target = followTargetOverride != null ? followTargetOverride : ActiveCameraTarget;
            if (ActiveControllerMissing || target == null)
            {
                return;
            }

            float yawOffset = IsDrifting ? CurrentSteerInput * driftYawOffset : 0f;
            Quaternion desiredRotation = Quaternion.Euler(0f, target.eulerAngles.y + yawOffset, 0f);

            Vector3 desiredPosition = target.position + desiredRotation * followOffset;
            Vector3 resolvedPosition = ResolveCollision(target.position, desiredPosition);
            Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, resolvedPosition, ref currentVelocity, followSmoothTime);

            Vector3 lookPoint = target.position + desiredRotation * lookAtOffset;
            Quaternion lookRotation = Quaternion.LookRotation((lookPoint - transform.position).normalized, Vector3.up);
            Quaternion smoothedRotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSmoothSpeed * Time.deltaTime);

            ApplyBoostShake(ref smoothedPosition, ref smoothedRotation);

            transform.position = smoothedPosition;
            transform.rotation = smoothedRotation;

            float boostFactor = IsBoosting ? 1f : NormalizedSpeed;
            float desiredFov = Mathf.Lerp(normalFov, boostFov, boostFactor);
            attachedCamera.fieldOfView = Mathf.Lerp(attachedCamera.fieldOfView, desiredFov, fovLerpSpeed * Time.deltaTime);
        }

        private void TryResolveTargetCar()
        {
            if (targetCar != null)
            {
                return;
            }

            targetCar = FindAnyObjectByType<CarController>();
            if (targetCar == null)
            {
                onlineTargetCar = FindAnyObjectByType<OnlineCarController>();
            }
        }

        public void SetTargetCar(CarController car)
        {
            targetCar = car;
            onlineTargetCar = null;
            currentVelocity = Vector3.zero;
        }

        public void SetTargetCar(OnlineCarController car)
        {
            onlineTargetCar = car;
            targetCar = null;
            currentVelocity = Vector3.zero;
        }

        public void SetFollowTargetOverride(Transform overrideTarget)
        {
            followTargetOverride = overrideTarget;
            currentVelocity = Vector3.zero;
        }

        private Vector3 ResolveCollision(Vector3 origin, Vector3 desiredPosition)
        {
            Vector3 direction = desiredPosition - origin;
            float distance = direction.magnitude;
            if (distance <= 0.001f)
            {
                return desiredPosition;
            }

            direction /= distance;

            if (Physics.SphereCast(origin, collisionProbeRadius, direction, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point - direction * collisionProbeRadius;
            }

            return desiredPosition;
        }

        private void ApplyBoostShake(ref Vector3 cameraPosition, ref Quaternion cameraRotation)
        {
            if (ActiveControllerMissing || !IsBoosting || PlayerPrefs.GetInt(CameraShakePrefKey, 1) == 0)
            {
                return;
            }

            float time = Time.time * boostShakeFrequency;
            float noiseA = Mathf.PerlinNoise(time, 0.17f) - 0.5f;
            float noiseB = Mathf.PerlinNoise(0.37f, time) - 0.5f;
            float noiseC = Mathf.PerlinNoise(time, 0.73f) - 0.5f;

            Vector3 positionalOffset = new Vector3(noiseA, noiseB * 0.6f, noiseC) * (boostShakePositionAmplitude * 2f);
            cameraPosition += cameraRotation * positionalOffset;

            Vector3 angularOffset = new Vector3(noiseB, noiseA * 0.5f, noiseC) * (boostShakeRotationAmplitude * 2f);
            cameraRotation *= Quaternion.Euler(angularOffset);
        }

        private bool ActiveControllerMissing => targetCar == null && onlineTargetCar == null;
        private Transform ActiveCameraTarget => targetCar != null ? targetCar.CameraTarget : onlineTargetCar != null ? onlineTargetCar.CameraTarget : null;
        private bool IsDrifting => targetCar != null ? targetCar.IsDrifting : onlineTargetCar != null && onlineTargetCar.IsDrifting;
        private bool IsBoosting => targetCar != null ? targetCar.IsBoosting : onlineTargetCar != null && onlineTargetCar.IsBoosting;
        private float CurrentSteerInput => targetCar != null ? targetCar.CurrentSteerInput : onlineTargetCar != null ? onlineTargetCar.CurrentSteerInput : 0f;
        private float NormalizedSpeed => targetCar != null ? targetCar.NormalizedSpeed : onlineTargetCar != null ? onlineTargetCar.NormalizedSpeed : 0f;
    }
}
