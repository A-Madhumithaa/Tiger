using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TigerRush
{
    /// <summary>
    /// Full-screen interactive tactical map toggled with the M key.
    /// Supports zoom, pan, clicking any of the 20 Chennai locations to inspect details,
    /// and displays live Orange (Tiger), Green (Player), Blue (Drone), Red (Danger Civilians),
    /// Yellow (Tiger Trail), and Green (Dynamic NavMesh Safe Route).
    /// </summary>
    public class FullMapController : MonoBehaviour, IScrollHandler, IDragHandler
    {
        public static FullMapController Instance { get; private set; }

        [Header("Map Bounds & Zoom")]
        public float WorldHalfExtent = 200f;
        public float MinZoom = 1.0f;
        public float MaxZoom = 3.5f;

        private GameObject _panelRoot;
        private RectTransform _mapViewport;
        private RectTransform _mapContent;
        private RawImage _mapRawImage;
        private TMP_Text _inspectorTitle;
        private TMP_Text _inspectorBody;
        private TMP_Text _zoomLabel;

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
        private CityLocation _selectedLocation;
        private float _currentZoom = 1.0f;
        private Vector2 _panOffset;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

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
            GameObject panelRoot,
            RectTransform viewport,
            RectTransform mapContent,
            RawImage mapRawImage,
            TMP_Text inspectorTitle,
            TMP_Text inspectorBody,
            TMP_Text zoomLabel,
            Transform player,
            Transform tiger,
            Transform drone)
        {
            _panelRoot = panelRoot;
            _mapViewport = viewport;
            _mapContent = mapContent;
            _mapRawImage = mapRawImage;
            _inspectorTitle = inspectorTitle;
            _inspectorBody = inspectorBody;
            _zoomLabel = zoomLabel;
            _playerTransform = player;
            _tigerTransform = tiger;
            _droneTransform = drone;

            if (_mapRawImage != null && MiniMapController.Instance != null)
            {
                _mapRawImage.texture = MiniMapController.Instance.GetSharedMapTexture();
            }

            BuildVectorAndMarkerLayers();
            BuildClickableLocationPins();
            SetMapOpen(false);
        }

        private void BuildVectorAndMarkerLayers()
        {
            if (_mapContent == null) return;

            _trailGraphic = CreateLine("FullMap_TigerTrail", new Color(1.0f, 0.88f, 0.16f, 0.95f), 3.4f);
            _routeGraphic = CreateLine("FullMap_SafeRoute", new Color(0.14f, 0.95f, 0.42f, 0.95f), 4.0f);

            _enclosureMarker = CreateMarker("FullMap_Enclosure", new Color(0.10f, 0.95f, 0.45f), 18f, "RESCUE");
            _droneMarker = CreateMarker("FullMap_Drone", new Color(0.18f, 0.68f, 1.0f), 15f, "DRONE");
            _playerMarker = CreateMarker("FullMap_Player", new Color(0.20f, 0.95f, 0.35f), 15f, "OFFICER");
            _tigerMarker = CreateMarker("FullMap_Tiger", new Color(1.0f, 0.48f, 0.08f), 19f, "TIGER");
        }

        private UIPolylineGraphic CreateLine(string name, Color color, float thickness)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_mapContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UIPolylineGraphic g = go.AddComponent<UIPolylineGraphic>();
            g.color = color;
            g.LineThickness = thickness;
            g.raycastTarget = false;
            return g;
        }

        private RectTransform CreateMarker(string name, Color color, float size, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_mapContent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = Color.black;
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);

            if (!string.IsNullOrEmpty(label))
            {
                GameObject txtGo = new GameObject("Tag");
                txtGo.transform.SetParent(go.transform, false);
                TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
                UIFactory.EnsureFont(tmp);
                tmp.text = label;
                tmp.fontSize = 10f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                RectTransform trt = tmp.rectTransform;
                trt.anchoredPosition = new Vector2(0f, size * 0.85f);
                trt.sizeDelta = new Vector2(90f, 18f);
            }

            return rt;
        }

        private void BuildClickableLocationPins()
        {
            if (_mapContent == null || LocationManager.Instance == null) return;
            IReadOnlyList<CityLocation> locs = LocationManager.Instance.AllLocations;

            for (int i = 0; i < locs.Count; i++)
            {
                CityLocation loc = locs[i];
                GameObject pinGo = new GameObject($"Pin_{loc.Id}");
                pinGo.transform.SetParent(_mapContent, false);

                Image bg = pinGo.AddComponent<Image>();
                bg.color = loc.Id == "wildlife_rescue_enclosure"
                    ? new Color(0.10f, 0.70f, 0.30f, 0.85f)
                    : new Color(0.08f, 0.12f, 0.18f, 0.78f);

                Button btn = pinGo.AddComponent<Button>();
                CityLocation captured = loc;
                btn.onClick.AddListener(() => SelectLocation(captured));

                RectTransform rt = pinGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(92f, 20f);
                rt.anchoredPosition = WorldToMapLocal(loc.Center);

                GameObject lblGo = new GameObject("Label");
                lblGo.transform.SetParent(pinGo.transform, false);
                TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
                UIFactory.EnsureFont(tmp);
                tmp.text = loc.DisplayName;
                tmp.fontSize = 9.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;
                tmp.raycastTarget = false;
                RectTransform lrt = tmp.rectTransform;
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(2f, 0f);
                lrt.offsetMax = new Vector2(-2f, 0f);
            }
        }

        public void SelectLocation(CityLocation loc)
        {
            _selectedLocation = loc;
            UpdateInspectorText();
        }

        private void UpdateInspectorText()
        {
            if (_inspectorTitle == null || _inspectorBody == null) return;

            if (_selectedLocation == null)
            {
                _inspectorTitle.text = "CHENNAI SECTOR OVERVIEW";
                string tigerLoc = TigerTrackingSystem.Instance != null ? TigerTrackingSystem.Instance.TrackedLocationName : "Unknown";
                string routeDist = RouteManager.Instance != null ? $"{RouteManager.Instance.RemainingRouteDistance:F0}m" : "--";
                _inspectorBody.text =
                    $"Tiger Tracked At: {tigerLoc}\n" +
                    $"Safe Route Remaining: {routeDist}\n\n" +
                    "Click any of the 20 location pins on the map to inspect details.\n" +
                    "Scroll wheel to Zoom, Drag to Pan.";
                return;
            }

            _inspectorTitle.text = _selectedLocation.DisplayName.ToUpperInvariant();
            float pDist = _playerTransform != null ? _selectedLocation.DistanceXZ(_playerTransform.position) : 0f;
            float tDist = _tigerTransform != null ? _selectedLocation.DistanceXZ(_tigerTransform.position) : 0f;
            string safeTag = _selectedLocation.HasSafeZone ? "YES (Evacuation Shelter)" : (_selectedLocation.Id == "wildlife_rescue_enclosure" ? "RESCUE TARGET" : "No");

            _inspectorBody.text =
                $"Zone: {_selectedLocation.Zone}\n" +
                $"Safe Zone: {safeTag}\n" +
                $"Distance from Officer: {pDist:F0}m\n" +
                $"Distance from Tiger: {tDist:F0}m\n\n" +
                $"{_selectedLocation.Description}";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                if (GameManager.Instance != null && GameManager.Instance.HasEnded) return;
                ToggleMap();
            }

            if (IsOpen)
            {
                RefreshMapElements();
            }
        }

        public void ToggleMap()
        {
            SetMapOpen(!IsOpen);
        }

        public void SetMapOpen(bool open)
        {
            if (_panelRoot != null) _panelRoot.SetActive(open);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetMapOverlayState(open);
            }

            if (open)
            {
                UpdateInspectorText();
                RefreshMapElements();
            }
        }

        public void ZoomIn()
        {
            SetZoom(_currentZoom + 0.35f);
        }

        public void ZoomOut()
        {
            SetZoom(_currentZoom - 0.35f);
        }

        public void ResetView()
        {
            _panOffset = Vector2.zero;
            SetZoom(1.0f);
        }

        public void SetZoom(float z)
        {
            _currentZoom = Mathf.Clamp(z, MinZoom, MaxZoom);
            if (_mapContent != null)
            {
                _mapContent.localScale = Vector3.one * _currentZoom;
                ClampPan();
            }
            if (_zoomLabel != null)
            {
                _zoomLabel.text = $"{_currentZoom:F1}x";
            }
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (!IsOpen) return;
            SetZoom(_currentZoom + eventData.scrollDelta.y * 0.2f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!IsOpen || _mapContent == null) return;
            _panOffset += eventData.delta;
            ClampPan();
        }

        private void ClampPan()
        {
            if (_mapContent == null || _mapViewport == null) return;
            float maxPan = Mathf.Max(0f, (_mapContent.rect.width * _currentZoom - _mapViewport.rect.width) * 0.5f);
            _panOffset.x = Mathf.Clamp(_panOffset.x, -maxPan, maxPan);
            _panOffset.y = Mathf.Clamp(_panOffset.y, -maxPan, maxPan);
            _mapContent.anchoredPosition = _panOffset;
        }

        private void RefreshMapElements()
        {
            if (_mapContent == null) return;

            if (_playerTransform != null && _playerMarker != null)
            {
                _playerMarker.anchoredPosition = WorldToMapLocal(_playerTransform.position);
            }

            if (_tigerMarker != null)
            {
                Vector3 tPos = (TigerTrackingSystem.Instance != null && TigerTrackingSystem.Instance.HasValidFix)
                    ? TigerTrackingSystem.Instance.LiveOrLastKnownPosition
                    : (_tigerTransform != null ? _tigerTransform.position : Vector3.zero);
                _tigerMarker.anchoredPosition = WorldToMapLocal(tPos);
            }

            if (_droneTransform != null && _droneMarker != null)
            {
                _droneMarker.anchoredPosition = WorldToMapLocal(_droneTransform.position);
            }

            if (_enclosureMarker != null && LocationManager.Instance != null)
            {
                _enclosureMarker.anchoredPosition = WorldToMapLocal(LocationManager.Instance.GetRescueEnclosureCenter());
            }

            if (_trailGraphic != null && TigerAI.Instance != null && TigerAI.Instance.RoamingSystem != null)
            {
                IReadOnlyList<Vector3> trail = TigerAI.Instance.RoamingSystem.MovementTrail;
                _linePointBuffer.Clear();
                for (int i = 0; i < trail.Count; i++)
                {
                    _linePointBuffer.Add(WorldToMapLocal(trail[i]));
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
                        _linePointBuffer.Add(WorldToMapLocal(route[i]));
                    }
                }
                _routeGraphic.SetPoints(_linePointBuffer);
            }

            _dangerPosBuffer.Clear();
            if (HumanProximityDetector.Instance != null)
            {
                HumanProximityDetector.Instance.FillDangerCivilianPositions(_dangerPosBuffer);
            }

            while (_dangerPool.Count < _dangerPosBuffer.Count)
            {
                _dangerPool.Add(CreateMarker($"FullMap_Danger_{_dangerPool.Count}", new Color(0.95f, 0.16f, 0.16f), 10f, null));
            }

            for (int i = 0; i < _dangerPool.Count; i++)
            {
                bool show = i < _dangerPosBuffer.Count;
                _dangerPool[i].gameObject.SetActive(show);
                if (show)
                {
                    _dangerPool[i].anchoredPosition = WorldToMapLocal(_dangerPosBuffer[i]);
                }
            }
        }

        private Vector2 WorldToMapLocal(Vector3 worldPos)
        {
            Rect r = _mapContent.rect;
            float nx = Mathf.Clamp(worldPos.x / WorldHalfExtent, -1f, 1f);
            float nz = Mathf.Clamp(worldPos.z / WorldHalfExtent, -1f, 1f);
            return new Vector2(nx * (r.width * 0.5f), nz * (r.height * 0.5f));
        }
    }
}
