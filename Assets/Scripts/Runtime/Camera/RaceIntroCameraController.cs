using System.Collections;
using SpeedClone.Vehicle;
using UnityEngine;

namespace SpeedClone.Cameras
{
    [RequireComponent(typeof(Camera))]
    public class RaceIntroCameraController : MonoBehaviour
    {
        [Header("Auto Play")]
        [SerializeField] private bool playOnStart;
        [SerializeField] private CarController previewTargetCar;

        [Header("Lens")]
        [SerializeField] private float introDuration = 3f;
        [SerializeField] private float introFov = 58f;
        [SerializeField] private float finishDuration = 2.2f;
        [SerializeField] private float finishFov = 64f;

        [Header("Shot Offsets")]
        [SerializeField] private Vector3 shotAOffset = new Vector3(-3.2f, 0.14f, 2.8f);
        [SerializeField] private Vector3 shotBOffset = new Vector3(2.2f, 0.12f, 1.6f);
        [SerializeField] private Vector3 shotCOffset = new Vector3(1.15f, 0.16f, -2.5f);
        [SerializeField] private Vector3 shotDOffset = new Vector3(0f, 0.16f, -3.85f);

        [Header("Scene Overrides")]
        [SerializeField] private bool useSceneShotOverrides;
        [SerializeField] private Transform introAnchorOverride;
        [SerializeField] private Transform shotAOverride;
        [SerializeField] private Transform shotBOverride;
        [SerializeField] private Transform shotCOverride;
        [SerializeField] private Transform shotDOverride;
        [SerializeField] private bool rotateShotsWithCar = false;

        [Header("Look")]
        [SerializeField] private float lookHeight = 0.08f;
        [SerializeField] private float lookRotationLerp = 10f;

        [Header("Finish Flyby")]
        [SerializeField] private Vector3 finishStartOffset = new Vector3(-3.6f, 0.22f, -4.4f);
        [SerializeField] private Vector3 finishEndOffset = new Vector3(3.8f, 0.2f, 3.4f);

        private Camera attachedCamera;
        private FollowCameraController followCameraController;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            attachedCamera = GetComponent<Camera>();
            followCameraController = GetComponent<FollowCameraController>();
        }

        private void Start()
        {
            if (!playOnStart)
            {
                return;
            }

            CarController target = previewTargetCar != null ? previewTargetCar : FindAnyObjectByType<CarController>();
            if (target != null)
            {
                StartCoroutine(PlayIntro(target));
            }
        }

        public IEnumerator PlayIntro(CarController targetCar)
        {
            if (targetCar == null)
            {
                yield break;
            }

            IsPlaying = true;

            if (followCameraController != null)
            {
                followCameraController.enabled = false;
            }

            float originalFov = attachedCamera.fieldOfView;
            attachedCamera.fieldOfView = introFov;

            Transform target = targetCar.transform;
            Vector3 anchor = introAnchorOverride != null ? introAnchorOverride.position : target.position;
            Quaternion baseRotation = rotateShotsWithCar
                ? Quaternion.Euler(0f, target.eulerAngles.y, 0f)
                : Quaternion.identity;

            Vector3 shotA = ResolveShotPosition(anchor, baseRotation, shotAOffset, shotAOverride);
            Vector3 shotB = ResolveShotPosition(anchor, baseRotation, shotBOffset, shotBOverride);
            Vector3 shotC = ResolveShotPosition(anchor, baseRotation, shotCOffset, shotCOverride);
            Vector3 shotD = ResolveShotPosition(anchor, baseRotation, shotDOffset, shotDOverride);

            float segmentDuration = Mathf.Max(0.01f, introDuration / 3f);

            yield return MoveShot(shotA, shotB, anchor, segmentDuration);
            yield return MoveShot(shotB, shotC, anchor, segmentDuration);
            yield return MoveShot(shotC, shotD, anchor, segmentDuration);

            attachedCamera.fieldOfView = originalFov;

            if (followCameraController != null)
            {
                followCameraController.enabled = true;
            }

            IsPlaying = false;
        }

        public IEnumerator PlayFinishFlyby(CarController targetCar, Transform finishLine)
        {
            if (targetCar == null && finishLine == null)
            {
                yield break;
            }

            IsPlaying = true;

            if (followCameraController != null)
            {
                followCameraController.enabled = false;
            }

            float originalFov = attachedCamera.fieldOfView;
            attachedCamera.fieldOfView = finishFov;

            Vector3 anchor = finishLine != null ? finishLine.position : targetCar.transform.position;
            Quaternion basis = finishLine != null
                ? Quaternion.Euler(0f, finishLine.eulerAngles.y, 0f)
                : Quaternion.Euler(0f, targetCar.transform.eulerAngles.y, 0f);

            Vector3 start = anchor + basis * finishStartOffset;
            Vector3 end = anchor + basis * finishEndOffset;
            Vector3 lookAnchor = targetCar != null ? targetCar.transform.position : anchor;

            yield return MoveShot(start, end, lookAnchor, finishDuration);

            attachedCamera.fieldOfView = originalFov;
            IsPlaying = false;
        }

        private Vector3 ResolveShotPosition(Vector3 anchor, Quaternion baseRotation, Vector3 defaultOffset, Transform sceneOverride)
        {
            if (useSceneShotOverrides && sceneOverride != null)
            {
                return sceneOverride.position;
            }

            return anchor + baseRotation * defaultOffset;
        }

        private IEnumerator MoveShot(Vector3 from, Vector3 to, Vector3 lookAnchor, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, t);

                transform.position = Vector3.Lerp(from, to, eased);
                Vector3 dynamicLookAnchor = lookAnchor;
                Vector3 lookPoint = dynamicLookAnchor + Vector3.up * lookHeight;
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation((lookPoint - transform.position).normalized, Vector3.up),
                    lookRotationLerp * Time.deltaTime);

                yield return null;
            }
        }
    }
}
