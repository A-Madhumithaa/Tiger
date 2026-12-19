using UnityEngine;

namespace TigerRush
{
    public enum TigerTrackingState
    {
        DroneStandby,
        Searching,
        LiveTracking,
        LastKnownOnly
    }

    /// <summary>
    /// Tracks the real Tiger GameObject from the active surveillance drone.
    /// Maintains live coordinates when locked and preserves last-known position if occluded or deactivated.
    /// </summary>
    public class TigerTrackingSystem : MonoBehaviour
    {
        public static TigerTrackingSystem Instance { get; private set; }

        [Header("Tracking Parameters")]
        public float MaxTrackingDistanceXZ = 110f;
        public float SignalHoldGraceSeconds = 2.0f;

        private Transform _tigerTransform;
        private DroneController _drone;
        private float _lastLockTime = -999f;

        public TigerTrackingState CurrentState { get; private set; } = TigerTrackingState.DroneStandby;
        public bool HasValidFix { get; private set; }
        public Vector3 LiveOrLastKnownPosition { get; private set; }
        public Vector3 LastKnownDirection { get; private set; } = Vector3.forward;
        public string TrackedLocationName { get; private set; } = "Scanning...";
        public float SecondsSinceLastFix => HasValidFix ? Mathf.Max(0f, Time.time - _lastLockTime) : 999f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Transform tigerTransform, DroneController drone)
        {
            _tigerTransform = tigerTransform;
            _drone = drone;
            if (tigerTransform != null)
            {
                LiveOrLastKnownPosition = tigerTransform.position;
                LastKnownDirection = tigerTransform.forward;
                HasValidFix = true;
                _lastLockTime = Time.time;
                UpdateTrackedLocationName();
            }
        }

        private void Update()
        {
            if (_tigerTransform == null || _drone == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            if (!_drone.IsDroneActive)
            {
                CurrentState = HasValidFix ? TigerTrackingState.LastKnownOnly : TigerTrackingState.DroneStandby;
                return;
            }

            Vector3 dronePos = _drone.transform.position;
            Vector3 tigerPos = _tigerTransform.position;
            float distXZ = Vector2.Distance(new Vector2(dronePos.x, dronePos.z), new Vector2(tigerPos.x, tigerPos.z));

            bool withinRange = distXZ <= MaxTrackingDistanceXZ;
            bool lineOfSight = CheckLineOfSight(dronePos, tigerPos);

            if (withinRange && lineOfSight)
            {
                HasValidFix = true;
                _lastLockTime = Time.time;
                LiveOrLastKnownPosition = tigerPos;
                LastKnownDirection = _tigerTransform.forward;
                CurrentState = TigerTrackingState.LiveTracking;
                UpdateTrackedLocationName();
            }
            else if (HasValidFix && (Time.time - _lastLockTime) <= SignalHoldGraceSeconds)
            {
                // Brief occlusion grace window before reporting signal lost
                CurrentState = TigerTrackingState.LiveTracking;
            }
            else
            {
                CurrentState = HasValidFix ? TigerTrackingState.LastKnownOnly : TigerTrackingState.Searching;
            }
        }

        private bool CheckLineOfSight(Vector3 dronePos, Vector3 tigerPos)
        {
            Vector3 start = dronePos + Vector3.down * 0.6f;
            Vector3 end = tigerPos + Vector3.up * 0.9f;
            Vector3 dir = end - start;
            float dist = dir.magnitude;
            if (dist < 0.5f) return true;

            if (Physics.Raycast(start, dir.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == _tigerTransform || hit.transform.IsChildOf(_tigerTransform))
                {
                    return true;
                }
                // Tall buildings block direct visual lock temporarily until drone repositions
                return false;
            }
            return true;
        }

        private void UpdateTrackedLocationName()
        {
            if (LocationManager.Instance == null) return;
            CityLocation loc = LocationManager.Instance.GetLocationAtPosition(LiveOrLastKnownPosition, true);
            TrackedLocationName = loc != null ? loc.DisplayName : "Chennai Sector";
        }

        public string GetHeadingCardinal()
        {
            Vector3 d = LastKnownDirection;
            float angle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            int idx = Mathf.RoundToInt(angle / 45f) % 8;
            return dirs[idx];
        }
    }
}
