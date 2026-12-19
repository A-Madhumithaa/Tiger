using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Manages the 0-100 City Panic Meter.
    /// Increases based on civilians near the tiger, decays when far from civilians,
    /// drops on successful evacuations, and triggers Game Over at 100.
    /// </summary>
    public class PanicManager : MonoBehaviour
    {
        public static PanicManager Instance { get; private set; }

        [Header("Panic Parameters (0 - 100)")]
        public float MaxPanic = 100f;
        public float CalmDecayPerSecond = 2.6f;
        public float DangerRisePerCivilianPerSecond = 1.4f;
        public float CloseThreatBonusPerCivilianPerSecond = 3.2f;
        public float EvacuationReliefAmount = 5.5f;

        public float CurrentPanic { get; private set; }
        public float PeakPanic { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ResetPanic()
        {
            CurrentPanic = 0f;
            PeakPanic = 0f;
        }

        public void RegisterCivilianEvacuated()
        {
            CurrentPanic = Mathf.Max(0f, CurrentPanic - EvacuationReliefAmount);
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (HumanProximityDetector.Instance == null) return;

            int inDanger = HumanProximityDetector.Instance.CiviliansInDangerCount;
            int veryClose = HumanProximityDetector.Instance.CiviliansNearTigerCount;

            if (inDanger == 0 && veryClose == 0)
            {
                CurrentPanic = Mathf.Max(0f, CurrentPanic - CalmDecayPerSecond * Time.deltaTime);
            }
            else
            {
                float rate = inDanger * DangerRisePerCivilianPerSecond + veryClose * CloseThreatBonusPerCivilianPerSecond;
                CurrentPanic = Mathf.Min(MaxPanic, CurrentPanic + rate * Time.deltaTime);
            }

            if (CurrentPanic > PeakPanic) PeakPanic = CurrentPanic;

            if (CurrentPanic >= MaxPanic)
            {
                GameManager.Instance?.TriggerGameOver("Public panic reached 100%!");
            }
        }
    }
}
