using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    /// <summary>
    /// Computes real NavMesh paths across Chennai while evaluating civilian danger zones
    /// to suggest safer detours toward the Wildlife Rescue Enclosure.
    /// </summary>
    public class PathfindingManager : MonoBehaviour
    {
        public static PathfindingManager Instance { get; private set; }

        [Header("Danger Avoidance")]
        public float DangerZoneRadius = 22f;
        public float DetourOffsetDistance = 26f;

        private NavMeshPath _primaryPath;
        private NavMeshPath _legA;
        private NavMeshPath _legB;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsurePathsInitialized();
        }

        private void EnsurePathsInitialized()
        {
            if (_primaryPath == null) _primaryPath = new NavMeshPath();
            if (_legA == null) _legA = new NavMeshPath();
            if (_legB == null) _legB = new NavMeshPath();
        }

        /// <summary>
        /// Calculates a valid NavMesh path from startPos to targetPos, attempting safe detours
        /// if the direct path passes close to civilian danger clusters.
        /// </summary>
        public bool CalculateSafeRoute(
            Vector3 startPos,
            Vector3 targetPos,
            IReadOnlyList<Vector3> dangerPositions,
            List<Vector3> outCorners)
        {
            outCorners.Clear();
            EnsurePathsInitialized();

            if (!NavMesh.SamplePosition(startPos, out NavMeshHit startHit, 12f, NavMesh.AllAreas))
                return false;
            if (!NavMesh.SamplePosition(targetPos, out NavMeshHit endHit, 12f, NavMesh.AllAreas))
                return false;

            if (!NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, _primaryPath) ||
                _primaryPath.corners == null || _primaryPath.corners.Length == 0)
            {
                return false;
            }

            // Evaluate danger exposure of direct path
            float directCost = EvaluatePathDangerCost(_primaryPath.corners, dangerPositions);
            if (directCost <= 0.1f || dangerPositions == null || dangerPositions.Count == 0)
            {
                outCorners.AddRange(_primaryPath.corners);
                return true;
            }

            // Find the first crowded danger hotspot along the direct path and test perpendicular detours
            Vector3 hazardCenter = FindClosestHazardToPath(_primaryPath.corners, dangerPositions);
            Vector3 toTarget = (endHit.position - startHit.position);
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.01f)
            {
                outCorners.AddRange(_primaryPath.corners);
                return true;
            }

            Vector3 perp = Vector3.Cross(Vector3.up, toTarget.normalized);
            float bestCost = directCost;
            List<Vector3> bestCandidate = null;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 detourRaw = hazardCenter + perp * (side * DetourOffsetDistance);
                if (!NavMesh.SamplePosition(detourRaw, out NavMeshHit detourHit, 14f, NavMesh.AllAreas))
                    continue;

                if (!NavMesh.CalculatePath(startHit.position, detourHit.position, NavMesh.AllAreas, _legA) ||
                    _legA.status != NavMeshPathStatus.PathComplete)
                    continue;

                if (!NavMesh.CalculatePath(detourHit.position, endHit.position, NavMesh.AllAreas, _legB) ||
                    _legB.status != NavMeshPathStatus.PathComplete)
                    continue;

                List<Vector3> merged = new List<Vector3>(_legA.corners.Length + _legB.corners.Length);
                merged.AddRange(_legA.corners);
                for (int i = 1; i < _legB.corners.Length; i++)
                {
                    merged.Add(_legB.corners[i]);
                }

                float candidateCost = EvaluatePathDangerCost(merged, dangerPositions);
                if (candidateCost < bestCost)
                {
                    bestCost = candidateCost;
                    bestCandidate = merged;
                }
            }

            if (bestCandidate != null)
            {
                outCorners.AddRange(bestCandidate);
            }
            else
            {
                outCorners.AddRange(_primaryPath.corners);
            }

            return outCorners.Count > 0;
        }

        private float EvaluatePathDangerCost(IReadOnlyList<Vector3> corners, IReadOnlyList<Vector3> hazards)
        {
            if (hazards == null || hazards.Count == 0 || corners.Count < 2) return 0f;

            float cost = 0f;
            float rSq = DangerZoneRadius * DangerZoneRadius;
            for (int i = 0; i < corners.Count; i++)
            {
                Vector3 c = corners[i];
                for (int h = 0; h < hazards.Count; h++)
                {
                    float dx = c.x - hazards[h].x;
                    float dz = c.z - hazards[h].z;
                    if (dx * dx + dz * dz < rSq)
                    {
                        cost += 1f;
                    }
                }
            }
            return cost + ComputePathLength(corners) * 0.005f;
        }

        private Vector3 FindClosestHazardToPath(Vector3[] corners, IReadOnlyList<Vector3> hazards)
        {
            Vector3 best = hazards[0];
            float minDistSq = float.MaxValue;
            for (int h = 0; h < hazards.Count; h++)
            {
                for (int c = 0; c < corners.Length; c++)
                {
                    float dSq = (hazards[h] - corners[c]).sqrMagnitude;
                    if (dSq < minDistSq)
                    {
                        minDistSq = dSq;
                        best = hazards[h];
                    }
                }
            }
            return best;
        }

        public static float ComputePathLength(IReadOnlyList<Vector3> corners)
        {
            if (corners == null || corners.Count < 2) return 0f;
            float len = 0f;
            for (int i = 1; i < corners.Count; i++)
            {
                len += Vector3.Distance(corners[i - 1], corners[i]);
            }
            return len;
        }
    }
}
