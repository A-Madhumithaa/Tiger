using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Maintains the live dynamically calculated safe route from the Tiger's current position
    /// to the Wildlife Rescue Enclosure and renders a 3D world guidance ribbon.
    /// </summary>
    public class RouteManager : MonoBehaviour
    {
        public static RouteManager Instance { get; private set; }

        [Header("Route Refresh")]
        public float RefreshInterval = 0.55f;

        private readonly List<Vector3> _routeCorners = new List<Vector3>();
        private readonly List<Vector3> _dangerPointsBuffer = new List<Vector3>();
        private LineRenderer _worldRouteLine;
        private float _timer;
        private float _initialDistance = -1f;

        public IReadOnlyList<Vector3> CurrentRouteCorners => _routeCorners;
        public float RemainingRouteDistance { get; private set; }
        public float MissionProgressNormalized { get; private set; }
        public bool IsRouteVisible { get; private set; } = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetupWorldLine();
        }

        private void SetupWorldLine()
        {
            _worldRouteLine = gameObject.GetComponent<LineRenderer>();
            if (_worldRouteLine == null) _worldRouteLine = gameObject.AddComponent<LineRenderer>();
            _worldRouteLine.useWorldSpace = true;
            _worldRouteLine.startWidth = 1.15f;
            _worldRouteLine.endWidth = 1.15f;
            _worldRouteLine.material = ProceduralModelFactory.GetMaterial(
                new Color(0.15f, 0.92f, 0.40f), 0f, 0.5f, new Color(0.05f, 0.65f, 0.22f));
            _worldRouteLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _worldRouteLine.receiveShadows = false;
        }

        public void SetRouteVisible(bool visible)
        {
            IsRouteVisible = visible;
            if (_worldRouteLine != null) _worldRouteLine.enabled = visible;
        }

        public void ForceRecalculate()
        {
            _timer = 0f;
            RecalculateRoute();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            _timer += Time.deltaTime;
            if (_timer >= RefreshInterval)
            {
                _timer = 0f;
                RecalculateRoute();
            }
        }

        private void RecalculateRoute()
        {
            if (PathfindingManager.Instance == null || LocationManager.Instance == null) return;

            Vector3 startPos;
            if (TigerAI.Instance != null)
            {
                startPos = TigerAI.Instance.transform.position;
            }
            else if (TigerTrackingSystem.Instance != null && TigerTrackingSystem.Instance.HasValidFix)
            {
                startPos = TigerTrackingSystem.Instance.LiveOrLastKnownPosition;
            }
            else
            {
                return;
            }

            Vector3 targetPos = LocationManager.Instance.GetRescueEnclosureCenter();

            _dangerPointsBuffer.Clear();
            if (HumanProximityDetector.Instance != null)
            {
                HumanProximityDetector.Instance.FillDangerCivilianPositions(_dangerPointsBuffer);
            }

            if (PathfindingManager.Instance.CalculateSafeRoute(startPos, targetPos, _dangerPointsBuffer, _routeCorners))
            {
                RemainingRouteDistance = PathfindingManager.ComputePathLength(_routeCorners);
                if (_initialDistance < 0f && RemainingRouteDistance > 1f)
                {
                    _initialDistance = Mathf.Max(RemainingRouteDistance, 80f);
                }
                if (_initialDistance > 0f)
                {
                    MissionProgressNormalized = Mathf.Clamp01(1f - (RemainingRouteDistance / (_initialDistance * 1.15f)));
                }
                UpdateWorldLine();
            }
        }

        private void UpdateWorldLine()
        {
            if (_worldRouteLine == null) return;
            _worldRouteLine.enabled = IsRouteVisible && _routeCorners.Count >= 2;
            if (!_worldRouteLine.enabled) return;

            _worldRouteLine.positionCount = _routeCorners.Count;
            for (int i = 0; i < _routeCorners.Count; i++)
            {
                Vector3 p = _routeCorners[i];
                p.y = 0.28f;
                _worldRouteLine.SetPosition(i, p);
            }
        }
    }
}
