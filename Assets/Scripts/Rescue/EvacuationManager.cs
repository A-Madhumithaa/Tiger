using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Spawns role-appropriate Chennai civilians across populated zones and dispatches
    /// evacuation alerts (via key 3 or automated emergency broadcasts).
    /// </summary>
    public class EvacuationManager : MonoBehaviour
    {
        public static EvacuationManager Instance { get; private set; }

        [Header("Alert Settings")]
        public float OfficerAlertRadius = 75f;
        public float TigerVicinityAlertRadius = 45f;

        public int TotalCiviliansSpawned { get; private set; }
        public int EvacuatedCount { get; private set; }
        public int AlertsSentCount { get; private set; }

        private Transform _civilianContainer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SpawnChennaiCivilians(LocationManager locationManager, HumanProximityDetector detector)
        {
            if (_civilianContainer == null)
            {
                _civilianContainer = new GameObject("ChennaiCivilians").transform;
                _civilianContainer.SetParent(transform, false);
            }

            if (locationManager == null) return;

            // Spawn diverse, role-matched civilians at populated locations
            SpawnGroup("government_school", CivilianRole.Student, 5, locationManager, detector);
            SpawnGroup("government_school", CivilianRole.Teacher, 2, locationManager, detector);
            SpawnGroup("college_campus", CivilianRole.CollegeStudent, 5, locationManager, detector);
            SpawnGroup("residential_area", CivilianRole.Resident, 4, locationManager, detector);
            SpawnGroup("village_streets", CivilianRole.Resident, 3, locationManager, detector);
            SpawnGroup("shopping_market", CivilianRole.Shopkeeper, 3, locationManager, detector);
            SpawnGroup("shopping_market", CivilianRole.Pedestrian, 3, locationManager, detector);
            SpawnGroup("bus_terminal", CivilianRole.Pedestrian, 3, locationManager, detector);
            SpawnGroup("railway_station", CivilianRole.Pedestrian, 3, locationManager, detector);
            SpawnGroup("commercial_district", CivilianRole.Pedestrian, 3, locationManager, detector);
            SpawnGroup("public_park", CivilianRole.Pedestrian, 3, locationManager, detector);
            SpawnGroup("city_hospital", CivilianRole.HospitalStaff, 3, locationManager, detector);
            SpawnGroup("temple_area", CivilianRole.Resident, 2, locationManager, detector);
        }

        private void SpawnGroup(
            string locationId,
            CivilianRole role,
            int count,
            LocationManager lm,
            HumanProximityDetector detector)
        {
            CityLocation loc = lm.GetLocationById(locationId);
            if (loc == null) return;

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 11f;
                Vector3 pos = loc.Center + new Vector3(offset.x, 0f, offset.y);

                GameObject npcGo = new GameObject($"Civilian_{role}_{TotalCiviliansSpawned + 1}");
                npcGo.transform.SetParent(_civilianContainer, false);
                npcGo.transform.position = pos;

                NPCController npc = npcGo.AddComponent<NPCController>();
                npc.Initialize(role, loc.Center, loc.Id);

                detector?.RegisterCivilian(npc);
                TotalCiviliansSpawned++;
            }
        }

        /// <summary>
        /// Broadcasts an evacuation alert around the officer and around the tiger's current zone.
        /// Returns how many civilians received the alert.
        /// </summary>
        public int TriggerEvacuationAlert(Vector3 officerPos)
        {
            if (HumanProximityDetector.Instance == null) return 0;

            Vector3 tigerPos = TigerAI.Instance != null ? TigerAI.Instance.transform.position : officerPos;
            IReadOnlyList<NPCController> all = HumanProximityDetector.Instance.AllCivilians;
            int alerted = 0;

            for (int i = 0; i < all.Count; i++)
            {
                NPCController npc = all[i];
                if (npc == null || npc.IsSafe) continue;

                float dOfficer = Vector3.Distance(npc.transform.position, officerPos);
                float dTiger = Vector3.Distance(npc.transform.position, tigerPos);

                if (dOfficer <= OfficerAlertRadius || dTiger <= TigerVicinityAlertRadius)
                {
                    npc.ReceiveEvacuationAlert(tigerPos);
                    alerted++;
                }
            }

            AlertsSentCount++;
            RuntimeAudioSynthesizer.Instance?.PlaySfx("evac_alert", 0.45f);
            return alerted;
        }

        public void NotifyCivilianEvacuated(NPCController npc)
        {
            EvacuatedCount++;
        }
    }
}
