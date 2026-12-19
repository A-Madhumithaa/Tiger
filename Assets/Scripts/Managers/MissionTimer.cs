using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Manages the 180-second Challenge Mode countdown timer and 4-phase mission progression.
    /// In Free-Roam Mode, tracks elapsed exploration time with no countdown limit.
    /// </summary>
    public class MissionTimer : MonoBehaviour
    {
        public static MissionTimer Instance { get; private set; }

        public const float ChallengeDurationSeconds = 180f;

        public float RemainingSeconds { get; private set; } = ChallengeDurationSeconds;
        public float ElapsedSeconds { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ResetTimer()
        {
            RemainingSeconds = ChallengeDurationSeconds;
            ElapsedSeconds = 0f;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;

            ElapsedSeconds += Time.deltaTime;

            bool isChallenge = GameModeManager.Instance == null || GameModeManager.Instance.IsChallengeMode;
            if (!isChallenge) return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
            if (RemainingSeconds <= 0f)
            {
                GameManager.Instance?.TriggerGameOver("180-second Challenge timer expired before rescue completion!");
            }
        }

        public string GetFormattedTimer()
        {
            bool isChallenge = GameModeManager.Instance == null || GameModeManager.Instance.IsChallengeMode;
            float val = isChallenge ? RemainingSeconds : ElapsedSeconds;
            int mins = Mathf.FloorToInt(val / 60f);
            int secs = Mathf.FloorToInt(val % 60f);
            return isChallenge ? $"{mins:00}:{secs:00}" : $"FREE {mins:00}:{secs:00}";
        }

        /// <summary>
        /// Returns the current mission phase objective matching Section 14 progression.
        /// </summary>
        public string GetCurrentMissionPhaseGuidance()
        {
            if (GameModeManager.Instance != null && !GameModeManager.Instance.IsChallengeMode)
            {
                return "FREE-ROAM MODE: Explore Chennai, test Tiger AI, Drone, Map & Evacuation systems.";
            }

            if (ElapsedSeconds < 30f)
                return "PHASE 1 (0-30s): Track the tiger via Drone [D] and inspect nearby danger zones [M].";
            if (ElapsedSeconds < 90f)
                return "PHASE 2 (30-90s): Monitor tiger movement and broadcast Evacuation Alerts [3].";
            if (ElapsedSeconds < 150f)
                return "PHASE 3 (90-150s): Control panic with Warning Lights [1] & Barricades [2].";
            return "FINAL PHASE (150-180s): Guide the tiger into the Wildlife Rescue Enclosure!";
        }
    }
}
