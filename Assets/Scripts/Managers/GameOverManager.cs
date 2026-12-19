using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Formats final mission outcomes, statistics, and handles end-of-mission presentation.
    /// </summary>
    public class GameOverManager : MonoBehaviour
    {
        public static GameOverManager Instance { get; private set; }

        public bool IsVictory { get; private set; }
        public string OutcomeReason { get; private set; } = string.Empty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void RecordOutcome(bool victory, string reason)
        {
            IsVictory = victory;
            OutcomeReason = reason;
            RuntimeAudioSynthesizer.Instance?.PlaySfx(victory ? "win" : "lose", 0.55f);
        }

        public string BuildFinalStatsSummary()
        {
            float elapsed = MissionTimer.Instance != null ? MissionTimer.Instance.ElapsedSeconds : 0f;
            float panic = PanicManager.Instance != null ? PanicManager.Instance.CurrentPanic : 0f;
            float peakPanic = PanicManager.Instance != null ? PanicManager.Instance.PeakPanic : 0f;
            int evacuated = EvacuationManager.Instance != null ? EvacuationManager.Instance.EvacuatedCount : 0;
            int totalCivs = EvacuationManager.Instance != null ? EvacuationManager.Instance.TotalCiviliansSpawned : 0;
            int inDanger = HumanProximityDetector.Instance != null ? HumanProximityDetector.Instance.CiviliansInDangerCount : 0;
            string mode = (GameModeManager.Instance != null && !GameModeManager.Instance.IsChallengeMode) ? "Free-Roam" : "Challenge (3 Min)";

            return
                $"Outcome Reason: {OutcomeReason}\n\n" +
                $"Game Mode: {mode}\n" +
                $"Mission Time: {elapsed:F1}s\n" +
                $"Final Panic Level: {panic:F0}% (Peak: {peakPanic:F0}%)\n" +
                $"Civilians Safely Evacuated: {evacuated} / {totalCivs}\n" +
                $"Civilians Remaining in Danger: {inDanger}";
        }
    }
}
