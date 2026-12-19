using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    /// <summary>
    /// Selects randomized, valid NavMesh destinations across Chennai's 20 locations
    /// and computes safe deflection targets when the tiger reacts to warning lights or herding.
    /// </summary>
    public class TigerDestinationManager : MonoBehaviour
    {
        [Header("Sampling Settings")]
        public float NavSampleRadius = 14f;
        public float MinTravelDistance = 24f;

        private string _lastLocationId = string.Empty;
        private NavMeshPath _validationPath;

        private void Awake()
        {
            _validationPath = new NavMeshPath();
        }

        /// <summary>
        /// Chooses a random reachable NavMesh point in a different Chennai city location.
        /// </summary>
        public bool TryPickRandomCityDestination(Vector3 currentPos, out Vector3 destination, out CityLocation chosenLocation)
        {
            destination = currentPos;
            chosenLocation = null;

            LocationManager lm = LocationManager.Instance;
            if (lm == null || lm.AllLocations.Count == 0)
            {
                return TrySampleRandomNearby(currentPos, 45f, out destination);
            }

            IReadOnlyList<CityLocation> all = lm.AllLocations;
            // Exclude the rescue enclosure from purely random self-entry unless guided nearby
            List<CityLocation> candidates = new List<CityLocation>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                CityLocation loc = all[i];
                if (loc.Id == _lastLocationId) continue;
                if (loc.Id == "wildlife_rescue_enclosure") continue;
                if (Vector3.Distance(currentPos, loc.Center) < MinTravelDistance) continue;
                candidates.Add(loc);
            }

            if (candidates.Count == 0)
            {
                return TrySampleRandomNearby(currentPos, 50f, out destination);
            }

            // Try several candidates until a complete NavMesh path is confirmed
            for (int attempt = 0; attempt < 8; attempt++)
            {
                CityLocation pick = candidates[Random.Range(0, candidates.Count)];
                Vector2 rndCircle = Random.insideUnitCircle * Mathf.Max(6f, pick.Radius * 0.45f);
                Vector3 rawTarget = pick.Center + new Vector3(rndCircle.x, 0f, rndCircle.y);

                if (TryValidateNavTarget(currentPos, rawTarget, out Vector3 validPos))
                {
                    _lastLocationId = pick.Id;
                    chosenLocation = pick;
                    destination = validPos;
                    return true;
                }
            }

            return TrySampleRandomNearby(currentPos, 40f, out destination);
        }

        /// <summary>
        /// Picks an evasive / guided destination away from a deterrent (warning light or officer),
        /// biased toward the Wildlife Rescue Enclosure route.
        /// </summary>
        public bool TryPickGuidedDestination(Vector3 currentPos, Vector3 deterrentPos, out Vector3 destination)
        {
            destination = currentPos;
            LocationManager lm = LocationManager.Instance;
            Vector3 enclosurePos = lm != null ? lm.GetRescueEnclosureCenter() : new Vector3(-35f, 0f, -172f);

            Vector3 awayDir = (currentPos - deterrentPos);
            awayDir.y = 0f;
            if (awayDir.sqrMagnitude < 0.01f)
            {
                awayDir = Random.insideUnitSphere;
                awayDir.y = 0f;
            }
            awayDir.Normalize();

            Vector3 toEnclosure = (enclosurePos - currentPos);
            toEnclosure.y = 0f;
            float distToEnclosure = toEnclosure.magnitude;
            if (distToEnclosure > 0.1f) toEnclosure.Normalize();

            // Blend away-from-deterrent vector with toward-enclosure guidance
            float enclosureBias = distToEnclosure < 65f ? 0.72f : 0.45f;
            Vector3 blendedDir = (awayDir * (1f - enclosureBias) + toEnclosure * enclosureBias).normalized;

            float[] stepDistances = { 28f, 40f, 18f };
            for (int i = 0; i < stepDistances.Length; i++)
            {
                Vector3 candidate = currentPos + blendedDir * stepDistances[i];
                if (TryValidateNavTarget(currentPos, candidate, out Vector3 validPos))
                {
                    destination = validPos;
                    return true;
                }
            }

            // Fallback: route directly along safe path next waypoint if near enclosure
            if (distToEnclosure < 38f && TryValidateNavTarget(currentPos, enclosurePos, out Vector3 encValid))
            {
                destination = encValid;
                return true;
            }

            return TrySampleRandomNearby(currentPos, 30f, out destination);
        }

        private bool TryValidateNavTarget(Vector3 fromPos, Vector3 rawTarget, out Vector3 validPos)
        {
            validPos = rawTarget;
            if (_validationPath == null) _validationPath = new NavMeshPath();
            if (!NavMesh.SamplePosition(rawTarget, out NavMeshHit hit, NavSampleRadius, NavMesh.AllAreas))
            {
                return false;
            }

            if (NavMesh.CalculatePath(fromPos, hit.position, NavMesh.AllAreas, _validationPath) &&
                _validationPath.status == NavMeshPathStatus.PathComplete)
            {
                validPos = hit.position;
                return true;
            }
            return false;
        }

        private bool TrySampleRandomNearby(Vector3 center, float radius, out Vector3 validPos)
        {
            validPos = center;
            for (int i = 0; i < 6; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 raw = center + new Vector3(offset.x, 0f, offset.y);
                if (TryValidateNavTarget(center, raw, out validPos))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
