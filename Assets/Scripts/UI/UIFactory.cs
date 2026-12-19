using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TigerRush
{
    /// <summary>
    /// Creates the complete Canvas + TextMeshPro UI hierarchy for TIGER RUSH:
    /// Main Menu, Tactical Rescue HUD, MiniMap, Drone View, Full-Screen Map, Pause, and Win/Lose screens.
    /// </summary>
    public static class UIFactory
    {
        private static TMP_FontAsset _sharedFallbackFont;

        public static TMP_FontAsset GetSharedTMPFont()
        {
            if (_sharedFallbackFont != null) return _sharedFallbackFont;

            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                _sharedFallbackFont = TMP_Settings.defaultFontAsset;
                return _sharedFallbackFont;
            }

            TMP_FontAsset resFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (resFont != null)
            {
                _sharedFallbackFont = resFont;
                return _sharedFallbackFont;
            }

            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont != null)
            {
                _sharedFallbackFont = TMP_FontAsset.CreateFontAsset(builtinFont);
                if (_sharedFallbackFont != null)
                {
                    _sharedFallbackFont.name = "TigerRushRuntimeTMPFont";
                }
            }
            return _sharedFallbackFont;
        }

        public static void EnsureFont(TMP_Text txt)
        {
            if (txt == null) return;
            if (txt.font == null)
            {
                TMP_FontAsset f = GetSharedTMPFont();
                if (f != null) txt.font = f;
            }
        }

        public static HUDController BuildCompleteUI(
            Transform playerTransform,
            Transform tigerTransform,
            Transform droneTransform)
        {
            EnsureEventSystem();

            GameObject canvasGo = new GameObject("TigerRushUICanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            HUDController hud = canvasGo.AddComponent<HUDController>();

            // 1. Gameplay HUD Container
            GameObject hudRoot = CreatePanel(canvasGo.transform, "GameplayHUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f), false);
            hud.GameplayHUDPanel = hudRoot;

            BuildTopLeftPanel(hudRoot.transform, hud);
            BuildTopCenterPanel(hudRoot.transform, hud);
            BuildLeftSafetyPanel(hudRoot.transform, hud);
            BuildBottomControlsBar(hudRoot.transform, hud);

            // MiniMap + Drone Surveillance Feed (Top Right)
            RawImage miniMapRaw = BuildMiniMapAndDroneFeed(hudRoot.transform, hud, droneTransform);
            MiniMapController miniMap = canvasGo.AddComponent<MiniMapController>();
            miniMap.Initialize(miniMapRaw, playerTransform, tigerTransform, droneTransform);

            // 2. Full-Screen Interactive Map (M key)
            BuildFullScreenMapPanel(canvasGo.transform, playerTransform, tigerTransform, droneTransform);

            // 3. Main Menu Panel
            BuildMainMenuPanel(canvasGo.transform, hud);

            // 4. Pause Menu Panel (Esc key)
            BuildPausePanel(canvasGo.transform, hud);

            // 5. Win / Game Over Panel
            BuildEndScreenPanel(canvasGo.transform, hud);

            return hud;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static void BuildTopLeftPanel(Transform parent, HUDController hud)
        {
            GameObject box = CreatePanel(
                parent, "TopLeftHeader",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -182f), new Vector2(470f, -16f),
                new Color(0.07f, 0.10f, 0.14f, 0.86f));

            AddAccentStrip(box.transform, new Color(0.95f, 0.56f, 0.10f));

            TMP_Text title = CreateTMP(box.transform, "GameTitle", new Vector2(16f, -10f), new Vector2(440f, 34f),
                "TIGER RUSH  //  CHENNAI RESCUE OPS", 20f, FontStyles.Bold, new Color(1.0f, 0.65f, 0.15f), TextAlignmentOptions.Left);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);

            hud.PlayerLocationText = CreateAnchoredTMP(box.transform, "PlayerLoc", new Vector2(16f, -48f), new Vector2(440f, 26f),
                "OFFICER LOC: Initializing...", 15f, FontStyles.Bold, Color.white);
            hud.TigerLocationText = CreateAnchoredTMP(box.transform, "TigerLoc", new Vector2(16f, -76f), new Vector2(440f, 26f),
                "TIGER LOC: Scanning...", 15f, FontStyles.Bold, new Color(1f, 0.72f, 0.30f));
            hud.MissionPhaseText = CreateAnchoredTMP(box.transform, "PhaseText", new Vector2(16f, -108f), new Vector2(440f, 48f),
                "PHASE 1: Locate the tiger using Drone [D].", 13.5f, FontStyles.Normal, new Color(0.76f, 0.88f, 0.96f));
        }

        private static void BuildTopCenterPanel(Transform parent, HUDController hud)
        {
            GameObject box = CreatePanel(
                parent, "TopCenterTelemetry",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-240f, -158f), new Vector2(240f, -16f),
                new Color(0.07f, 0.10f, 0.14f, 0.88f));

            hud.TimerText = CreateAnchoredTMP(box.transform, "TimerText", new Vector2(16f, -10f), new Vector2(448f, 38f),
                "03:00", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

            // Panic Meter Bar
            hud.PanicLabelText = CreateAnchoredTMP(box.transform, "PanicLabel", new Vector2(18f, -52f), new Vector2(444f, 22f),
                "CITY PANIC METER: 0%", 14f, FontStyles.Bold, new Color(0.95f, 0.92f, 0.80f));

            hud.PanicBarFill = CreateProgressBar(box.transform, "PanicBar", new Vector2(18f, -76f), new Vector2(444f, 18f), new Color(0.18f, 0.82f, 0.38f));

            // Rescue Progress Bar
            hud.RescueProgressLabel = CreateAnchoredTMP(box.transform, "ProgressLabel", new Vector2(18f, -98f), new Vector2(444f, 20f),
                "RESCUE ROUTE PROGRESS: 0%  |  Dist: --m", 13f, FontStyles.Bold, new Color(0.58f, 0.92f, 0.72f));

            hud.RescueProgressFill = CreateProgressBar(box.transform, "ProgressBar", new Vector2(18f, -120f), new Vector2(444f, 14f), new Color(0.18f, 0.78f, 0.95f));
        }

        private static void BuildLeftSafetyPanel(Transform parent, HUDController hud)
        {
            GameObject box = CreatePanel(
                parent, "LeftSafetyTelemetry",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -356f), new Vector2(360f, -196f),
                new Color(0.07f, 0.10f, 0.14f, 0.84f));

            CreateAnchoredTMP(box.transform, "SafetyHeader", new Vector2(14f, -10f), new Vector2(320f, 24f),
                "CIVILIAN SAFETY & TOOLS", 14.5f, FontStyles.Bold, new Color(0.42f, 0.84f, 0.98f));

            hud.CiviliansDangerText = CreateAnchoredTMP(box.transform, "DangerCount", new Vector2(14f, -38f), new Vector2(320f, 24f),
                "Civilians in Danger: 0", 15f, FontStyles.Bold, new Color(1.0f, 0.38f, 0.38f));

            hud.CiviliansSafeText = CreateAnchoredTMP(box.transform, "SafeCount", new Vector2(14f, -66f), new Vector2(320f, 24f),
                "Safely Evacuated: 0", 15f, FontStyles.Bold, new Color(0.32f, 0.95f, 0.52f));

            hud.ToolsCountText = CreateAnchoredTMP(box.transform, "ToolsCount", new Vector2(14f, -96f), new Vector2(320f, 44f),
                "Warning Lights: 0/6  |  Barricades: 0/8", 13.5f, FontStyles.Normal, new Color(0.90f, 0.90f, 0.86f));
        }

        private static RawImage BuildMiniMapAndDroneFeed(Transform parent, HUDController hud, Transform droneTransform)
        {
            // MiniMap Container
            GameObject miniBox = CreatePanel(
                parent, "MiniMapPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-286f, -304f), new Vector2(-18f, -16f),
                new Color(0.07f, 0.10f, 0.14f, 0.90f));

            CreateAnchoredTMP(miniBox.transform, "MiniMapTitle", new Vector2(10f, -6f), new Vector2(248f, 22f),
                "LIVE TACTICAL MAP  [M] Expand", 13f, FontStyles.Bold, Color.white);

            GameObject mapImgGo = new GameObject("MiniMapRawImage");
            mapImgGo.transform.SetParent(miniBox.transform, false);
            RawImage raw = mapImgGo.AddComponent<RawImage>();
            RectTransform rt = raw.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(236f, 236f);

            CreateAnchoredTMP(miniBox.transform, "MiniLegend", new Vector2(8f, -264f), new Vector2(252f, 20f),
                "O:Tiger  G:Officer  B:Drone  R:Danger", 11.5f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.92f), TextAlignmentOptions.Center);

            // Drone Surveillance Panel below MiniMap
            GameObject droneBox = CreatePanel(
                parent, "DroneFeedPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-286f, -526f), new Vector2(-18f, -314f),
                new Color(0.07f, 0.10f, 0.14f, 0.88f));

            hud.DroneStatusText = CreateAnchoredTMP(droneBox.transform, "DroneStatus", new Vector2(10f, -6f), new Vector2(248f, 22f),
                "DRONE: ACTIVE [D]", 13f, FontStyles.Bold, new Color(0.28f, 0.86f, 1.0f));

            GameObject feedGo = new GameObject("DroneFeedRawImage");
            feedGo.transform.SetParent(droneBox.transform, false);
            RawImage droneRaw = feedGo.AddComponent<RawImage>();
            DroneController dc = droneTransform != null ? droneTransform.GetComponent<DroneController>() : null;
            if (dc != null && dc.SurveillanceFeedTexture != null)
            {
                droneRaw.texture = dc.SurveillanceFeedTexture;
            }
            RectTransform drt = droneRaw.rectTransform;
            drt.anchorMin = new Vector2(0.5f, 0.5f);
            drt.anchorMax = new Vector2(0.5f, 0.5f);
            drt.anchoredPosition = new Vector2(0f, 2f);
            drt.sizeDelta = new Vector2(244f, 134f);
            hud.DroneFeedImage = droneRaw;

            hud.TrackingStatusText = CreateAnchoredTMP(droneBox.transform, "TrackStatus", new Vector2(10f, -184f), new Vector2(248f, 24f),
                "TRACKING: LIVE LOCK", 12.5f, FontStyles.Bold, new Color(1.0f, 0.72f, 0.25f));

            return raw;
        }

        private static void BuildBottomControlsBar(Transform parent, HUDController hud)
        {
            GameObject bar = CreatePanel(
                parent, "BottomControlsBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-560f, 14f), new Vector2(560f, 92f),
                new Color(0.06f, 0.09f, 0.13f, 0.88f));

            hud.ToolStatusBannerText = CreateAnchoredTMP(bar.transform, "ToolStatus", new Vector2(16f, -6f), new Vector2(1088f, 26f),
                "Rescue Tools Ready", 15f, FontStyles.Bold, new Color(0.32f, 0.96f, 0.58f), TextAlignmentOptions.Center);

            CreateAnchoredTMP(bar.transform, "KeyHints", new Vector2(16f, -38f), new Vector2(1088f, 32f),
                "[WASD] Move   [Shift] Run   [Mouse] Camera   [D] Drone   [1] Warning Light   [2] Barricade   [3] Evacuate   [E] Interact   [M] Map   [Esc] Pause",
                14f, FontStyles.Normal, new Color(0.88f, 0.92f, 0.96f), TextAlignmentOptions.Center);
        }

        private static void BuildFullScreenMapPanel(
            Transform parent,
            Transform playerTransform,
            Transform tigerTransform,
            Transform droneTransform)
        {
            GameObject panel = CreatePanel(
                parent, "FullScreenMapPanel",
                Vector2.zero, Vector2.one,
                new Vector2(30f, 30f), new Vector2(-30f, -30f),
                new Color(0.05f, 0.08f, 0.12f, 0.96f));

            CreateAnchoredTMP(panel.transform, "FullMapHeader", new Vector2(24f, -14f), new Vector2(700f, 36f),
                "CHENNAI LIVE WILDLIFE RESCUE MAP  [M to Close]", 22f, FontStyles.Bold, new Color(1.0f, 0.68f, 0.18f));

            // Left Interactive Map Viewport with Mask
            GameObject viewport = CreatePanel(
                panel.transform, "MapViewport",
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(24f, 24f), new Vector2(960f, -60f),
                new Color(0.09f, 0.13f, 0.17f, 1f));
            viewport.AddComponent<RectMask2D>();

            GameObject mapContent = new GameObject("MapContent");
            mapContent.transform.SetParent(viewport.transform, false);
            RectTransform contentRt = mapContent.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 0.5f);
            contentRt.anchorMax = new Vector2(0.5f, 0.5f);
            contentRt.sizeDelta = new Vector2(900f, 900f);

            RawImage mapRaw = mapContent.AddComponent<RawImage>();

            // Right Side Inspector & Legend
            GameObject sidePanel = CreatePanel(
                panel.transform, "InspectorPanel",
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(980f, 24f), new Vector2(-24f, -60f),
                new Color(0.08f, 0.11f, 0.16f, 0.95f));

            TMP_Text inspTitle = CreateAnchoredTMP(sidePanel.transform, "InspectorTitle", new Vector2(20f, -16f), new Vector2(540f, 34f),
                "CHENNAI SECTOR OVERVIEW", 20f, FontStyles.Bold, new Color(0.28f, 0.86f, 1.0f));

            TMP_Text inspBody = CreateAnchoredTMP(sidePanel.transform, "InspectorBody", new Vector2(20f, -60f), new Vector2(540f, 340f),
                "Click any location pin to inspect.", 16f, FontStyles.Normal, Color.white);

            CreateAnchoredTMP(sidePanel.transform, "LegendHeader", new Vector2(20f, -420f), new Vector2(540f, 28f),
                "MAP MARKER LEGEND", 16f, FontStyles.Bold, new Color(1f, 0.72f, 0.25f));

            CreateAnchoredTMP(sidePanel.transform, "LegendBody", new Vector2(20f, -454f), new Vector2(540f, 220f),
                "• ORANGE: Tiger Live / Last-Known Location\n" +
                "• GREEN: Forest Officer Location\n" +
                "• BLUE: Surveillance Drone Position\n" +
                "• RED: Civilians in Danger\n" +
                "• YELLOW LINE: Tiger Movement Trail\n" +
                "• GREEN LINE: Dynamic NavMesh Safe Route\n" +
                "• GREEN SQUARE: Wildlife Rescue Enclosure Target",
                15.5f, FontStyles.Normal, new Color(0.88f, 0.92f, 0.95f));

            TMP_Text zoomLabel = CreateAnchoredTMP(sidePanel.transform, "ZoomLabel", new Vector2(20f, -695f), new Vector2(180f, 30f),
                "1.0x", 16f, FontStyles.Bold, Color.white);

            FullMapController fullMap = viewport.AddComponent<FullMapController>();
            fullMap.Initialize(panel, viewport.GetComponent<RectTransform>(), contentRt, mapRaw, inspTitle, inspBody, zoomLabel, playerTransform, tigerTransform, droneTransform);

            CreateButton(sidePanel.transform, "ZoomInBtn", new Vector2(140f, -760f), new Vector2(130f, 44f), "ZOOM +", new Color(0.18f, 0.48f, 0.74f), () => fullMap.ZoomIn());
            CreateButton(sidePanel.transform, "ZoomOutBtn", new Vector2(290f, -760f), new Vector2(130f, 44f), "ZOOM -", new Color(0.18f, 0.48f, 0.74f), () => fullMap.ZoomOut());
            CreateButton(sidePanel.transform, "ResetMapBtn", new Vector2(440f, -760f), new Vector2(130f, 44f), "RESET", new Color(0.28f, 0.36f, 0.44f), () => fullMap.ResetView());
            CreateButton(sidePanel.transform, "CloseMapBtn", new Vector2(290f, -830f), new Vector2(280f, 48f), "CLOSE MAP [M]", new Color(0.78f, 0.24f, 0.22f), () => fullMap.SetMapOpen(false));
        }

        private static void BuildMainMenuPanel(Transform parent, HUDController hud)
        {
            GameObject menu = CreatePanel(
                parent, "MainMenuPanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.07f, 0.10f, 0.88f));
            hud.MainMenuPanel = menu;

            GameObject card = CreatePanel(
                menu.transform, "MenuCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-430f, -310f), new Vector2(430f, 310f),
                new Color(0.08f, 0.12f, 0.17f, 0.96f));

            AddAccentStrip(card.transform, new Color(0.96f, 0.52f, 0.10f));

            CreateAnchoredTMP(card.transform, "Title", new Vector2(30f, -26f), new Vector2(800f, 64f),
                "TIGER RUSH", 48f, FontStyles.Bold, new Color(1.0f, 0.58f, 0.12f), TextAlignmentOptions.Center);

            CreateAnchoredTMP(card.transform, "Tagline", new Vector2(30f, -94f), new Vector2(800f, 36f),
                "TRACK THE TIGER. PROTECT THE PEOPLE. COMPLETE THE RESCUE.", 17f, FontStyles.Bold, new Color(0.35f, 0.90f, 0.65f), TextAlignmentOptions.Center);

            CreateAnchoredTMP(card.transform, "Briefing", new Vector2(46f, -142f), new Vector2(768f, 125f),
                "An escaped tiger is roaming across 20 interconnected zones of Chennai.\n" +
                "Operate the surveillance drone [D], evacuate civilians [3], deploy warning lights [1] and barricades [2], " +
                "and guide the tiger safely back to the Wildlife Rescue Enclosure without civilian contact or panic hitting 100%.",
                16f, FontStyles.Normal, new Color(0.88f, 0.92f, 0.96f), TextAlignmentOptions.Center);

            CreateButton(card.transform, "ChallengeBtn", new Vector2(240f, -330f), new Vector2(360f, 64f),
                "START CHALLENGE MODE (3 MIN)", new Color(0.88f, 0.44f, 0.10f),
                () => GameManager.Instance?.StartGame(GameModeType.Challenge));

            CreateButton(card.transform, "FreeRoamBtn", new Vector2(620f, -330f), new Vector2(340f, 64f),
                "START FREE-ROAM MODE", new Color(0.16f, 0.56f, 0.78f),
                () => GameManager.Instance?.StartGame(GameModeType.FreeRoam));

            CreateAnchoredTMP(card.transform, "ControlsHint", new Vector2(40f, -405f), new Vector2(780f, 95f),
                "CONTROLS:\nWASD: Move  |  Shift: Run  |  Mouse: Camera  |  D: Drone  |  1: Warning Light\n2: Barricade  |  3: Evacuation Alert  |  E: Interact  |  M: Interactive Map  |  Esc: Pause",
                14.5f, FontStyles.Normal, new Color(0.75f, 0.82f, 0.90f), TextAlignmentOptions.Center);

            CreateButton(card.transform, "QuitBtn", new Vector2(430f, -545f), new Vector2(220f, 46f),
                "EXIT GAME", new Color(0.45f, 0.20f, 0.22f),
                () => GameManager.Instance?.QuitGame());
        }

        private static void BuildPausePanel(Transform parent, HUDController hud)
        {
            GameObject pause = CreatePanel(
                parent, "PausePanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.03f, 0.05f, 0.08f, 0.82f));
            hud.PauseMenuPanel = pause;

            GameObject card = CreatePanel(
                pause.transform, "PauseCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-240f, -210f), new Vector2(240f, 210f),
                new Color(0.09f, 0.13f, 0.18f, 0.96f));

            CreateAnchoredTMP(card.transform, "PauseTitle", new Vector2(20f, -24f), new Vector2(440f, 44f),
                "MISSION PAUSED", 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

            CreateButton(card.transform, "ResumeBtn", new Vector2(240f, -110f), new Vector2(320f, 50f),
                "RESUME MISSION", new Color(0.18f, 0.68f, 0.36f), () => GameManager.Instance?.TogglePause());
            CreateButton(card.transform, "RestartBtn", new Vector2(240f, -175f), new Vector2(320f, 50f),
                "RESTART CURRENT MODE", new Color(0.84f, 0.46f, 0.12f),
                () => GameManager.Instance?.RestartMission(GameModeManager.Instance != null ? GameModeManager.Instance.CurrentMode : GameModeType.Challenge));
            CreateButton(card.transform, "MenuBtn", new Vector2(240f, -240f), new Vector2(320f, 50f),
                "MAIN MENU", new Color(0.22f, 0.46f, 0.68f), () => GameManager.Instance?.ReturnToMainMenu());
            CreateButton(card.transform, "QuitBtn", new Vector2(240f, -305f), new Vector2(320f, 50f),
                "QUIT TO DESKTOP", new Color(0.55f, 0.20f, 0.22f), () => GameManager.Instance?.QuitGame());

            pause.SetActive(false);
        }

        private static void BuildEndScreenPanel(Transform parent, HUDController hud)
        {
            GameObject end = CreatePanel(
                parent, "EndScreenPanel",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.03f, 0.05f, 0.08f, 0.88f));
            hud.EndScreenPanel = end;

            GameObject card = CreatePanel(
                end.transform, "EndCard",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-340f, -240f), new Vector2(340f, 240f),
                new Color(0.08f, 0.12f, 0.17f, 0.98f));

            hud.EndTitleText = CreateAnchoredTMP(card.transform, "EndTitle", new Vector2(24f, -24f), new Vector2(632f, 54f),
                "MISSION COMPLETE", 34f, FontStyles.Bold, new Color(0.28f, 0.95f, 0.48f), TextAlignmentOptions.Center);

            hud.EndSummaryText = CreateAnchoredTMP(card.transform, "EndSummary", new Vector2(36f, -92f), new Vector2(608f, 240f),
                "Stats...", 18f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);

            CreateButton(card.transform, "RetryChallengeBtn", new Vector2(180f, -380f), new Vector2(260f, 54f),
                "PLAY CHALLENGE", new Color(0.88f, 0.44f, 0.10f), () => GameManager.Instance?.RestartMission(GameModeType.Challenge));
            CreateButton(card.transform, "PlayFreeBtn", new Vector2(500f, -380f), new Vector2(260f, 54f),
                "PLAY FREE-ROAM", new Color(0.18f, 0.56f, 0.78f), () => GameManager.Instance?.RestartMission(GameModeType.FreeRoam));
            CreateButton(card.transform, "MainMenuBtn", new Vector2(340f, -445f), new Vector2(260f, 44f),
                "MAIN MENU", new Color(0.30f, 0.36f, 0.44f), () => GameManager.Instance?.ReturnToMainMenu());

            end.SetActive(false);
        }

        private static GameObject CreatePanel(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax,
            Color color, bool raycastTarget = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return go;
        }

        private static void AddAccentStrip(Transform parent, Color color)
        {
            GameObject strip = new GameObject("AccentStrip");
            strip.transform.SetParent(parent, false);
            Image img = strip.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(0f, -4f);
            rt.offsetMax = Vector2.zero;
        }

        private static Image CreateProgressBar(Transform parent, string name, Vector2 topLeftPos, Vector2 size, Color fillColor)
        {
            GameObject bg = new GameObject(name + "_BG");
            bg.transform.SetParent(parent, false);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.22f, 0.28f, 1f);
            RectTransform bgrt = bg.GetComponent<RectTransform>();
            bgrt.anchorMin = new Vector2(0f, 1f);
            bgrt.anchorMax = new Vector2(0f, 1f);
            bgrt.pivot = new Vector2(0f, 1f);
            bgrt.anchoredPosition = topLeftPos;
            bgrt.sizeDelta = size;

            GameObject fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bg.transform, false);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            RectTransform frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            return fillImg;
        }

        private static TMP_Text CreateTMP(
            Transform parent, string name, Vector2 pos, Vector2 size,
            string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            EnsureFont(tmp);
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            RectTransform rt = tmp.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }

        private static TMP_Text CreateAnchoredTMP(
            Transform parent, string name, Vector2 topLeftPos, Vector2 size,
            string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            TMP_Text tmp = CreateTMP(parent, name, topLeftPos, size, text, fontSize, style, color, align);
            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftPos;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent, string name, Vector2 topLeftCenterPos, Vector2 size,
            string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = bgColor * 1.18f;
            cb.pressedColor = bgColor * 0.80f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = topLeftCenterPos;
            rt.sizeDelta = size;

            TMP_Text txt = CreateTMP(go.transform, "Text", Vector2.zero, size, label, 15.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }
    }
}
