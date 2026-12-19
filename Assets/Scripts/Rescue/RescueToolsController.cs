using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Handles all Forest Officer rescue tool inputs and active tool deployments:
    /// D = Drone toggle, 1 = Warning Light, 2 = Safety Barricade, 3 = Evacuation Alert, E = Context Interact.
    /// </summary>
    public class RescueToolsController : MonoBehaviour
    {
        public static RescueToolsController Instance { get; private set; }

        [Header("Tool Limits")]
        public int MaxWarningLights = 6;
        public int MaxBarricades = 8;

        private readonly List<WarningLightBeacon> _activeLights = new List<WarningLightBeacon>();
        private readonly List<SafetyBarricade> _activeBarricades = new List<SafetyBarricade>();

        private Transform _officerTransform;
        private Transform _toolsContainer;

        public string LastToolStatusMessage { get; private set; } = "Tools Ready: [D] Drone  [1] Light  [2] Barricade  [3] Evacuate";
        public int ActiveWarningLightsCount => _activeLights.Count;
        public int ActiveBarricadesCount => _activeBarricades.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Transform officerTransform)
        {
            _officerTransform = officerTransform;
            if (_toolsContainer == null)
            {
                _toolsContainer = new GameObject("DeployedRescueTools").transform;
                _toolsContainer.SetParent(transform, false);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (_officerTransform == null) return;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                DeployWarningLight();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                DeploySafetyBarricade();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                SendEvacuationAlert();
            }
        }

        public void DeployWarningLight()
        {
            if (_officerTransform == null) return;

            while (_activeLights.Count >= MaxWarningLights)
            {
                WarningLightBeacon oldest = _activeLights[0];
                _activeLights.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            Vector3 spawnPos = _officerTransform.position + _officerTransform.forward * 2.5f;
            spawnPos.y = 0f;

            GameObject go = new GameObject($"WarningLight_{_activeLights.Count + 1}");
            go.transform.SetParent(_toolsContainer, false);
            go.transform.position = spawnPos;

            WarningLightBeacon beacon = go.AddComponent<WarningLightBeacon>();
            beacon.InitializeVisuals();
            _activeLights.Add(beacon);

            RuntimeAudioSynthesizer.Instance?.PlaySfx("warning_light", 0.45f);
            LastToolStatusMessage = $"Warning Light deployed ({_activeLights.Count}/{MaxWarningLights}) — guiding tiger!";
        }

        public void DeploySafetyBarricade()
        {
            if (_officerTransform == null) return;

            while (_activeBarricades.Count >= MaxBarricades)
            {
                SafetyBarricade oldest = _activeBarricades[0];
                _activeBarricades.RemoveAt(0);
                if (oldest != null) Destroy(oldest.gameObject);
            }

            Vector3 spawnPos = _officerTransform.position + _officerTransform.forward * 2.8f;
            spawnPos.y = 0f;

            GameObject go = new GameObject($"SafetyBarricade_{_activeBarricades.Count + 1}");
            go.transform.SetParent(_toolsContainer, false);
            go.transform.position = spawnPos;
            go.transform.rotation = Quaternion.LookRotation(_officerTransform.forward, Vector3.up);

            SafetyBarricade bar = go.AddComponent<SafetyBarricade>();
            bar.InitializeVisuals();
            _activeBarricades.Add(bar);

            RuntimeAudioSynthesizer.Instance?.PlaySfx("barricade", 0.45f);
            LastToolStatusMessage = $"Safety Barricade placed ({_activeBarricades.Count}/{MaxBarricades}) — blocking civilians.";
        }

        public void SendEvacuationAlert()
        {
            if (_officerTransform == null || EvacuationManager.Instance == null) return;
            int alerted = EvacuationManager.Instance.TriggerEvacuationAlert(_officerTransform.position);
            LastToolStatusMessage = alerted > 0
                ? $"Evacuation Alert sent! {alerted} civilians moving to safe zones."
                : "Evacuation Alert broadcast across nearby Chennai sector.";
        }

        public void TryContextInteract(Vector3 officerPos, float range, string locationName)
        {
            // Check proximity to Wildlife Rescue Enclosure
            if (LocationManager.Instance != null)
            {
                float distToEnc = Vector3.Distance(officerPos, LocationManager.Instance.GetRescueEnclosureCenter());
                if (distToEnc <= range + 14f)
                {
                    LastToolStatusMessage = "Rescue Enclosure Gate OPEN — guide the tiger inside using Warning Lights!";
                    RouteManager.Instance?.ForceRecalculate();
                    return;
                }
            }

            // Toggle Safe Route 3D Guidance visibility or refresh route
            if (RouteManager.Instance != null)
            {
                RouteManager.Instance.ForceRecalculate();
                LastToolStatusMessage = $"Sector Radio [{locationName}]: Safe route updated ({RouteManager.Instance.RemainingRouteDistance:F0}m to enclosure).";
            }
        }

        public void UnregisterWarningLight(WarningLightBeacon beacon)
        {
            _activeLights.Remove(beacon);
        }

        public WarningLightBeacon GetNearestActiveWarningLight(Vector3 pos, float maxRadius)
        {
            WarningLightBeacon best = null;
            float bestDistSq = maxRadius * maxRadius;

            for (int i = _activeLights.Count - 1; i >= 0; i--)
            {
                WarningLightBeacon b = _activeLights[i];
                if (b == null || !b.IsActiveBeacon)
                {
                    _activeLights.RemoveAt(i);
                    continue;
                }

                float dSq = (b.transform.position - pos).sqrMagnitude;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    best = b;
                }
            }
            return best;
        }
    }
}
