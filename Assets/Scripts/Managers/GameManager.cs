using UnityEngine;
using UnityEngine.SceneManagement;

namespace TigerRush
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Top-level game state machine for TIGER RUSH.
    /// Coordinates cursor locking, pause menu (Esc), map overlay pause/cursor, win/lose triggers, and restarts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public bool IsMapOpen { get; private set; }

        public bool IsGameplayActive => CurrentState == GameState.Playing && !IsMapOpen;
        public bool HasEnded => CurrentState == GameState.Won || CurrentState == GameState.Lost;

        private Transform _officerTransform;
        private Transform _tigerTransform;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void RegisterActors(Transform officer, Transform tiger)
        {
            _officerTransform = officer;
            _tigerTransform = tiger;
        }

        public void StartGame(GameModeType mode)
        {
            GameModeManager.Instance?.SetMode(mode);
            MissionTimer.Instance?.ResetTimer();
            PanicManager.Instance?.ResetPanic();

            CurrentState = GameState.Playing;
            IsMapOpen = false;
            Time.timeScale = 1f;
            UpdateCursorState();
            HUDController.Instance?.ShowGameplayUI();
        }

        public void SetMapOverlayState(bool open)
        {
            IsMapOpen = open;
            UpdateCursorState();
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.MainMenu || HasEnded) return;

            if (CurrentState == GameState.Playing)
            {
                CurrentState = GameState.Paused;
                Time.timeScale = 0f;
                UpdateCursorState();
                HUDController.Instance?.ShowPauseMenu(true);
            }
            else if (CurrentState == GameState.Paused)
            {
                CurrentState = GameState.Playing;
                Time.timeScale = 1f;
                UpdateCursorState();
                HUDController.Instance?.ShowPauseMenu(false);
            }
        }

        public void TriggerWin(string reason)
        {
            if (HasEnded || CurrentState == GameState.MainMenu) return;

            CurrentState = GameState.Won;
            Time.timeScale = 0f;
            IsMapOpen = false;
            FullMapController.Instance?.SetMapOpen(false);
            GameOverManager.Instance?.RecordOutcome(true, reason);
            UpdateCursorState();
            HUDController.Instance?.ShowEndScreen(true, GameOverManager.Instance?.BuildFinalStatsSummary() ?? reason);
        }

        public void TriggerGameOver(string reason)
        {
            if (HasEnded || CurrentState == GameState.MainMenu) return;

            CurrentState = GameState.Lost;
            Time.timeScale = 0f;
            IsMapOpen = false;
            FullMapController.Instance?.SetMapOpen(false);
            GameOverManager.Instance?.RecordOutcome(false, reason);
            UpdateCursorState();
            HUDController.Instance?.ShowEndScreen(false, GameOverManager.Instance?.BuildFinalStatsSummary() ?? reason);
        }

        public void RestartMission(GameModeType mode)
        {
            Time.timeScale = 1f;
            GameModeManager.SelectedModeStatic = mode;
            GameModeManager.SkipMainMenuOnReload = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            GameModeManager.SkipMainMenuOnReload = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsMapOpen)
                {
                    FullMapController.Instance?.SetMapOpen(false);
                    return;
                }
                TogglePause();
            }

            if (CurrentState == GameState.Playing && LocationManager.Instance != null)
            {
                LocationManager.Instance.UpdateTrackedEntities(_officerTransform, _tigerTransform);
            }
        }

        private void UpdateCursorState()
        {
            bool lockCursor = IsGameplayActive;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
