using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedClone.Vehicle
{
    public static class ImportedCarCleanupUtility
    {
        public static readonly Vector3 StandardCarLocalPosition = new Vector3(0f, -0.0031619f, -0.4f);
        public static readonly Vector3 StandardCarLocalEulerAngles = new Vector3(-89.98f, 0f, 0f);
        public static readonly Vector3 StandardCarLocalScale = new Vector3(313.13f, 383.04f, 246.42f);
        public static readonly Vector3 Car4LocalPosition = new Vector3(-0.002081f, 0.3317285f, -0.401844f);
        public static readonly Vector3 Car4LocalEulerAngles = new Vector3(-90f, 0f, 92.488f);
        public static readonly Vector3 Car4LocalScale = new Vector3(313.13f, 383.04f, 246.42f);
        public static readonly Vector3 Car5LocalPosition = new Vector3(0.0001448f, 0.0073922f, -0.40232f);
        public static readonly Vector3 Car5LocalEulerAngles = new Vector3(-90f, 0f, -180.577f);
        public static readonly Vector3 Car5LocalScale = new Vector3(313.13f, 383.04f, 246.42f);

        private static readonly string[] ForbiddenNames =
        {
            "Cube",
            "Main Camera",
            "Camera",
            "Light",
            "Directional Light"
        };

        public static void RemoveEditorOnlyChildren(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            List<GameObject> objectsToRemove = new List<GameObject>();
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform transform in allTransforms)
            {
                if (transform == root.transform)
                {
                    continue;
                }

                if (!ShouldRemove(transform.gameObject))
                {
                    continue;
                }

                objectsToRemove.Add(transform.gameObject);
            }

            foreach (GameObject gameObject in objectsToRemove)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(gameObject);
                }
            }
        }

        public static void ApplyStandardCarPresentation(GameObject root, bool allowRootTransform)
        {
            ApplyStandardCarPresentation(root, allowRootTransform, null);
        }

        public static void ApplyStandardCarPresentation(GameObject root, bool allowRootTransform, string sourceIdentifier)
        {
            if (root == null)
            {
                return;
            }

            Transform presentationTarget = FindPresentationTarget(root.transform, allowRootTransform);
            if (presentationTarget == null)
            {
                return;
            }

            Vector3 localPosition = StandardCarLocalPosition;
            Vector3 localEulerAngles = StandardCarLocalEulerAngles;
            Vector3 localScale = StandardCarLocalScale;

            if (IsCar4(sourceIdentifier))
            {
                localPosition = Car4LocalPosition;
                localEulerAngles = Car4LocalEulerAngles;
                localScale = Car4LocalScale;
            }
            else if (IsCar5(sourceIdentifier))
            {
                localPosition = Car5LocalPosition;
                localEulerAngles = Car5LocalEulerAngles;
                localScale = Car5LocalScale;
            }

            presentationTarget.localPosition = localPosition;
            presentationTarget.localRotation = Quaternion.Euler(localEulerAngles);
            presentationTarget.localScale = localScale;

            // Different source models have different pivots. After applying the shared
            // transform preset, lift the presentation target so the lowest renderer
            // point sits on the local ground plane.
            Bounds localBounds = CalculateRendererBoundsInLocalSpace(root.transform, root);
            float liftAmount = -localBounds.min.y;
            presentationTarget.localPosition += new Vector3(0f, liftAmount, 0f);
        }

        private static bool IsCar4(string sourceIdentifier)
        {
            if (string.IsNullOrWhiteSpace(sourceIdentifier))
            {
                return false;
            }

            string normalized = sourceIdentifier.Replace('\\', '/');
            return normalized.IndexOf("/4/", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("car 4", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("car_4", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsCar5(string sourceIdentifier)
        {
            if (string.IsNullOrWhiteSpace(sourceIdentifier))
            {
                return false;
            }

            string normalized = sourceIdentifier.Replace('\\', '/');
            return normalized.IndexOf("/5/", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("car 5", StringComparison.OrdinalIgnoreCase) >= 0
                || normalized.IndexOf("car_5", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static Bounds CalculateRendererBoundsInLocalSpace(Transform localReference, GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.one);
            }

            bool hasBounds = false;
            Bounds localBounds = new Bounds(Vector3.zero, Vector3.zero);

            foreach (Renderer renderer in renderers)
            {
                if (ShouldRemove(renderer.gameObject))
                {
                    continue;
                }

                Bounds worldBounds = renderer.bounds;
                Vector3[] worldCorners =
                {
                    new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z),
                    new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.max.z),
                    new Vector3(worldBounds.min.x, worldBounds.max.y, worldBounds.min.z),
                    new Vector3(worldBounds.min.x, worldBounds.max.y, worldBounds.max.z),
                    new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.min.z),
                    new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.max.z),
                    new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.min.z),
                    new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z)
                };

                foreach (Vector3 worldCorner in worldCorners)
                {
                    Vector3 localCorner = localReference.InverseTransformPoint(worldCorner);
                    if (!hasBounds)
                    {
                        localBounds = new Bounds(localCorner, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(localCorner);
                    }
                }
            }

            return hasBounds ? localBounds : new Bounds(Vector3.zero, Vector3.one);
        }

        private static bool ShouldRemove(GameObject candidate)
        {
            foreach (string forbiddenName in ForbiddenNames)
            {
                if (string.Equals(candidate.name, forbiddenName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return candidate.GetComponent<Camera>() != null || candidate.GetComponent<Light>() != null;
        }

        private static Transform FindPresentationTarget(Transform root, bool allowRootTransform)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in transforms)
            {
                if (!allowRootTransform && candidate == root)
                {
                    continue;
                }

                if (ShouldRemove(candidate.gameObject))
                {
                    continue;
                }

                if (candidate.GetComponent<Renderer>() != null)
                {
                    return candidate;
                }
            }

            return allowRootTransform ? root : null;
        }
    }
}
