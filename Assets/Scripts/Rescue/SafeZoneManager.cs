using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Component attached to designated safe shelter pads across Chennai.
    /// </summary>
    public class SafeZonePoint : MonoBehaviour
    {
        public string ZoneName = "Safe Shelter";
        public float SafeRadius = 5.5f;

        public bool Contains(Vector3 pos)
        {
            float dx = pos.x - transform.position.x;
            float dz = pos.z - transform.position.z;
            return (dx * dx + dz * dz) <= (SafeRadius * SafeRadius);
        }
    }

    /// <summary>
    /// Registry of all evacuation safe zones across Chennai.
    /// </summary>
    public class SafeZoneManager : MonoBehaviour
    {
        public static SafeZoneManager Instance { get; private set; }

        private readonly List<SafeZonePoint> _safeZones = new List<SafeZonePoint>();
        public IReadOnlyList<SafeZonePoint> SafeZones => _safeZones;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void RegisterSafeZone(SafeZonePoint zone)
        {
            if (zone != null && !_safeZones.Contains(zone))
            {
                _safeZones.Add(zone);
            }
        }

        public SafeZonePoint GetNearestSafeZone(Vector3 fromPos, Vector3 avoidPos)
        {
            if (_safeZones.Count == 0) return null;

            SafeZonePoint best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < _safeZones.Count; i++)
            {
                SafeZonePoint sz = _safeZones[i];
                float distFromNpc = Vector3.Distance(fromPos, sz.transform.position);
                float distFromTiger = Vector3.Distance(avoidPos, sz.transform.position);
                // Prefer nearby safe zones that are not right next to the tiger
                float penalty = distFromTiger < 22f ? 45f : 0f;
                float score = distFromNpc + penalty;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = sz;
                }
            }
            return best;
        }
    }
}
