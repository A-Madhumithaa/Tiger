using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Controls the surveillance drone that flies above Chennai, tracks the real Tiger GameObject,
    /// renders a live drone surveillance camera feed, and toggles via the D key.
    /// </summary>
    public class DroneController : MonoBehaviour
    {
        public static DroneController Instance { get; private set; }

        [Header("Flight Settings")]
        public float CruiseAltitude = 24f;
        public float StandbyAltitude = 12f;
        public float FlightSpeed = 24f;
        public float OrbitRadius = 8f;
        public float OrbitAngularSpeed = 28f;

        [Header("Surveillance Camera")]
        public RenderTexture SurveillanceFeedTexture;

        private Transform _tigerTransform;
        private Transform _officerTransform;
        private DroneVisualRig _rig;
        private Camera _droneCamera;
        private float _orbitAngle;
        private float _pulseTime;

        public bool IsDroneActive { get; private set; } = true;
        public Camera DroneCamera => _droneCamera;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Transform tigerTransform, Transform officerTransform)
        {
            _tigerTransform = tigerTransform;
            _officerTransform = officerTransform;
            gameObject.tag = "Drone";

            _rig = GetComponentInChildren<DroneVisualRig>();
            if (_rig == null)
            {
                ProceduralModelFactory.CreateDroneModel(transform);
                _rig = GetComponentInChildren<DroneVisualRig>();
            }

            CreateSurveillanceCamera();
            ApplyActiveVisuals();
        }

        private void CreateSurveillanceCamera()
        {
            if (SurveillanceFeedTexture == null)
            {
                SurveillanceFeedTexture = new RenderTexture(320, 200, 16);
                SurveillanceFeedTexture.name = "DroneSurveillanceRT";
                SurveillanceFeedTexture.Create();
            }

            GameObject camGo = new GameObject("DroneSurveillanceCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, -0.4f, 0.3f);
            camGo.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);

            _droneCamera = camGo.AddComponent<Camera>();
            _droneCamera.fieldOfView = 55f;
            _droneCamera.nearClipPlane = 0.5f;
            _droneCamera.farClipPlane = 180f;
            _droneCamera.targetTexture = SurveillanceFeedTexture;
            _droneCamera.enabled = IsDroneActive;
        }

        private void Update()
        {
            bool active = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;
            if (!active) return;

            if (Input.GetKeyDown(KeyCode.D))
            {
                ToggleDrone();
            }

            UpdateFlight(Time.deltaTime);
            AnimateDroneVisuals(Time.deltaTime);
        }

        public void ToggleDrone()
        {
            SetDroneActive(!IsDroneActive);
        }

        public void SetDroneActive(bool active)
        {
            IsDroneActive = active;
            ApplyActiveVisuals();
            RuntimeAudioSynthesizer.Instance?.PlaySfx("drone_toggle", 0.4f);
        }

        private void ApplyActiveVisuals()
        {
            if (_droneCamera != null) _droneCamera.enabled = IsDroneActive;
            if (_rig != null)
            {
                if (_rig.ScanCone != null) _rig.ScanCone.SetActive(IsDroneActive);
                if (_rig.ScanSpotlight != null) _rig.ScanSpotlight.enabled = IsDroneActive;
                if (_rig.StatusLedRenderer != null)
                {
                    Color led = IsDroneActive ? new Color(0.10f, 0.85f, 1.0f) : new Color(0.85f, 0.45f, 0.10f);
                    _rig.StatusLedRenderer.material.color = led;
                    _rig.StatusLedRenderer.material.SetColor("_EmissionColor", led * 0.8f);
                }
            }
        }

        private void UpdateFlight(float dt)
        {
            Vector3 desiredPos;

            if (IsDroneActive && _tigerTransform != null)
            {
                // Track live tiger or search around last-known position
                Vector3 focusPos = (TigerTrackingSystem.Instance != null && TigerTrackingSystem.Instance.HasValidFix)
                    ? TigerTrackingSystem.Instance.LiveOrLastKnownPosition
                    : _tigerTransform.position;

                // Keep drone flying toward actual tiger position so it dynamically follows across city
                focusPos = Vector3.Lerp(focusPos, _tigerTransform.position, 0.85f);

                _orbitAngle += OrbitAngularSpeed * dt;
                float rad = _orbitAngle * Mathf.Deg2Rad;
                Vector3 orbitOffset = new Vector3(Mathf.Cos(rad) * OrbitRadius, CruiseAltitude, Mathf.Sin(rad) * OrbitRadius);
                desiredPos = new Vector3(focusPos.x, 0f, focusPos.z) + orbitOffset;

                if (_droneCamera != null)
                {
                    Vector3 lookTarget = _tigerTransform.position + Vector3.up * 0.8f;
                    _droneCamera.transform.LookAt(lookTarget);
                }
            }
            else if (_officerTransform != null)
            {
                desiredPos = _officerTransform.position + new Vector3(-2.5f, StandbyAltitude, -3.5f);
            }
            else
            {
                desiredPos = transform.position;
            }

            Vector3 nextPos = Vector3.MoveTowards(transform.position, desiredPos, FlightSpeed * dt);
            nextPos.y = Mathf.Lerp(transform.position.y, desiredPos.y, dt * 3.5f);

            Vector3 moveDelta = nextPos - transform.position;
            transform.position = nextPos;

            Vector3 flatDir = new Vector3(moveDelta.x, 0f, moveDelta.z);
            if (flatDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 5f);
            }
        }

        private void AnimateDroneVisuals(float dt)
        {
            if (_rig == null) return;

            float rotorSpeed = IsDroneActive ? 1400f : 320f;
            if (_rig.Rotors != null)
            {
                for (int i = 0; i < _rig.Rotors.Length; i++)
                {
                    if (_rig.Rotors[i] != null)
                    {
                        _rig.Rotors[i].Rotate(0f, rotorSpeed * dt, 0f, Space.Self);
                    }
                }
            }

            if (IsDroneActive && _rig.ScanCone != null)
            {
                _pulseTime += dt * 3.2f;
                float scalePulse = 5.0f + Mathf.Sin(_pulseTime) * 0.45f;
                _rig.ScanCone.transform.localScale = new Vector3(scalePulse, 6.2f, scalePulse);
            }
        }
    }
}
