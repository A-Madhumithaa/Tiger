using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Flashing rescue warning light deployed by the Officer (Key 1).
    /// Deterrent radius guides the Tiger away from populated areas and toward the rescue enclosure.
    /// </summary>
    public class WarningLightBeacon : MonoBehaviour
    {
        public float ActiveDuration = 45f;
        public float EffectRadius = 19f;

        private Light _beaconLight;
        private Renderer _bulbRenderer;
        private float _lifeTimer;
        private float _pulseTimer;

        public bool IsActiveBeacon { get; private set; } = true;

        public void InitializeVisuals()
        {
            gameObject.tag = "WarningLight";

            Material poleMat = ProceduralModelFactory.GetMaterial(new Color(0.22f, 0.24f, 0.26f), 0.4f, 0.5f);
            Material bulbMat = ProceduralModelFactory.GetMaterial(new Color(1f, 0.42f, 0.08f), 0f, 0.8f, new Color(1f, 0.35f, 0f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, transform, "Stand", new Vector3(0f, 0.65f, 0f), new Vector3(0.18f, 0.65f, 0.18f), poleMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, transform, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(0.75f, 0.06f, 0.75f), poleMat);
            GameObject bulb = ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, transform, "BeaconBulb", new Vector3(0f, 1.45f, 0f), new Vector3(0.45f, 0.45f, 0.45f), bulbMat);
            _bulbRenderer = bulb.GetComponent<Renderer>();

            GameObject lightGo = new GameObject("BeaconPointLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            _beaconLight = lightGo.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = new Color(1f, 0.48f, 0.10f);
            _beaconLight.range = 18f;
            _beaconLight.intensity = 4.2f;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            _lifeTimer += Time.deltaTime;
            if (_lifeTimer >= ActiveDuration)
            {
                IsActiveBeacon = false;
                RescueToolsController.Instance?.UnregisterWarningLight(this);
                Destroy(gameObject);
                return;
            }

            _pulseTimer += Time.deltaTime * 6f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_pulseTimer);
            if (_beaconLight != null) _beaconLight.intensity = 2.0f + pulse * 4.5f;
            if (_bulbRenderer != null)
            {
                Color c = Color.Lerp(new Color(0.95f, 0.20f, 0.05f), new Color(1f, 0.75f, 0.15f), pulse);
                _bulbRenderer.material.color = c;
                _bulbRenderer.material.SetColor("_EmissionColor", c * (0.6f + pulse));
            }
        }
    }
}
