using System;
using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Major geographic zones across the Chennai open-world map.
    /// </summary>
    public enum CityZoneType
    {
        Nature,
        Residential,
        Urban,
        PublicFacilities,
        Wildlife
    }

    /// <summary>
    /// Metadata for one of the 20 named locations in Chennai.
    /// </summary>
    [Serializable]
    public class CityLocation
    {
        public string Id;
        public string DisplayName;
        public CityZoneType Zone;
        public Vector3 Center;
        public float Radius = 30f;
        public bool HasSafeZone;
        public bool IsHighCivilianDensity;
        public string Description;
        [NonSerialized] public Transform ZoneTransform;

        public bool Contains(Vector3 worldPos)
        {
            float dx = worldPos.x - Center.x;
            float dz = worldPos.z - Center.z;
            return (dx * dx + dz * dz) <= (Radius * Radius);
        }

        public float DistanceXZ(Vector3 worldPos)
        {
            float dx = worldPos.x - Center.x;
            float dz = worldPos.z - Center.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>
    /// Central registry and spatial lookup for all 20 Chennai city locations.
    /// </summary>
    public class LocationManager : MonoBehaviour
    {
        public static LocationManager Instance { get; private set; }

        [Header("World Bounds")]
        public Vector2 WorldMinXZ = new Vector2(-195f, -195f);
        public Vector2 WorldMaxXZ = new Vector2(195f, 195f);

        [SerializeField] private List<CityLocation> locations = new List<CityLocation>();

        public IReadOnlyList<CityLocation> AllLocations => locations;

        public string CurrentPlayerLocationName { get; private set; } = "Wildlife Rescue Sector";
        public string CurrentTigerLocationName { get; private set; } = "Unknown";

        public event Action<CityLocation> OnPlayerLocationChanged;
        public event Action<CityLocation> OnTigerLocationChanged;

        private CityLocation _lastPlayerLoc;
        private CityLocation _lastTigerLoc;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (locations == null || locations.Count == 0)
            {
                InitializeDefaultChennaiLocations();
            }
        }

        /// <summary>
        /// Populates the 20 connected Chennai locations across all 5 zones.
        /// </summary>
        public void InitializeDefaultChennaiLocations()
        {
            locations = new List<CityLocation>
            {
                // Nature Zone (West & Northwest)
                new CityLocation
                {
                    Id = "dense_forest",
                    DisplayName = "Dense Forest",
                    Zone = CityZoneType.Nature,
                    Center = new Vector3(-145f, 0f, 125f),
                    Radius = 36f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Thick tropical woodland bordering the western riverbank."
                },
                new CityLocation
                {
                    Id = "riverbank",
                    DisplayName = "Riverbank",
                    Zone = CityZoneType.Nature,
                    Center = new Vector3(-108f, 0f, -20f),
                    Radius = 28f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Sandy shoreline along the Adyar-Cooum river channel."
                },
                new CityLocation
                {
                    Id = "riverside_park",
                    DisplayName = "Riverside Park",
                    Zone = CityZoneType.Nature,
                    Center = new Vector3(-145f, 0f, 40f),
                    Radius = 32f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = false,
                    Description = "Shaded riverside promenade leading onto the Suspension Bridge."
                },
                new CityLocation
                {
                    Id = "suspension_bridge",
                    DisplayName = "Suspension Bridge",
                    Zone = CityZoneType.Nature,
                    Center = new Vector3(-85f, 0f, 40f),
                    Radius = 24f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Main cable-stayed crossing linking the Nature Zone to Central Chennai."
                },

                // Residential Zone (North & West-South)
                new CityLocation
                {
                    Id = "residential_area",
                    DisplayName = "Residential Area",
                    Zone = CityZoneType.Residential,
                    Center = new Vector3(-40f, 0f, 135f),
                    Radius = 34f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = true,
                    Description = "Multi-story Chennai apartments and gated community courtyards."
                },
                new CityLocation
                {
                    Id = "village_streets",
                    DisplayName = "Village Streets",
                    Zone = CityZoneType.Residential,
                    Center = new Vector3(-145f, 0f, -105f),
                    Radius = 32f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "Traditional tiled-roof lanes lined with coconut palms."
                },
                new CityLocation
                {
                    Id = "government_school",
                    DisplayName = "Government School",
                    Zone = CityZoneType.Residential,
                    Center = new Vector3(40f, 0f, 135f),
                    Radius = 34f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = true,
                    Description = "Public school classrooms, assembly courtyard, and playground."
                },
                new CityLocation
                {
                    Id = "college_campus",
                    DisplayName = "College Campus",
                    Zone = CityZoneType.Residential,
                    Center = new Vector3(135f, 0f, 135f),
                    Radius = 36f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = true,
                    Description = "University campus blocks, library hall, and student lawn."
                },

                // Urban Zone (Central & East)
                new CityLocation
                {
                    Id = "shopping_market",
                    DisplayName = "Shopping Market",
                    Zone = CityZoneType.Urban,
                    Center = new Vector3(-35f, 0f, 40f),
                    Radius = 32f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "Busy open-air bazaar with shaded stalls and shoppers."
                },
                new CityLocation
                {
                    Id = "bus_terminal",
                    DisplayName = "Bus Terminal",
                    Zone = CityZoneType.Urban,
                    Center = new Vector3(40f, 0f, 40f),
                    Radius = 32f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = true,
                    Description = "Central MTC bus terminus with boarding bays and transit shelter."
                },
                new CityLocation
                {
                    Id = "railway_station",
                    DisplayName = "Railway Station",
                    Zone = CityZoneType.Urban,
                    Center = new Vector3(135f, 0f, 40f),
                    Radius = 34f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "Heritage clock-tower rail terminus with covered platforms."
                },
                new CityLocation
                {
                    Id = "commercial_district",
                    DisplayName = "Commercial District",
                    Zone = CityZoneType.Urban,
                    Center = new Vector3(40f, 0f, -40f),
                    Radius = 34f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "High-rise office towers, plazas, and busy intersections."
                },

                // Public Facilities Zone
                new CityLocation
                {
                    Id = "public_park",
                    DisplayName = "Public Park",
                    Zone = CityZoneType.PublicFacilities,
                    Center = new Vector3(-35f, 0f, -40f),
                    Radius = 32f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "Central civic park with fountain, gazebos, and walking trails."
                },
                new CityLocation
                {
                    Id = "city_hospital",
                    DisplayName = "City Hospital",
                    Zone = CityZoneType.PublicFacilities,
                    Center = new Vector3(135f, 0f, -40f),
                    Radius = 34f,
                    HasSafeZone = true,
                    IsHighCivilianDensity = true,
                    Description = "Emergency medical center with ambulance bay and safe wing."
                },
                new CityLocation
                {
                    Id = "temple_area",
                    DisplayName = "Temple Area",
                    Zone = CityZoneType.PublicFacilities,
                    Center = new Vector3(-35f, 0f, -125f),
                    Radius = 30f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = true,
                    Description = "Dravidian temple complex with gopuram tower and stepped tank."
                },
                new CityLocation
                {
                    Id = "parking_zone",
                    DisplayName = "Parking Zone",
                    Zone = CityZoneType.PublicFacilities,
                    Center = new Vector3(135f, 0f, -125f),
                    Radius = 30f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Multi-bay vehicle lot adjacent to the hospital and industrial road."
                },

                // Wildlife & Outer Zone
                new CityLocation
                {
                    Id = "chennai_zoo",
                    DisplayName = "Chennai Zoo",
                    Zone = CityZoneType.Wildlife,
                    Center = new Vector3(-145f, 0f, -165f),
                    Radius = 30f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Zoological park grounds near the southern river crossing."
                },
                new CityLocation
                {
                    Id = "wildlife_rescue_enclosure",
                    DisplayName = "Wildlife Rescue Enclosure",
                    Zone = CityZoneType.Wildlife,
                    Center = new Vector3(-35f, 0f, -172f),
                    Radius = 26f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Secure forest department sanctuary — target destination for the tiger."
                },
                new CityLocation
                {
                    Id = "industrial_area",
                    DisplayName = "Industrial Area",
                    Zone = CityZoneType.Wildlife,
                    Center = new Vector3(40f, 0f, -125f),
                    Radius = 30f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Warehouses, freight containers, and southern logistics yards."
                },
                new CityLocation
                {
                    Id = "highway_junction",
                    DisplayName = "Highway Junction",
                    Zone = CityZoneType.Wildlife,
                    Center = new Vector3(40f, 0f, -176f),
                    Radius = 28f,
                    HasSafeZone = false,
                    IsHighCivilianDensity = false,
                    Description = "Southern arterial roundabout and overpass interchange."
                }
            };
        }

        public void RegisterZoneTransform(string id, Transform zoneTransform)
        {
            CityLocation loc = GetLocationById(id);
            if (loc != null)
            {
                loc.ZoneTransform = zoneTransform;
            }
        }

        public CityLocation GetLocationById(string id)
        {
            for (int i = 0; i < locations.Count; i++)
            {
                if (string.Equals(locations[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return locations[i];
                }
            }
            return null;
        }

        public CityLocation GetLocationByName(string displayName)
        {
            for (int i = 0; i < locations.Count; i++)
            {
                if (string.Equals(locations[i].DisplayName, displayName, StringComparison.OrdinalIgnoreCase))
                {
                    return locations[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Returns the containing location if inside its radius, otherwise the nearest location.
        /// </summary>
        public CityLocation GetLocationAtPosition(Vector3 worldPos, bool fallbackToNearest = true)
        {
            CityLocation bestContaining = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < locations.Count; i++)
            {
                CityLocation loc = locations[i];
                float dist = loc.DistanceXZ(worldPos);
                if (dist <= loc.Radius && dist < bestDist)
                {
                    bestDist = dist;
                    bestContaining = loc;
                }
            }

            if (bestContaining != null || !fallbackToNearest)
            {
                return bestContaining;
            }

            return GetNearestLocation(worldPos);
        }

        public CityLocation GetNearestLocation(Vector3 worldPos)
        {
            CityLocation nearest = null;
            float minDist = float.MaxValue;

            for (int i = 0; i < locations.Count; i++)
            {
                float d = locations[i].DistanceXZ(worldPos);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = locations[i];
                }
            }
            return nearest;
        }

        public void UpdateTrackedEntities(Transform playerTransform, Transform tigerTransform)
        {
            if (playerTransform != null)
            {
                CityLocation pLoc = GetLocationAtPosition(playerTransform.position, false);
                string pName = pLoc != null ? pLoc.DisplayName : $"Chennai Roads (Near {GetNearestLocation(playerTransform.position)?.DisplayName})";
                CurrentPlayerLocationName = pName;
                if (pLoc != _lastPlayerLoc)
                {
                    _lastPlayerLoc = pLoc;
                    OnPlayerLocationChanged?.Invoke(pLoc);
                }
            }

            if (tigerTransform != null)
            {
                CityLocation tLoc = GetLocationAtPosition(tigerTransform.position, false);
                string tName = tLoc != null ? tLoc.DisplayName : $"Near {GetNearestLocation(tigerTransform.position)?.DisplayName}";
                CurrentTigerLocationName = tName;
                if (tLoc != _lastTigerLoc)
                {
                    _lastTigerLoc = tLoc;
                    OnTigerLocationChanged?.Invoke(tLoc);
                }
            }
        }

        public Vector3 GetRescueEnclosureCenter()
        {
            CityLocation enc = GetLocationById("wildlife_rescue_enclosure");
            return enc != null ? enc.Center : new Vector3(-35f, 0f, -172f);
        }
    }
}
