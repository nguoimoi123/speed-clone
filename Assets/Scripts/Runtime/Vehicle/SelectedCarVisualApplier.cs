using System.Collections.Generic;
using SpeedClone.Core;
using SpeedClone.Data;
using SpeedClone.Online;
using UnityEngine;

namespace SpeedClone.Vehicle
{
    public class SelectedCarVisualApplier : MonoBehaviour
    {
        [SerializeField] private CarCatalog catalog;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private bool applyOnAwake = true;

        private CarController carController;
        private OnlineCarController onlineCarController;
        private CarEffectsController carEffectsController;
        private GameObject runtimeVisualInstance;

        private void Awake()
        {
            carController = GetComponent<CarController>();
            onlineCarController = GetComponent<OnlineCarController>();
            carEffectsController = GetComponent<CarEffectsController>();

            if (catalog == null)
            {
                catalog = Resources.Load<CarCatalog>("CarCatalog");
            }

            if (visualRoot == null)
            {
                visualRoot = transform.Find("SelectedCarVisualRoot");
            }

            if (visualRoot == null)
            {
                Transform existingVisual = transform.Find("PlayerCarVisual");
                if (existingVisual != null)
                {
                    visualRoot = existingVisual;
                }
            }

            if (applyOnAwake)
            {
                ApplySelection();
            }
        }

        public void ApplySelection()
        {
            ApplySelection(GameFlowState.SelectedCarId);
        }

        public void ApplySelection(string carId)
        {
            if (catalog == null || catalog.Cars.Count == 0)
            {
                return;
            }

            if (visualRoot == null)
            {
                GameObject visualRootObject = new GameObject("SelectedCarVisualRoot");
                visualRootObject.transform.SetParent(transform, false);
                visualRoot = visualRootObject.transform;
            }

            CarCatalogEntry selectedCar = catalog.GetById(carId) ?? catalog.GetAt(0);
            if (selectedCar == null || selectedCar.ModelPrefab == null)
            {
                return;
            }

            ClearVisualRoot();

            runtimeVisualInstance = Instantiate(selectedCar.ModelPrefab, visualRoot);
            runtimeVisualInstance.name = selectedCar.DisplayName;
            runtimeVisualInstance.transform.localPosition = Vector3.zero;
            runtimeVisualInstance.transform.localRotation = Quaternion.identity;
            runtimeVisualInstance.transform.localScale = Vector3.one;

            ImportedCarCleanupUtility.RemoveEditorOnlyChildren(runtimeVisualInstance);
            ImportedCarCleanupUtility.ApplyStandardCarPresentation(runtimeVisualInstance, true, selectedCar.SourceAssetPath ?? selectedCar.DisplayName);
            DisableChildColliders(runtimeVisualInstance);
            Bounds localBounds = RebuildRootCollider();
            ApplyControllerSelection(selectedCar);

            if (carEffectsController == null)
            {
                carEffectsController = gameObject.AddComponent<CarEffectsController>();
            }

            carEffectsController.SetVisualRoot(visualRoot);
            carEffectsController.ConfigureForLocalBounds(localBounds);
            carEffectsController.ApplyCarProfile(selectedCar);
        }

        private void ClearVisualRoot()
        {
            List<GameObject> childrenToDestroy = new List<GameObject>();
            for (int i = 0; i < visualRoot.childCount; i++)
            {
                childrenToDestroy.Add(visualRoot.GetChild(i).gameObject);
            }

            foreach (GameObject child in childrenToDestroy)
            {
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void DisableChildColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }
        }

        private Bounds RebuildRootCollider()
        {
            if (runtimeVisualInstance == null)
            {
                return new Bounds(Vector3.zero, Vector3.one);
            }

            BoxCollider rootCollider = EnsureRootBoxCollider();
            Bounds localBounds = ImportedCarCleanupUtility.CalculateRendererBoundsInLocalSpace(transform, runtimeVisualInstance);
            rootCollider.center = localBounds.center;
            rootCollider.size = localBounds.size;
            return localBounds;
        }

        private BoxCollider EnsureRootBoxCollider()
        {
            if (carController != null)
            {
                return carController.EnsureRootBoxCollider();
            }

            if (onlineCarController != null)
            {
                return onlineCarController.EnsureRootBoxCollider();
            }

            BoxCollider collider = GetComponent<BoxCollider>();
            if (collider == null)
            {
                collider = gameObject.AddComponent<BoxCollider>();
            }

            return collider;
        }

        private void ApplyControllerSelection(CarCatalogEntry selectedCar)
        {
            if (selectedCar == null)
            {
                return;
            }

            if (carController != null)
            {
                carController.SetVisualRoot(visualRoot);
                carController.ApplyHandlingSettings(selectedCar.ResolvedHandling);
            }

            if (onlineCarController != null)
            {
                onlineCarController.SetVisualRoot(visualRoot);
                onlineCarController.ApplyHandlingSettings(selectedCar.ResolvedHandling);
            }
        }
    }
}
