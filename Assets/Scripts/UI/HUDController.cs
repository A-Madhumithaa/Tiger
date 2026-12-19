using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TigerRush
{
    /// <summary>
    /// Updates all real-time gameplay HUD telemetry, Drone feed, Panic Meter, Timer,
    /// Civilian counters, Mission Phase, Pause Menu, and Win/Game Over panels.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Panels")]
        public GameObject MainMenuPanel;
        public GameObject GameplayHUDPanel;
        public GameObject PauseMenuPanel;
        public GameObject EndScreenPanel;

        [Header("Telemetry Texts")]
        public TMP_Text PlayerLocationText;
        public TMP_Text TigerLocationText;
        public TMP_Text MissionPhaseText;
        public TMP_Text TimerText;
        public TMP_Text PanicLabelText;
        public TMP_Text RescueProgressLabel;
        public TMP_Text CiviliansDangerText;
        public TMP_Text CiviliansSafeText;
        public TMP_Text ToolsCountText;
        public TMP_Text DroneStatusText;
        public TMP_Text TrackingStatusText;
        public TMP_Text ToolStatusBannerText;

        [Header("Bars & Feeds")]
        public Image PanicBarFill;
        public Image RescueProgressFill;
        public RawImage DroneFeedImage;

        [Header("End Screen")]
        public TMP_Text EndTitleText;
        public TMP_Text EndSummaryText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ShowMainMenu()
        {
            if (MainMenuPanel != null) MainMenuPanel.SetActive(true);
            if (GameplayHUDPanel != null) GameplayHUDPanel.SetActive(false);
            if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
            if (EndScreenPanel != null) EndScreenPanel.SetActive(false);
        }

        public void ShowGameplayUI()
        {
            if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
            if (GameplayHUDPanel != null) GameplayHUDPanel.SetActive(true);
            if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
            if (EndScreenPanel != null) EndScreenPanel.SetActive(false);
        }

        public void ShowPauseMenu(bool visible)
        {
            if (PauseMenuPanel != null) PauseMenuPanel.SetActive(visible);
        }

        public void ShowEndScreen(bool victory, string statsSummary)
        {
            if (GameplayHUDPanel != null) GameplayHUDPanel.SetActive(false);
            if (PauseMenuPanel != null) PauseMenuPanel.SetActive(false);
            if (EndScreenPanel != null) EndScreenPanel.SetActive(true);

            if (EndTitleText != null)
            {
                EndTitleText.text = victory ? "RESCUE MISSION COMPLETE!" : "GAME OVER — MISSION FAILED";
                EndTitleText.color = victory ? new Color(0.28f, 0.96f, 0.50f) : new Color(0.98f, 0.30f, 0.30f);
            }

            if (EndSummaryText != null)
            {
                EndSummaryText.text = statsSummary;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            UpdateLocationAndPhase();
            UpdateTimerAndBars();
            UpdateDroneAndTracking();
            UpdateCiviliansAndTools();
        }

        private void UpdateLocationAndPhase()
        {
            if (LocationManager.Instance != null)
            {
                if (PlayerLocationText != null)
                    PlayerLocationText.text = $"OFFICER LOC: {LocationManager.Instance.CurrentPlayerLocationName}";
            }

            if (TigerTrackingSystem.Instance != null && TigerLocationText != null)
            {
                string prefix = TigerTrackingSystem.Instance.CurrentState == TigerTrackingState.LiveTracking
                    ? "TIGER LOC (LIVE):"
                    : "TIGER LAST-KNOWN:";
                TigerLocationText.text = $"{prefix} {TigerTrackingSystem.Instance.TrackedLocationName}";
            }

            if (MissionTimer.Instance != null && MissionPhaseText != null)
            {
                MissionPhaseText.text = MissionTimer.Instance.GetCurrentMissionPhaseGuidance();
            }
        }

        private void UpdateTimerAndBars()
        {
            if (MissionTimer.Instance != null && TimerText != null)
            {
                TimerText.text = MissionTimer.Instance.GetFormattedTimer();
                bool urgent = (GameModeManager.Instance == null || GameModeManager.Instance.IsChallengeMode)
                              && MissionTimer.Instance.RemainingSeconds <= 30f;
                TimerText.color = urgent ? new Color(1.0f, 0.32f, 0.28f) : Color.white;
            }

            if (PanicManager.Instance != null)
            {
                float panic = PanicManager.Instance.CurrentPanic;
                if (PanicLabelText != null)
                    PanicLabelText.text = $"CITY PANIC METER: {panic:F0}%";
                if (PanicBarFill != null)
                {
                    PanicBarFill.fillAmount = Mathf.Clamp01(panic / 100f);
                    if (panic < 40f) PanicBarFill.color = new Color(0.18f, 0.84f, 0.40f);
                    else if (panic < 75f) PanicBarFill.color = new Color(0.96f, 0.72f, 0.14f);
                    else PanicBarFill.color = new Color(0.95f, 0.20f, 0.20f);
                }
            }

            if (RouteManager.Instance != null)
            {
                float prog = RouteManager.Instance.MissionProgressNormalized;
                float dist = RouteManager.Instance.RemainingRouteDistance;
                if (RescueProgressLabel != null)
                    RescueProgressLabel.text = $"RESCUE PROGRESS: {(prog * 100f):F0}%  |  Route to Enclosure: {dist:F0}m";
                if (RescueProgressFill != null)
                    RescueProgressFill.fillAmount = prog;
            }
        }

        private void UpdateDroneAndTracking()
        {
            if (DroneController.Instance != null)
            {
                bool active = DroneController.Instance.IsDroneActive;
                if (DroneStatusText != null)
                {
                    DroneStatusText.text = active ? "DRONE: ACTIVE SURVEILLANCE [D]" : "DRONE: STANDBY [D]";
                    DroneStatusText.color = active ? new Color(0.28f, 0.88f, 1.0f) : new Color(0.95f, 0.65f, 0.20f);
                }
                if (DroneFeedImage != null)
                {
                    DroneFeedImage.color = active ? Color.white : new Color(0.25f, 0.25f, 0.28f, 0.75f);
                }
            }

            if (TigerTrackingSystem.Instance != null && TrackingStatusText != null)
            {
                TigerTrackingSystem tts = TigerTrackingSystem.Instance;
                switch (tts.CurrentState)
                {
                    case TigerTrackingState.LiveTracking:
                        TrackingStatusText.text = $"TRACKING: LIVE LOCK ({tts.GetHeadingCardinal()})";
                        TrackingStatusText.color = new Color(0.32f, 0.96f, 0.52f);
                        break;
                    case TigerTrackingState.LastKnownOnly:
                        TrackingStatusText.text = $"SIGNAL LOST ({tts.SecondsSinceLastFix:F0}s ago)";
                        TrackingStatusText.color = new Color(1.0f, 0.68f, 0.22f);
                        break;
                    case TigerTrackingState.Searching:
                        TrackingStatusText.text = "DRONE SCANNING SECTOR...";
                        TrackingStatusText.color = new Color(0.45f, 0.82f, 1.0f);
                        break;
                    default:
                        TrackingStatusText.text = "DRONE OFF — NO LIVE FEED";
                        TrackingStatusText.color = new Color(0.90f, 0.42f, 0.36f);
                        break;
                }
            }
        }

        private void UpdateCiviliansAndTools()
        {
            if (HumanProximityDetector.Instance != null && CiviliansDangerText != null)
            {
                int danger = HumanProximityDetector.Instance.CiviliansInDangerCount;
                CiviliansDangerText.text = $"Civilians in Danger: {danger}";
            }

            if (EvacuationManager.Instance != null && CiviliansSafeText != null)
            {
                CiviliansSafeText.text = $"Safely Evacuated: {EvacuationManager.Instance.EvacuatedCount} / {EvacuationManager.Instance.TotalCiviliansSpawned}";
            }

            if (RescueToolsController.Instance != null)
            {
                if (ToolsCountText != null)
                {
                    ToolsCountText.text =
                        $"Warning Lights: {RescueToolsController.Instance.ActiveWarningLightsCount}/{RescueToolsController.Instance.MaxWarningLights}  |  " +
                        $"Barricades: {RescueToolsController.Instance.ActiveBarricadesCount}/{RescueToolsController.Instance.MaxBarricades}";
                }
                if (ToolStatusBannerText != null)
                {
                    ToolStatusBannerText.text = RescueToolsController.Instance.LastToolStatusMessage;
                }
            }
        }
    }
}
