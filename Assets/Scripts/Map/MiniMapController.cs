using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TigerRush
{
    /// <summary>
    /// Renders crisp vector polylines inside a Unity UI RectTransform (for yellow tiger trail and green safe route).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIPolylineGraphic : MaskableGraphic
    {
        public float LineThickness = 3f;
        private readonly List<Vector2> _points = new List<Vector2>();

        public void SetPoints(List<Vector2> localPoints)
        {
            _points.Clear();
            if (localPoints != null) _points.AddRange(localPoints);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_points.Count < 2) return;

            for (int i = 0; i < _points.Count - 1; i++)
            {
                Vector2 a = _points[i];
                Vector2 b = _points[i + 1];
                Vector2 dir = (b - a);
                if (dir.sqrMagnitude < 0.001f) continue;

                Vector2 normal = new Vector2(-dir.y, dir.x).normalized * (LineThickness * 0.5f);
                int idx = vh.currentVertCount;

                vh.AddVert(a - normal, color, Vector2.zero);
                vh.AddVert(a + normal, color, Vector2.zero);
                vh.AddVert(b + normal, color, Vector2.zero);
                vh.AddVert(b - normal, color, Vector2.zero);

                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }
        }
    }

    /// <summary>
    /// Controls the corner MiniMap displaying the live top-down city view plus real-time markers:
    /// Orange = Tiger, Green = Player, Blue = Drone, Red = Civilians in Danger,
    /// Yellow = Tiger Trail, Green Line = Dynamic Safe Route.
    /// </summary>
    public class MiniMapController : MonoBehaviour
    {
        public static MiniMapController Instance { get; private set; }

        [Header("World Bounds")]
        public float WorldHalfExtent = 200f;

        private RawImage _mapImage;
        private RectTransform _mapRect;
        private Camera _mapCamera;
        private RenderTexture _mapRT;

        private RectTransform _playerMarker;
        private RectTransform _tigerMarker;
        private RectTransform _droneMarker;
        private RectTransform _enclosureMarker;
        private UIPolylineGraphic _trailGraphic;
        private UIPolylineGraphic _routeGraphic;

        private readonly List<RectTransform> _dangerPool = new List<RectTransform>();
        private readonly List<Vector3> _dangerPosBuffer = new List<Vector3>();
        private readonly List<Vector2> _linePointBuffer = new List<Vector2>();

        private Transform _playerTransform;
        private Transform _tigerTransform;
        private Transform _droneTransform;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(
            RawImage mapImage,
            Transform player,
            Transform tiger,
            Transform drone)
        {
            _mapImage = mapImage;
            _mapRect = mapImage != null ? mapImage.rectTransform : null;
            _playerTransform = player;
            _tigerTransform = tiger;
            _droneTransform = drone;

            EnsureMapCamera();
            if (_mapImage != null && _mapRT != null)
            {
                _mapImage.texture = _mapRT;
            }

            CreateOverlays();
        }

        private void EnsureMapCamera()
        {
            if (_mapRT == null)
            {
                _mapRT = new RenderTexture(512, 512, 16);
                _mapRT.name = "CityOverheadMapRT";
                _mapRT.Create();
            }

            if (_mapCamera == null)
            {
                GameObject camGo = new GameObject("CityOverheadMapCamera");
                camGo.transform.position = new Vector3(0f, 240f, 0f);
                camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _mapCamera = camGo.AddComponent<Camera>();
                _mapCamera.orthographic = true;
                _mapCamera.orthographicSize = WorldHalfExtent;
                _mapCamera.nearClipPlane = 10f;
                _mapCamera.farClipPlane = 300f;
                _mapCamera.targetTexture = _mapRT;
                _mapCamera.clearFlags = CameraClearFlags.SolidColor;
                _mapCamera.backgroundColor = new Color(0.14f, 0.18f, 0.22f);
            }
        }

        public RenderTexture GetSharedMapTexture() => _mapRT;

        private void CreateOverlays()
        {
            if (_mapRect == null) return;

            _trailGraphic = CreateLineGraphic("TigerTrailLine", new Color(1.0f, 0.88f, 0.18f, 0.92f), 2.5f);
            _routeGraphic = CreateLineGraphic("SafeRouteLine", new Color(0.15f, 0.95f, 0.42f, 0.95f), 3.0f);

            _enclosureMarker = CreateDotMarker("EnclosureMarker", new Color(0.10f, 0.95f, 0.45f), 11f, true);
            _droneMarker = CreateDotMarker("DroneMarker", new Color(0.18f, 0.65f, 1.0f), 9f, false);
            _playerMarker = CreateDotMarker("PlayerMarker", new Color(0.18f, 0.92f, 0.35f), 9f, false);
            _tigerMarker = CreateDotMarker("TigerMarker", new Color(1.0f, 0.48f, 0.08f), 11f, false);
        }

        private UIPolylineGraphic CreateLineGraphic(string name, Color color, float thickness)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_mapRect, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UIPolylineGraphic line = go.AddComponent<UIPolylineGraphic>();
            line.color = color;
            line.LineThickness = thickness;
            line.raycastTarget = false;
            return line;
        }

        private RectTransform CreateDotMarker(string name, Color color, float size, bool square)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_mapRect, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            if (!square)
            {
                Outline ol = go.AddComponent<Outline>();
                ol.effectColor = Color.black;
                ol.effectDistance = new Vector2(1.2f, -1.2f);
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        private void LateUpdate()
        {
            if (_mapRect == null) return;

            UpdateMarker(_playerMarker, _playerTransform != null ? _playerTransform.position : Vector3.zero, _playerTransform != null);

            Vector3 tigerPos = Vector3.zero;
            bool hasTiger = false;
            if (TigerTrackingSystem.Instance != null && TigerTrackingSystem.Instance.HasValidFix)
            {
                tigerPos = TigerTrackingSystem.Instance.LiveOrLastKnownPosition;
                hasTiger = true;
            }
            else if (_tigerTransform != null)
            {
                tigerPos = _tigerTransform.position;
                hasTiger = true;
            }
            UpdateMarker(_tigerMarker, tigerPos, hasTiger);

            UpdateMarker(_droneMarker, _droneTransform != null ? _droneTransform.position : Vector3.zero, _droneTransform != null);

            if (LocationManager.Instance != null)
            {
                UpdateMarker(_enclosureMarker, LocationManager.Instance.GetRescueEnclosureCenter(), true);
            }

            UpdatePolylines();
            UpdateDangerMarkers();
        }

        private void UpdatePolylines()
        {
            if (_trailGraphic != null && TigerAI.Instance != null && TigerAI.Instance.RoamingSystem != null)
            {
                IReadOnlyList<Vector3> trail = TigerAI.Instance.RoamingSystem.MovementTrail;
                _linePointBuffer.Clear();
                for (int i = 0; i < trail.Count; i++)
                {
                    _linePointBuffer.Add(WorldToLocalMapPos(trail[i]));
                }
                _trailGraphic.SetPoints(_linePointBuffer);
            }

            if (_routeGraphic != null && RouteManager.Instance != null)
            {
                IReadOnlyList<Vector3> route = RouteManager.Instance.CurrentRouteCorners;
                _linePointBuffer.Clear();
                if (RouteManager.Instance.IsRouteVisible)
                {
                    for (int i = 0; i < route.Count; i++)
                    {
                        _linePointBuffer.Add(WorldToLocalMapPos(route[i]));
                    }
                }
                _routeGraphic.SetPoints(_linePointBuffer);
            }
        }

        private void UpdateDangerMarkers()
        {
            _dangerPosBuffer.Clear();
            if (HumanProximityDetector.Instance != null)
            {
                HumanProximityDetector.Instance.FillDangerCivilianPositions(_dangerPosBuffer);
            }

            while (_dangerPool.Count < _dangerPosBuffer.Count)
            {
                _dangerPool.Add(CreateDotMarker($"Danger_{_dangerPool.Count}", new Color(0.95f, 0.16f, 0.16f), 6.5f, false));
            }

            for (int i = 0; i < _dangerPool.Count; i++)
            {
                bool show = i < _dangerPosBuffer.Count;
                _dangerPool[i].gameObject.SetActive(show);
                if (show)
                {
                    _dangerPool[i].anchoredPosition = WorldToLocalMapPos(_dangerPosBuffer[i]);
                }
            }
        }

        private void UpdateMarker(RectTransform marker, Vector3 worldPos, bool visible)
        {
            if (marker == null) return;
            marker.gameObject.SetActive(visible);
            if (visible)
            {
                marker.anchoredPosition = WorldToLocalMapPos(worldPos);
            }
        }

        private Vector2 WorldToLocalMapPos(Vector3 worldPos)
        {
            Rect r = _mapRect.rect;
            float nx = Mathf.Clamp(worldPos.x / WorldHalfExtent, -1f, 1f);
            float nz = Mathf.Clamp(worldPos.z / WorldHalfExtent, -1f, 1f);
            return new Vector2(nx * (r.width * 0.5f), nz * (r.height * 0.5f));
        }
    }
}
