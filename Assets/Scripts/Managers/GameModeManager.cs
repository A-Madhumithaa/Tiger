using UnityEngine;

namespace TigerRush
{
    public enum GameModeType
    {
        Challenge,
        FreeRoam
    }

    /// <summary>
    /// Stores and manages the selected Game Mode (Challenge 180s vs Free-Roam) across restarts.
    /// </summary>
    public class GameModeManager : MonoBehaviour
    {
        public static GameModeManager Instance { get; private set; }

        // Persisted across scene reloads when user picks a mode or restarts
        public static GameModeType SelectedModeStatic = GameModeType.Challenge;
        public static bool SkipMainMenuOnReload = false;

        public GameModeType CurrentMode { get; private set; } = GameModeType.Challenge;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CurrentMode = SelectedModeStatic;
        }

        public void SetMode(GameModeType mode)
        {
            CurrentMode = mode;
            SelectedModeStatic = mode;
        }

        public bool IsChallengeMode => CurrentMode == GameModeType.Challenge;
    }
}
