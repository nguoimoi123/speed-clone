using System.Collections.Generic;
using System.IO;
using SpeedClone.Data;
using SpeedClone.Online;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SpeedClone.Vehicle
{
    public class CarEffectsController : MonoBehaviour
    {
        private static readonly Vector3 RearAnchorLeftPosition = new Vector3(-0.56f, 0.04f, -1.23f);
        private static readonly Vector3 RearAnchorRightPosition = new Vector3(0.56f, 0.04f, -1.23f);

        [SerializeField] private CarController carController;
        [SerializeField] private OnlineCarController onlineCarController;
        [SerializeField] private Transform visualRoot;

        private Transform driftLeftAnchor;
        private Transform driftRightAnchor;
        private Transform nitroLeftAnchor;
        private Transform nitroRightAnchor;
        private Transform nitroStreakLeftAnchor;
        private Transform nitroStreakRightAnchor;
        private Transform boostSpriteLeftAnchor;
        private Transform boostSpriteRightAnchor;
        private ParticleSystem driftLeft;
        private ParticleSystem driftRight;
        private ParticleSystem nitroLeft;
        private ParticleSystem nitroRight;
        private TrailRenderer driftTrailLeft;
        private TrailRenderer driftTrailRight;
        private TrailRenderer nitroStreakLeft;
        private TrailRenderer nitroStreakRight;
        private SpriteRenderer boostSpriteLeft;
        private SpriteRenderer boostSpriteRight;
        private Animator boostAnimatorLeft;
        private Animator boostAnimatorRight;
        private readonly List<Sprite> boostFrames = new List<Sprite>();
        private bool useBoostSpriteAnimation;
        private float boostAnimationFps = 18f;
        private float boostAnimationTime;
        private RuntimeAnimatorController boostAnimatorController;

        private void Awake()
        {
            if (carController == null)
            {
                carController = GetComponent<CarController>();
            }

            if (onlineCarController == null)
            {
                onlineCarController = GetComponent<OnlineCarController>();
            }

            EnsureAnchors();
            EnsureSystems();
        }

        private void LateUpdate()
        {
            if (carController == null)
            {
                if (onlineCarController == null)
                {
                    return;
                }
            }

            UpdateDriftEffects();
            UpdateNitroEffects();
        }

        public void SetVisualRoot(Transform newVisualRoot)
        {
            if (newVisualRoot != null)
            {
                visualRoot = newVisualRoot;
            }
        }

        public void ApplyCarProfile(CarCatalogEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            ApplyColors(entry.ResolvedDriftSmokeColor, entry.ResolvedNitroColor);
            useBoostSpriteAnimation = IsFirstCar(entry);
            if (useBoostSpriteAnimation)
            {
                LoadBoostAnimatorControllerIfNeeded();
                LoadBoostFramesIfNeeded();
                AssignBoostAnimatorController();
            }

            SetBoostSpriteActive(false);
        }

        public void ConfigureForLocalBounds(Bounds localBounds)
        {
            EnsureAnchors();
            float midY = Mathf.Lerp(localBounds.min.y, localBounds.max.y, 0.45f);
            float sideZ = Mathf.Lerp(localBounds.min.z, localBounds.max.z, 0.15f);
            float spriteY = Mathf.Lerp(localBounds.min.y, localBounds.max.y, 0.32f);
            float spriteZ = localBounds.min.z - 1.1f;
            float spriteX = 0.22f;

            driftLeftAnchor.localPosition = RearAnchorLeftPosition;
            driftRightAnchor.localPosition = RearAnchorRightPosition;
            nitroLeftAnchor.localPosition = RearAnchorLeftPosition;
            nitroRightAnchor.localPosition = RearAnchorRightPosition;
            nitroStreakLeftAnchor.localPosition = new Vector3(-0.66f, midY, sideZ);
            nitroStreakRightAnchor.localPosition = new Vector3(0.66f, midY, sideZ);
            boostSpriteLeftAnchor.localPosition = new Vector3(-spriteX, spriteY, spriteZ);
            boostSpriteRightAnchor.localPosition = new Vector3(spriteX, spriteY, spriteZ);

            if (driftTrailLeft != null)
            {
                driftTrailLeft.transform.localPosition = Vector3.zero;
            }

            if (driftTrailRight != null)
            {
                driftTrailRight.transform.localPosition = Vector3.zero;
            }

            if (nitroStreakLeft != null)
            {
                nitroStreakLeft.transform.localPosition = Vector3.zero;
            }

            if (nitroStreakRight != null)
            {
                nitroStreakRight.transform.localPosition = Vector3.zero;
            }

            if (boostSpriteLeft != null)
            {
                boostSpriteLeft.transform.localPosition = Vector3.zero;
                boostSpriteLeft.transform.localScale = Vector3.one * 0.3f;
            }

            if (boostSpriteRight != null)
            {
                boostSpriteRight.transform.localPosition = Vector3.zero;
                boostSpriteRight.transform.localScale = Vector3.one * 0.3f;
            }
        }

        private void UpdateDriftEffects()
        {
            bool shouldEmit = IsGrounded && IsDrifting && SpeedKph > 20f;
            SetEmission(driftLeft, shouldEmit ? 28f : 0f);
            SetEmission(driftRight, shouldEmit ? 28f : 0f);
            SetTrailActive(driftTrailLeft, shouldEmit);
            SetTrailActive(driftTrailRight, shouldEmit);
        }

        private void UpdateNitroEffects()
        {
            bool shouldEmit = IsBoosting;
            SetEmission(nitroLeft, shouldEmit ? 46f : 0f);
            SetEmission(nitroRight, shouldEmit ? 46f : 0f);
            SetTrailActive(nitroStreakLeft, shouldEmit);
            SetTrailActive(nitroStreakRight, shouldEmit);
            UpdateBoostSpriteAnimation(shouldEmit);
        }

        private bool IsDrifting => carController != null ? carController.IsDrifting : onlineCarController != null && onlineCarController.IsDrifting;
        private bool IsBoosting => carController != null ? carController.IsBoosting : onlineCarController != null && onlineCarController.IsBoosting;
        private bool IsGrounded => carController != null ? carController.IsGrounded : onlineCarController != null && onlineCarController.IsGrounded;
        private float SpeedKph => carController != null ? carController.SpeedKph : onlineCarController != null ? onlineCarController.SpeedKph : 0f;

        private void ApplyColors(Color driftColor, Color nitroColor)
        {
            SetParticleColor(driftLeft, driftColor);
            SetParticleColor(driftRight, driftColor);
            SetParticleColor(nitroLeft, nitroColor);
            SetParticleColor(nitroRight, nitroColor);
            SetTrailColor(driftTrailLeft, driftColor, 0.7f);
            SetTrailColor(driftTrailRight, driftColor, 0.7f);
            SetTrailColor(nitroStreakLeft, nitroColor, 0.95f);
            SetTrailColor(nitroStreakRight, nitroColor, 0.95f);
        }

        private void EnsureAnchors()
        {
            driftLeftAnchor = EnsureAnchor("DriftLeftAnchor");
            driftRightAnchor = EnsureAnchor("DriftRightAnchor");
            nitroLeftAnchor = EnsureAnchor("NitroLeftAnchor");
            nitroRightAnchor = EnsureAnchor("NitroRightAnchor");
            nitroStreakLeftAnchor = EnsureAnchor("NitroStreakLeftAnchor");
            nitroStreakRightAnchor = EnsureAnchor("NitroStreakRightAnchor");
            boostSpriteLeftAnchor = EnsureAnchor("BoostSpriteLeftAnchor");
            boostSpriteRightAnchor = EnsureAnchor("BoostSpriteRightAnchor");
        }

        private Transform EnsureAnchor(string anchorName)
        {
            Transform anchor = transform.Find(anchorName);
            if (anchor != null)
            {
                return anchor;
            }

            GameObject anchorObject = new GameObject(anchorName);
            anchorObject.transform.SetParent(transform, false);
            return anchorObject.transform;
        }

        private void EnsureSystems()
        {
            driftLeft = EnsureParticleSystem("DriftLeftFx", driftLeftAnchor, false);
            driftRight = EnsureParticleSystem("DriftRightFx", driftRightAnchor, false);
            nitroLeft = EnsureParticleSystem("NitroLeftFx", nitroLeftAnchor, true);
            nitroRight = EnsureParticleSystem("NitroRightFx", nitroRightAnchor, true);
            driftTrailLeft = EnsureTrailRenderer("DriftLeftTrail", driftLeftAnchor);
            driftTrailRight = EnsureTrailRenderer("DriftRightTrail", driftRightAnchor);
            nitroStreakLeft = EnsureTrailRenderer("NitroLeftStreak", nitroStreakLeftAnchor, 0.45f, 0.1f);
            nitroStreakRight = EnsureTrailRenderer("NitroRightStreak", nitroStreakRightAnchor, 0.45f, 0.1f);
            boostSpriteLeft = EnsureBoostSpriteRenderer("BoostSpriteLeft", boostSpriteLeftAnchor, false, out boostAnimatorLeft);
            boostSpriteRight = EnsureBoostSpriteRenderer("BoostSpriteRight", boostSpriteRightAnchor, true, out boostAnimatorRight);
        }

        private static ParticleSystem EnsureParticleSystem(string effectName, Transform anchor, bool isNitro)
        {
            Transform existing = anchor.Find(effectName);
            if (existing != null)
            {
                return existing.GetComponent<ParticleSystem>();
            }

            GameObject effectObject = new GameObject(effectName);
            effectObject.transform.SetParent(anchor, false);
            effectObject.transform.localPosition = Vector3.zero;
            effectObject.transform.localRotation = isNitro
                ? Quaternion.Euler(0f, 180f, 0f)
                : Quaternion.Euler(-90f, 0f, 0f);

            ParticleSystem particleSystem = effectObject.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = isNitro ? 0.16f : 0.6f;
            main.startSpeed = isNitro ? 2.2f : 0.8f;
            main.startSize = isNitro ? 0.34f : 0.52f;
            main.startColor = isNitro
                ? new Color(0.35f, 0.85f, 1f, 1f)
                : new Color(0.85f, 0.9f, 1f, 0.85f);
            main.maxParticles = isNitro ? 80 : 100;

            var emission = particleSystem.emission;
            emission.rateOverTime = 0f;

            var shape = particleSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = isNitro ? 12f : 18f;
            shape.radius = isNitro ? 0.04f : 0.1f;

            var colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(main.startColor.color, 0f),
                    new GradientColorKey(main.startColor.color, 0.45f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(main.startColor.color.a, 0f),
                    new GradientAlphaKey(isNitro ? 0.65f : 0.35f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = gradient;

            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return particleSystem;
        }

        private static void SetEmission(ParticleSystem particleSystem, float rate)
        {
            if (particleSystem == null)
            {
                return;
            }

            var emission = particleSystem.emission;
            emission.rateOverTime = rate;

            if (rate > 0f && !particleSystem.isPlaying)
            {
                particleSystem.Play();
            }
            else if (rate <= 0f && particleSystem.isPlaying)
            {
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private static void SetParticleColor(ParticleSystem particleSystem, Color color)
        {
            if (particleSystem == null)
            {
                return;
            }

            var main = particleSystem.main;
            main.startColor = color;
        }

        private static TrailRenderer EnsureTrailRenderer(string trailName, Transform anchor, float startWidth = 0.22f, float endWidth = 0.05f)
        {
            Transform existing = anchor.Find(trailName);
            if (existing != null)
            {
                return existing.GetComponent<TrailRenderer>();
            }

            GameObject trailObject = new GameObject(trailName);
            trailObject.transform.SetParent(anchor, false);
            trailObject.transform.localPosition = Vector3.zero;
            trailObject.transform.localRotation = Quaternion.identity;

            TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = startWidth;
            trail.endWidth = endWidth;
            trail.minVertexDistance = 0.08f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            trail.numCapVertices = 4;
            trail.emitting = false;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.1f, 0.1f, 0.1f, 0.95f), 0f),
                    new GradientColorKey(new Color(0.14f, 0.14f, 0.14f, 0.7f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;
            return trail;
        }

        private static void SetTrailActive(TrailRenderer trail, bool isActive)
        {
            if (trail == null)
            {
                return;
            }

            trail.emitting = isActive;
            if (!isActive)
            {
                trail.Clear();
            }
        }

        private static void SetTrailColor(TrailRenderer trail, Color color, float alpha)
        {
            if (trail == null)
            {
                return;
            }

            Color solid = new Color(color.r, color.g, color.b, alpha);
            Color faded = new Color(color.r, color.g, color.b, 0f);
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(solid, 0f),
                    new GradientColorKey(solid, 0.45f),
                    new GradientColorKey(faded, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(alpha, 0f),
                    new GradientAlphaKey(alpha * 0.5f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;
        }

        private void UpdateBoostSpriteAnimation(bool isBoosting)
        {
            if (!useBoostSpriteAnimation || boostFrames.Count == 0)
            {
                SetBoostSpriteActive(false);
                return;
            }

            bool useAnimatorClip = boostAnimatorController != null
                && boostAnimatorLeft != null
                && boostAnimatorRight != null;

            if (!isBoosting)
            {
                boostAnimationTime = 0f;
                SetBoostSpriteActive(false);
                if (useAnimatorClip)
                {
                    boostAnimatorLeft.Play(0, 0, 0f);
                    boostAnimatorRight.Play(0, 0, 0f);
                    boostAnimatorLeft.speed = 0f;
                    boostAnimatorRight.speed = 0f;
                }
                return;
            }

            if (useAnimatorClip)
            {
                boostAnimatorLeft.speed = 1f;
                boostAnimatorRight.speed = 1f;
                SetBoostSpriteActive(true);
                return;
            }

            boostAnimationTime += Time.deltaTime * boostAnimationFps;
            int frameIndex = Mathf.Abs(Mathf.FloorToInt(boostAnimationTime)) % boostFrames.Count;
            Sprite currentFrame = boostFrames[frameIndex];

            if (boostSpriteLeft != null)
            {
                boostSpriteLeft.sprite = currentFrame;
            }

            if (boostSpriteRight != null)
            {
                boostSpriteRight.sprite = currentFrame;
            }

            SetBoostSpriteActive(true);
        }

        private void SetBoostSpriteActive(bool isActive)
        {
            if (boostSpriteLeft != null)
            {
                boostSpriteLeft.enabled = isActive;
            }

            if (boostSpriteRight != null)
            {
                boostSpriteRight.enabled = isActive;
            }
        }

        private static SpriteRenderer EnsureBoostSpriteRenderer(string objectName, Transform anchor, bool flipX, out Animator animator)
        {
            Transform existing = anchor.Find(objectName);
            if (existing != null)
            {
                animator = existing.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = existing.gameObject.AddComponent<Animator>();
                }

                return existing.GetComponent<SpriteRenderer>();
            }

            GameObject spriteObject = new GameObject(objectName);
            spriteObject.transform.SetParent(anchor, false);
            spriteObject.transform.localPosition = Vector3.zero;
            spriteObject.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
            animator = spriteObject.AddComponent<Animator>();
            renderer.enabled = false;
            renderer.flipX = flipX;
            renderer.sortingOrder = 12;
            return renderer;
        }

        private void LoadBoostFramesIfNeeded()
        {
            if (boostFrames.Count > 0)
            {
                return;
            }

#if UNITY_EDITOR
            string[] framePaths =
            {
                "Assets/Modals/boot/animaiton/1.png",
                "Assets/Modals/boot/animaiton/2.png",
                "Assets/Modals/boot/animaiton/3.png",
                "Assets/Modals/boot/animaiton/4.png"
            };

            foreach (string path in framePaths)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                {
                    boostFrames.Add(sprite);
                }
            }
#endif
        }

        private void LoadBoostAnimatorControllerIfNeeded()
        {
            if (boostAnimatorController != null)
            {
                return;
            }

            boostAnimatorController = Resources.Load<RuntimeAnimatorController>("Boost/Car1BoostNitro");
        }

        private void AssignBoostAnimatorController()
        {
            if (boostAnimatorController == null)
            {
                return;
            }

            if (boostAnimatorLeft != null)
            {
                boostAnimatorLeft.runtimeAnimatorController = boostAnimatorController;
                boostAnimatorLeft.speed = 0f;
            }

            if (boostAnimatorRight != null)
            {
                boostAnimatorRight.runtimeAnimatorController = boostAnimatorController;
                boostAnimatorRight.speed = 0f;
            }
        }

        private static bool IsFirstCar(CarCatalogEntry entry)
        {
            string sourcePath = entry.SourceAssetPath ?? string.Empty;
            string folderName = Path.GetFileName(Path.GetDirectoryName(sourcePath) ?? string.Empty);
            if (folderName == "1")
            {
                return true;
            }

            return (entry.DisplayName ?? string.Empty).IndexOf("1", System.StringComparison.Ordinal) >= 0;
        }
    }
}
