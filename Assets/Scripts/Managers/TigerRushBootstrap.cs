using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Master bootstrapper attached in MainCity.unity.
    /// Initializes managers, constructs the 20-location Chennai city + NavMesh,
    /// spawns Officer, Tiger, Drone, Civilians, Safe Route, and builds the complete UI.
    /// </summary>
    public class TigerRushBootstrap : MonoBehaviour
    {
        private bool _initialized;

        private void Awake()
        {
            InitializeWorld();
        }

        public void InitializeWorld()
        {
            if (_initialized) return;
            _initialized = true;

            ProceduralModelFactory.ClearMaterialCache();

            // 1. Core Managers
            GameObject managersRoot = new GameObject("TigerRushManagers");
            GameManager gameMgr = managersRoot.AddComponent<GameManager>();
            GameModeManager modeMgr = managersRoot.AddComponent<GameModeManager>();
            LocationManager locMgr = managersRoot.AddComponent<LocationManager>();
            locMgr.InitializeDefaultChennaiLocations();

            MissionTimer timer = managersRoot.AddComponent<MissionTimer>();
            GameOverManager gameOver = managersRoot.AddComponent<GameOverManager>();
            SafeZoneManager safeZoneMgr = managersRoot.AddComponent<SafeZoneManager>();
            PanicManager panicMgr = managersRoot.AddComponent<PanicManager>();
            EvacuationManager evacMgr = managersRoot.AddComponent<EvacuationManager>();
            HumanProximityDetector proxDetector = managersRoot.AddComponent<HumanProximityDetector>();
            PathfindingManager pathMgr = managersRoot.AddComponent<PathfindingManager>();
            RouteManager routeMgr = managersRoot.AddComponent<RouteManager>();
            RescueToolsController toolsCtrl = managersRoot.AddComponent<RescueToolsController>();
            RuntimeAudioSynthesizer audioSynth = managersRoot.AddComponent<RuntimeAudioSynthesizer>();

            // 2. Build 20-Location 3D Chennai City & Bake NavMesh
            ChennaiCityBuilder cityBuilder = managersRoot.AddComponent<ChennaiCityBuilder>();
            cityBuilder.BuildCityIfNeeded(locMgr, safeZoneMgr);

            // 3. Camera Setup
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.farClipPlane = 450f;
            mainCam.nearClipPlane = 0.25f;

            // 4. Spawn Forest Rescue Officer (near Wildlife Rescue Enclosure Road)
            GameObject officerGo = new GameObject("ForestRescueOfficer");
            officerGo.transform.position = new Vector3(-35f, 0.1f, -142f);
            officerGo.transform.rotation = Quaternion.identity;
            ForestOfficerController officer = officerGo.AddComponent<ForestOfficerController>();
            officer.Initialize(mainCam);

            // 5. Spawn Independent Escaped Bengal Tiger (in Nature Zone / Dense Forest Edge)
            GameObject tigerGo = new GameObject("EscapedTiger");
            tigerGo.transform.position = new Vector3(-130f, 0.1f, 95f);
            TigerAI tiger = tigerGo.AddComponent<TigerAI>();
            tiger.Initialize(officerGo.transform);

            // 6. Spawn Surveillance Drone & Tracking System
            GameObject droneGo = new GameObject("SurveillanceDrone");
            droneGo.transform.position = new Vector3(-125f, 24f, 95f);
            DroneController drone = droneGo.AddComponent<DroneController>();
            drone.Initialize(tigerGo.transform, officerGo.transform);

            TigerTrackingSystem tracking = managersRoot.AddComponent<TigerTrackingSystem>();
            tracking.Initialize(tigerGo.transform, drone);

            // 7. Spawn Chennai Civilians across populated locations
            evacMgr.SpawnChennaiCivilians(locMgr, proxDetector);

            // 8. Wire Rescue Tools & Register Actors
            toolsCtrl.Initialize(officerGo.transform);
            gameMgr.RegisterActors(officerGo.transform, tigerGo.transform);
            locMgr.UpdateTrackedEntities(officerGo.transform, tigerGo.transform);

            // 9. Build Canvas + TextMeshPro UI, MiniMap, Full Interactive Map & Menus
            HUDController hud = UIFactory.BuildCompleteUI(officerGo.transform, tigerGo.transform, droneGo.transform);
            routeMgr.ForceRecalculate();

            // 10. Start directly if restarted/mode-switched, otherwise show Main Menu
            if (GameModeManager.SkipMainMenuOnReload)
            {
                GameModeManager.SkipMainMenuOnReload = false;
                gameMgr.StartGame(GameModeManager.SelectedModeStatic);
            }
            else
            {
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                hud.ShowMainMenu();
            }
        }
    }
}
