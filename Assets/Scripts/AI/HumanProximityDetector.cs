using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Tracks all active civilians relative to the Tiger, counts civilians in danger,
    /// supplies Red danger positions to maps & route planner, and detects physical contact Game Over.
    /// </summary>
    public class HumanProximityDetector : MonoBehaviour
    {
        public static HumanProximityDetector Instance { get; private set; }

        [Header("Proximity Thresholds")]
        public float DangerRadius = 26f;
        public float HighPanicRadius = 15f;
        public float PhysicalContactRadius = 1.65f;

        private readonly List<NPCController> _civilians = new List<NPCController>();
        private readonly List<NPCController> _dangerCivilians = new List<NPCController>();

        public IReadOnlyList<NPCController> AllCivilians => _civilians;
        public int CiviliansInDangerCount { get; private set; }
        public int CiviliansNearTigerCount { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void RegisterCivilian(NPCController npc)
        {
            if (npc != null && !_civilians.Contains(npc))
            {
                _civilians.Add(npc);
            }
        }

        public void FillDangerCivilianPositions(List<Vector3> outPositions)
        {
            if (outPositions == null) return;
            for (int i = 0; i < _dangerCivilians.Count; i++)
            {
                if (_dangerCivilians[i] != null && !_dangerCivilians[i].IsSafe)
                {
                    outPositions.Add(_dangerCivilians[i].transform.position);
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (TigerAI.Instance == null) return;

            Vector3 tigerPos = TigerAI.Instance.transform.position;
            _dangerCivilians.Clear();
            int dangerCount = 0;
            int closeCount = 0;

            float dangerSq = DangerRadius * DangerRadius;
            float closeSq = HighPanicRadius * HighPanicRadius;
            float contactSq = PhysicalContactRadius * PhysicalContactRadius;

            for (int i = 0; i < _civilians.Count; i++)
            {
                NPCController npc = _civilians[i];
                if (npc == null || npc.IsSafe) continue;

                Vector3 delta = npc.transform.position - tigerPos;
                delta.y = 0f;
                float distSq = delta.sqrMagnitude;

                if (distSq <= contactSq)
                {
                    GameManager.Instance?.TriggerGameOver("A civilian came into direct physical contact with the tiger!");
                    return;
                }

                if (distSq <= dangerSq || npc.IsInDanger)
                {
                    _dangerCivilians.Add(npc);
                    dangerCount++;
                }

                if (distSq <= closeSq)
                {
                    closeCount++;
                }
            }

            CiviliansInDangerCount = dangerCount;
            CiviliansNearTigerCount = closeCount;
        }
    }
}
