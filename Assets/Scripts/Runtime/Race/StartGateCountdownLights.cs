using UnityEngine;

namespace SpeedClone.Race
{
    public class StartGateCountdownLights : MonoBehaviour
    {
        [SerializeField] private RaceManager raceManager;
        [SerializeField] private Renderer lightOne;
        [SerializeField] private Renderer lightTwo;
        [SerializeField] private Renderer lightThree;
        [SerializeField] private Material offMaterial;
        [SerializeField] private Material redMaterial;
        [SerializeField] private Material yellowMaterial;
        [SerializeField] private Material greenMaterial;

        private void Awake()
        {
            if (raceManager == null)
            {
                raceManager = FindAnyObjectByType<RaceManager>();
            }

            if (lightOne == null) { lightOne = transform.Find("CountdownLight_1")?.GetComponent<Renderer>(); }
            if (lightTwo == null) { lightTwo = transform.Find("CountdownLight_2")?.GetComponent<Renderer>(); }
            if (lightThree == null) { lightThree = transform.Find("CountdownLight_3")?.GetComponent<Renderer>(); }

            if (offMaterial == null) { offMaterial = CreateRuntimeMaterial(new Color(0.13f, 0.13f, 0.14f)); }
            if (redMaterial == null) { redMaterial = CreateRuntimeMaterial(new Color(0.90f, 0.18f, 0.15f)); }
            if (yellowMaterial == null) { yellowMaterial = CreateRuntimeMaterial(new Color(0.94f, 0.72f, 0.16f)); }
            if (greenMaterial == null) { greenMaterial = CreateRuntimeMaterial(new Color(0.18f, 0.75f, 0.28f)); }
        }

        private void LateUpdate()
        {
            if (raceManager == null)
            {
                return;
            }

            if (raceManager.RaceStarted)
            {
                SetLights(greenMaterial, greenMaterial, greenMaterial);
                return;
            }

            float countdown = raceManager.CountdownValue;
            if (countdown > 2f)
            {
                SetLights(redMaterial, offMaterial, offMaterial);
            }
            else if (countdown > 1f)
            {
                SetLights(redMaterial, yellowMaterial, offMaterial);
            }
            else
            {
                SetLights(redMaterial, yellowMaterial, yellowMaterial);
            }
        }

        private void SetLights(Material first, Material second, Material third)
        {
            SetLight(lightOne, first);
            SetLight(lightTwo, second);
            SetLight(lightThree, third);
        }

        private static void SetLight(Renderer target, Material material)
        {
            if (target == null || material == null)
            {
                return;
            }

            target.sharedMaterial = material;
        }

        private static Material CreateRuntimeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
        }
    }
}
