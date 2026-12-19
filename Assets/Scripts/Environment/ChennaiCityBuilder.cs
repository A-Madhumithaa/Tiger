using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace TigerRush
{
    /// <summary>
    /// Constructs the connected 400m x 400m 3D Chennai city environment with all 20 locations,
    /// river and bridges, roads, vehicles, trees, signage, safe zones, and baked NavMesh.
    /// </summary>
    public class ChennaiCityBuilder : MonoBehaviour
    {
        [Header("City Dimensions")]
        public float CityHalfExtent = 200f;
        public float RiverCenterX = -85f;
        public float RiverWidth = 16f;

        private Transform _envRoot;
        private Transform _roadsRoot;
        private Transform _riverRoot;
        private Transform _locationsRoot;
        private Transform _propsRoot;
        private Transform _vehiclesRoot;
        private Transform _signageRoot;
        private Transform _safeZonesRoot;

        private NavMeshSurface _navMeshSurface;
        private bool _isBuilt;

        public Transform WildlifeEnclosureTarget { get; private set; }
        public List<SafeZonePoint> CreatedSafeZones { get; } = new List<SafeZonePoint>();

        public void BuildCityIfNeeded(LocationManager locationManager, SafeZoneManager safeZoneManager)
        {
            if (_isBuilt) return;
            _isBuilt = true;

            SetupAtmosphereAndLighting();
            CreateHierarchyRoots();
            BuildBaseGround();
            BuildRiverAndBridges();
            BuildRoadNetwork();
            BuildAllTwentyLocations(locationManager, safeZoneManager);
            BuildStreetLightsAndVehicles();
            BakeCityNavMesh();
        }

        private void SetupAtmosphereAndLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.86f, 0.94f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 420f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.20f);

            Light mainLight = FindObjectOfType<Light>();
            if (mainLight == null || mainLight.type != LightType.Directional)
            {
                GameObject sunGo = new GameObject("ChennaiSunLight");
                mainLight = sunGo.AddComponent<Light>();
                mainLight.type = LightType.Directional;
            }
            mainLight.color = new Color(1.0f, 0.95f, 0.86f);
            mainLight.intensity = 1.25f;
            mainLight.shadows = LightShadows.Soft;
            mainLight.shadowStrength = 0.72f;
            mainLight.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        }

        private void CreateHierarchyRoots()
        {
            _envRoot = new GameObject("ChennaiCityEnvironment").transform;
            _envRoot.SetParent(transform, false);

            _roadsRoot = CreateSubRoot(_envRoot, "Roads");
            _riverRoot = CreateSubRoot(_envRoot, "RiverAndBridges");
            _locationsRoot = CreateSubRoot(_envRoot, "Locations");
            _propsRoot = CreateSubRoot(_envRoot, "PropsAndFoliage");
            _vehiclesRoot = CreateSubRoot(_envRoot, "Vehicles");
            _signageRoot = CreateSubRoot(_envRoot, "Signage");
            _safeZonesRoot = CreateSubRoot(_envRoot, "SafeZones");
        }

        private static Transform CreateSubRoot(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void BuildBaseGround()
        {
            Material groundMat = ProceduralModelFactory.GetMaterial(new Color(0.38f, 0.48f, 0.30f), 0f, 0.10f);
            Material cityBaseMat = ProceduralModelFactory.GetMaterial(new Color(0.45f, 0.46f, 0.43f), 0f, 0.15f);

            // Western Nature grass base
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _envRoot, "GroundWestNature",
                new Vector3(-142f, -0.5f, 0f), new Vector3(114f, 1f, 410f), groundMat, true);

            // Eastern Chennai urban ground base
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _envRoot, "GroundEastCity",
                new Vector3(62f, -0.5f, 0f), new Vector3(292f, 1f, 410f), cityBaseMat, true);

            // River bed floor (below water)
            Material bedMat = ProceduralModelFactory.GetMaterial(new Color(0.42f, 0.37f, 0.28f), 0f, 0.1f);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _envRoot, "RiverBed",
                new Vector3(RiverCenterX, -1.2f, 0f), new Vector3(RiverWidth + 6f, 0.8f, 410f), bedMat, true);

            // Perimeter city boundary walls to keep characters within playable map
            Material wallMat = ProceduralModelFactory.GetMaterial(new Color(0.28f, 0.30f, 0.32f), 0f, 0.2f);
            CreateBoundaryWall("NorthWall", new Vector3(0f, 2f, CityHalfExtent + 2f), new Vector3(410f, 4f, 3f), wallMat);
            CreateBoundaryWall("SouthWall", new Vector3(0f, 2f, -CityHalfExtent - 2f), new Vector3(410f, 4f, 3f), wallMat);
            CreateBoundaryWall("WestWall", new Vector3(-CityHalfExtent - 2f, 2f, 0f), new Vector3(3f, 4f, 410f), wallMat);
            CreateBoundaryWall("EastWall", new Vector3(CityHalfExtent + 2f, 2f, 0f), new Vector3(3f, 4f, 410f), wallMat);
        }

        private void CreateBoundaryWall(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _envRoot, name, pos, scale, mat, true);
            AddNavObstacle(wall, Vector3.one);
        }

        private void BuildRiverAndBridges()
        {
            Material waterMat = ProceduralModelFactory.GetMaterial(new Color(0.10f, 0.44f, 0.62f, 0.85f), 0.1f, 0.88f, null, true);
            Material bankMat = ProceduralModelFactory.GetMaterial(new Color(0.62f, 0.56f, 0.40f), 0f, 0.15f);

            // Water plane marked Not Walkable on NavMesh
            GameObject water = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _riverRoot, "ChennaiRiverWater",
                new Vector3(RiverCenterX, -0.35f, 0f), new Vector3(RiverWidth, 0.5f, 404f), waterMat, true);
            NavMeshModifier waterMod = water.AddComponent<NavMeshModifier>();
            waterMod.overrideArea = true;
            waterMod.area = 1; // Not Walkable

            // Invisible river NavMesh blocker segments leaving gaps at the 3 bridge Z positions (-120, 40, 120)
            CreateRiverBlockerSegment("RiverBlock_South", -198f, -128f);
            CreateRiverBlockerSegment("RiverBlock_MidSouth", -112f, 31f);
            CreateRiverBlockerSegment("RiverBlock_MidNorth", 49f, 112f);
            CreateRiverBlockerSegment("RiverBlock_North", 128f, 198f);

            // Sandy riverbanks along both shores
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _riverRoot, "WestBank",
                new Vector3(RiverCenterX - RiverWidth * 0.5f - 2f, -0.15f, 0f), new Vector3(4f, 0.4f, 402f), bankMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, _riverRoot, "EastBank",
                new Vector3(RiverCenterX + RiverWidth * 0.5f + 2f, -0.15f, 0f), new Vector3(4f, 0.4f, 402f), bankMat, true);

            // Bridge 1: Iconic Suspension Bridge at Z = 40
            BuildSuspensionBridge(new Vector3(RiverCenterX, 0f, 40f));

            // Bridge 2: North Forest Road Bridge at Z = 120
            BuildStandardBridge("NorthForestBridge", new Vector3(RiverCenterX, 0f, 120f), 11f);

            // Bridge 3: South Zoo Road Bridge at Z = -120
            BuildStandardBridge("SouthZooBridge", new Vector3(RiverCenterX, 0f, -120f), 11f);
        }

        private void CreateRiverBlockerSegment(string name, float zMin, float zMax)
        {
            float len = zMax - zMin;
            float zCenter = (zMin + zMax) * 0.5f;
            GameObject blocker = new GameObject(name);
            blocker.transform.SetParent(_riverRoot, false);
            blocker.transform.position = new Vector3(RiverCenterX, 0.5f, zCenter);

            BoxCollider col = blocker.AddComponent<BoxCollider>();
            col.size = new Vector3(RiverWidth + 1f, 3f, len);

            NavMeshModifier mod = blocker.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable
        }

        private void BuildSuspensionBridge(Vector3 center)
        {
            GameObject bridge = new GameObject("SuspensionBridgeStructure");
            bridge.transform.SetParent(_riverRoot, false);
            bridge.transform.position = center;

            Material deckMat = ProceduralModelFactory.GetMaterial(new Color(0.24f, 0.26f, 0.29f), 0.1f, 0.3f);
            Material towerMat = ProceduralModelFactory.GetMaterial(new Color(0.84f, 0.32f, 0.16f), 0.4f, 0.5f);
            Material cableMat = ProceduralModelFactory.GetMaterial(new Color(0.75f, 0.78f, 0.82f), 0.7f, 0.7f);
            Material railMat = ProceduralModelFactory.GetMaterial(new Color(0.92f, 0.80f, 0.22f), 0.3f, 0.5f);

            float span = 28f;
            float deckWidth = 12f;

            // Continuous NavMesh-walkable deck flush with road
            GameObject deck = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "BridgeDeck",
                new Vector3(0f, 0.04f, 0f), new Vector3(span, 0.25f, deckWidth), deckMat, true);
            NavMeshModifier deckMod = deck.AddComponent<NavMeshModifier>();
            deckMod.overrideArea = true;
            deckMod.area = 0; // Walkable

            // Side safety railings
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "RailNorth",
                new Vector3(0f, 0.85f, deckWidth * 0.5f - 0.25f), new Vector3(span, 1.3f, 0.4f), railMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "RailSouth",
                new Vector3(0f, 0.85f, -deckWidth * 0.5f + 0.25f), new Vector3(span, 1.3f, 0.4f), railMat, true);

            // Twin Pylons (East & West sides of river)
            float[] pylonX = { -7.5f, 7.5f };
            foreach (float px in pylonX)
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "PylonN",
                    new Vector3(px, 7.5f, deckWidth * 0.5f + 0.4f), new Vector3(1.1f, 15f, 1.1f), towerMat, true);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "PylonS",
                    new Vector3(px, 7.5f, -deckWidth * 0.5f - 0.4f), new Vector3(1.1f, 15f, 1.1f), towerMat, true);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "CrossbeamTop",
                    new Vector3(px, 14.2f, 0f), new Vector3(1.0f, 1.0f, deckWidth + 1.4f), towerMat);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "CrossbeamMid",
                    new Vector3(px, 8.5f, 0f), new Vector3(0.8f, 0.8f, deckWidth + 1.0f), towerMat);

                // Stay cables
                for (int side = -1; side <= 1; side += 2)
                {
                    float zSide = side * (deckWidth * 0.5f + 0.3f);
                    CreateCable(bridge.transform, new Vector3(px, 14.5f, zSide), new Vector3(px - 6.5f, 0.8f, zSide), cableMat);
                    CreateCable(bridge.transform, new Vector3(px, 14.5f, zSide), new Vector3(px + 6.5f, 0.8f, zSide), cableMat);
                }
            }
        }

        private void CreateCable(Transform parent, Vector3 start, Vector3 end, Material mat)
        {
            Vector3 mid = (start + end) * 0.5f;
            float dist = Vector3.Distance(start, end);
            GameObject cable = ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, parent, "Cable", mid, new Vector3(0.10f, dist * 0.5f, 0.10f), mat);
            cable.transform.up = (end - start).normalized;
        }

        private void BuildStandardBridge(string name, Vector3 center, float width)
        {
            GameObject bridge = new GameObject(name);
            bridge.transform.SetParent(_riverRoot, false);
            bridge.transform.position = center;

            Material deckMat = ProceduralModelFactory.GetMaterial(new Color(0.26f, 0.27f, 0.30f), 0f, 0.25f);
            Material railMat = ProceduralModelFactory.GetMaterial(new Color(0.68f, 0.68f, 0.66f), 0f, 0.2f);

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "Deck",
                new Vector3(0f, 0.04f, 0f), new Vector3(26f, 0.25f, width), deckMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "ParapetN",
                new Vector3(0f, 0.7f, width * 0.5f - 0.2f), new Vector3(26f, 1.1f, 0.35f), railMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bridge.transform, "ParapetS",
                new Vector3(0f, 0.7f, -width * 0.5f + 0.2f), new Vector3(26f, 1.1f, 0.35f), railMat, true);
        }

        private void BuildRoadNetwork()
        {
            Material asphaltMat = ProceduralModelFactory.GetMaterial(new Color(0.18f, 0.19f, 0.21f), 0f, 0.22f);
            Material sidewalkMat = ProceduralModelFactory.GetMaterial(new Color(0.66f, 0.66f, 0.64f), 0f, 0.15f);
            Material stripeMat = ProceduralModelFactory.GetMaterial(new Color(0.95f, 0.92f, 0.80f), 0f, 0.3f);

            // East-West Avenues (skip river X = -85 where bridges handle crossing)
            float[] ewZ = { -120f, -40f, 40f, 120f };
            foreach (float z in ewZ)
            {
                // West of river (-192 to -97)
                CreateRoadSegment($"Road_EW_W_{z}", new Vector3(-144.5f, 0.02f, z), new Vector3(95f, 0.06f, 10f), true, asphaltMat, sidewalkMat, stripeMat);
                // East of river (-73 to +192)
                if (Mathf.Abs(z - (-40f)) < 1f)
                {
                    // Avenue at Z=-40 stops just east of river at X=-70 (connects via N-S roads)
                    CreateRoadSegment($"Road_EW_E_{z}", new Vector3(60f, 0.02f, z), new Vector3(264f, 0.06f, 10f), true, asphaltMat, sidewalkMat, stripeMat);
                }
                else
                {
                    CreateRoadSegment($"Road_EW_E_{z}", new Vector3(59.5f, 0.02f, z), new Vector3(265f, 0.06f, 10f), true, asphaltMat, sidewalkMat, stripeMat);
                }
            }

            // Southern Wildlife & Highway Road at Z = -170
            CreateRoadSegment("Road_South_Wildlife", new Vector3(-144.5f, 0.02f, -165f), new Vector3(95f, 0.06f, 9f), true, asphaltMat, sidewalkMat, stripeMat);
            CreateRoadSegment("Road_South_Highway", new Vector3(45f, 0.02f, -172f), new Vector3(230f, 0.06f, 10f), true, asphaltMat, sidewalkMat, stripeMat);

            // North-South Streets
            float[] nsX = { -120f, -40f, 40f, 120f };
            foreach (float x in nsX)
            {
                CreateRoadSegment($"Road_NS_{x}", new Vector3(x, 0.02f, -15f), new Vector3(10f, 0.06f, 340f), false, asphaltMat, sidewalkMat, stripeMat);
            }
        }

        private void CreateRoadSegment(string name, Vector3 pos, Vector3 size, bool eastWest, Material asphalt, Material sidewalk, Material stripe)
        {
            GameObject road = new GameObject(name);
            road.transform.SetParent(_roadsRoot, false);
            road.transform.position = pos;

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, "Asphalt", Vector3.zero, size, asphalt, true);

            // Sidewalks
            if (eastWest)
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, "SidewalkN", new Vector3(0f, 0.03f, size.z * 0.5f + 1.1f), new Vector3(size.x, 0.08f, 2.0f), sidewalk, true);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, "SidewalkS", new Vector3(0f, 0.03f, -size.z * 0.5f - 1.1f), new Vector3(size.x, 0.08f, 2.0f), sidewalk, true);
                int dashes = Mathf.FloorToInt(size.x / 10f);
                for (int i = 0; i < dashes; i++)
                {
                    float dx = -size.x * 0.5f + 5f + i * 10f;
                    ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, $"Dash_{i}", new Vector3(dx, 0.04f, 0f), new Vector3(4.5f, 0.02f, 0.3f), stripe);
                }
            }
            else
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, "SidewalkW", new Vector3(-size.x * 0.5f - 1.1f, 0.03f, 0f), new Vector3(2.0f, 0.08f, size.z), sidewalk, true);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, "SidewalkE", new Vector3(size.x * 0.5f + 1.1f, 0.03f, 0f), new Vector3(2.0f, 0.08f, size.z), sidewalk, true);
                int dashes = Mathf.FloorToInt(size.z / 10f);
                for (int i = 0; i < dashes; i++)
                {
                    float dz = -size.z * 0.5f + 5f + i * 10f;
                    ProceduralModelFactory.CreatePart(PrimitiveType.Cube, road.transform, $"Dash_{i}", new Vector3(0f, 0.04f, dz), new Vector3(0.3f, 0.02f, 4.5f), stripe);
                }
            }
        }

        private void BuildAllTwentyLocations(LocationManager locationManager, SafeZoneManager safeZoneManager)
        {
            if (locationManager == null) return;
            IReadOnlyList<CityLocation> locs = locationManager.AllLocations;

            for (int i = 0; i < locs.Count; i++)
            {
                CityLocation loc = locs[i];
                Transform locParent = CreateSubRoot(_locationsRoot, $"{i + 1:00}_{loc.DisplayName.Replace(" ", "")}");
                locParent.position = loc.Center;
                locationManager.RegisterZoneTransform(loc.Id, locParent);

                // Signboard placed near road-facing edge of each location
                Color signColor = GetZoneColor(loc.Zone);
                Vector3 signOffset = loc.Id == "suspension_bridge" ? new Vector3(-14f, 0f, 7.5f) : new Vector3(0f, 0f, -loc.Radius * 0.55f);
                ProceduralModelFactory.CreateLocationSignboard(_signageRoot, loc.Center + signOffset, loc.DisplayName, signColor);

                BuildLocationDetails(loc, locParent, safeZoneManager);
            }
        }

        private Color GetZoneColor(CityZoneType zone)
        {
            switch (zone)
            {
                case CityZoneType.Nature: return new Color(0.18f, 0.68f, 0.30f);
                case CityZoneType.Residential: return new Color(0.95f, 0.62f, 0.18f);
                case CityZoneType.Urban: return new Color(0.18f, 0.58f, 0.92f);
                case CityZoneType.PublicFacilities: return new Color(0.86f, 0.24f, 0.28f);
                default: return new Color(0.22f, 0.78f, 0.52f);
            }
        }

        private void BuildLocationDetails(CityLocation loc, Transform root, SafeZoneManager safeZoneManager)
        {
            switch (loc.Id)
            {
                case "dense_forest":
                    BuildDenseForest(root, loc.Center);
                    break;
                case "riverbank":
                    BuildRiverbank(root, loc.Center);
                    break;
                case "riverside_park":
                    BuildRiversidePark(root, loc.Center, safeZoneManager);
                    break;
                case "suspension_bridge":
                    // Bridge structure built in BuildRiverAndBridges; add checkpoint kiosk
                    BuildBuilding(root, new Vector3(-16f, 0f, -8f), new Vector3(3.5f, 3f, 3.5f), new Color(0.32f, 0.38f, 0.44f), "BridgeControlBooth");
                    break;
                case "residential_area":
                    BuildResidentialArea(root, loc.Center, safeZoneManager);
                    break;
                case "village_streets":
                    BuildVillageStreets(root, loc.Center);
                    break;
                case "government_school":
                    BuildGovernmentSchool(root, loc.Center, safeZoneManager);
                    break;
                case "college_campus":
                    BuildCollegeCampus(root, loc.Center, safeZoneManager);
                    break;
                case "shopping_market":
                    BuildShoppingMarket(root, loc.Center);
                    break;
                case "bus_terminal":
                    BuildBusTerminal(root, loc.Center, safeZoneManager);
                    break;
                case "railway_station":
                    BuildRailwayStation(root, loc.Center);
                    break;
                case "commercial_district":
                    BuildCommercialDistrict(root, loc.Center);
                    break;
                case "public_park":
                    BuildPublicPark(root, loc.Center);
                    break;
                case "city_hospital":
                    BuildCityHospital(root, loc.Center, safeZoneManager);
                    break;
                case "temple_area":
                    BuildTempleArea(root, loc.Center);
                    break;
                case "parking_zone":
                    BuildParkingZone(root, loc.Center);
                    break;
                case "chennai_zoo":
                    BuildChennaiZoo(root, loc.Center);
                    break;
                case "wildlife_rescue_enclosure":
                    BuildWildlifeRescueEnclosure(root, loc.Center);
                    break;
                case "industrial_area":
                    BuildIndustrialArea(root, loc.Center);
                    break;
                case "highway_junction":
                    BuildHighwayJunction(root, loc.Center);
                    break;
            }
        }

        private void BuildDenseForest(Transform root, Vector3 center)
        {
            Material bushMat = ProceduralModelFactory.GetMaterial(new Color(0.14f, 0.38f, 0.14f));
            Material rockMat = ProceduralModelFactory.GetMaterial(new Color(0.42f, 0.40f, 0.38f));

            // Forest trees arranged with clearings/trails so tiger can weave through
            for (int i = 0; i < 36; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float radius = 8f + (i % 7) * 4.2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                bool palm = (i % 4 == 0);
                ProceduralModelFactory.CreateTree(_propsRoot, center + offset, 0.9f + (i % 3) * 0.25f, palm);
            }

            for (int i = 0; i < 12; i++)
            {
                Vector3 off = new Vector3((i % 4 - 1.5f) * 11f, 0.6f, (i / 4 - 1f) * 12f);
                ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, root, $"Bush_{i}", off, new Vector3(2.4f, 1.4f, 2.4f), bushMat, true);
            }

            // Wooden forest watchtower
            BuildBuilding(root, new Vector3(0f, 0f, 0f), new Vector3(4.5f, 7f, 4.5f), new Color(0.42f, 0.28f, 0.16f), "ForestWatchtower");
            ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, root, "ForestBoulder", new Vector3(9f, 0.9f, -6f), new Vector3(3.2f, 2.0f, 2.8f), rockMat, true);
        }

        private void BuildRiverbank(Transform root, Vector3 center)
        {
            Material rockMat = ProceduralModelFactory.GetMaterial(new Color(0.48f, 0.46f, 0.42f));
            Material woodMat = ProceduralModelFactory.GetMaterial(new Color(0.46f, 0.31f, 0.18f));
            Material reedMat = ProceduralModelFactory.GetMaterial(new Color(0.24f, 0.50f, 0.22f));

            for (int i = -3; i <= 3; i++)
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, root, $"RiverRock_{i}", new Vector3(6f, 0.6f, i * 6.5f), new Vector3(2.4f, 1.4f, 2.0f), rockMat, true);
                ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, $"ReedCluster_{i}", new Vector3(9f, 0.9f, i * 5f + 2f), new Vector3(0.8f, 1.0f, 0.8f), reedMat);
            }
            // Wooden Jetty
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "WoodenJetty", new Vector3(8f, 0.3f, 0f), new Vector3(6.5f, 0.25f, 3.2f), woodMat, true);
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(-8f, 0f, -10f), 1.1f, true);
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(-10f, 0f, 12f), 1.1f, true);
        }

        private void BuildRiversidePark(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            Material lawnMat = ProceduralModelFactory.GetMaterial(new Color(0.24f, 0.58f, 0.24f));
            Material benchMat = ProceduralModelFactory.GetMaterial(new Color(0.46f, 0.30f, 0.16f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "ParkLawn", new Vector3(0f, 0.02f, 0f), new Vector3(44f, 0.05f, 44f), lawnMat, true);
            for (int i = -1; i <= 1; i++)
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, $"ParkBench_{i}", new Vector3(i * 10f, 0.45f, 8f), new Vector3(2.4f, 0.6f, 0.9f), benchMat, true);
                ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(i * 12f, 0f, -14f), 1.05f, false);
            }
            BuildBuilding(root, new Vector3(-10f, 0f, -6f), new Vector3(5f, 3.8f, 5f), new Color(0.82f, 0.76f, 0.66f), "ParkPergola");
            CreateSafeZonePad(center + new Vector3(-10f, 0f, 10f), "Riverside Park Shelter", safeZoneManager);
        }

        private void BuildResidentialArea(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            Color[] colors =
            {
                new Color(0.88f, 0.76f, 0.62f),
                new Color(0.76f, 0.84f, 0.88f),
                new Color(0.90f, 0.84f, 0.72f),
                new Color(0.82f, 0.70f, 0.66f)
            };
            Vector3[] offsets =
            {
                new Vector3(-14f, 0f, 16f),
                new Vector3(14f, 0f, 16f),
                new Vector3(-14f, 0f, -4f),
                new Vector3(14f, 0f, -4f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                BuildBuilding(root, offsets[i], new Vector3(12f, 11f + (i % 2) * 3f, 10f), colors[i], $"Apartment_{i + 1}", true);
            }
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(0f, 0f, 10f), 1f, true);
            CreateSafeZonePad(center + new Vector3(0f, 0f, 22f), "Residential Community Hall", safeZoneManager);
        }

        private void BuildVillageStreets(Transform root, Vector3 center)
        {
            Color[] houseColors =
            {
                new Color(0.92f, 0.86f, 0.72f),
                new Color(0.78f, 0.88f, 0.78f),
                new Color(0.90f, 0.78f, 0.72f),
                new Color(0.86f, 0.86f, 0.92f)
            };
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0) ? -12f : 12f;
                float z = (i < 2) ? 10f : -8f;
                BuildSlopedRoofHouse(root, new Vector3(x, 0f, z), new Vector3(8f, 4.2f, 7f), houseColors[i], $"VillageHouse_{i + 1}");
                ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(x * 1.4f, 0f, z + 6f), 1.1f, true);
            }
        }

        private void BuildGovernmentSchool(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            Material courtMat = ProceduralModelFactory.GetMaterial(new Color(0.72f, 0.52f, 0.36f));
            Material fenceMat = ProceduralModelFactory.GetMaterial(new Color(0.32f, 0.38f, 0.42f));
            Material metalMat = ProceduralModelFactory.GetMaterial(new Color(0.88f, 0.28f, 0.22f));

            // Courtyard & Playground surface
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "PlaygroundSurface", new Vector3(0f, 0.02f, -4f), new Vector3(38f, 0.05f, 34f), courtMat, true);

            // Main U-shaped Classroom Wings
            BuildBuilding(root, new Vector3(0f, 0f, 16f), new Vector3(26f, 6.5f, 8f), new Color(0.94f, 0.84f, 0.58f), "SchoolMainWing", true);
            BuildBuilding(root, new Vector3(-14f, 0f, 4f), new Vector3(7f, 5.5f, 14f), new Color(0.94f, 0.84f, 0.58f), "ClassroomWingWest", true);
            BuildBuilding(root, new Vector3(14f, 0f, 4f), new Vector3(7f, 5.5f, 14f), new Color(0.94f, 0.84f, 0.58f), "ClassroomWingEast", true);

            // Playground equipment (Swing frame & Slide)
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "SwingFrameTop", new Vector3(-4f, 3.2f, -6f), new Vector3(5f, 0.25f, 0.25f), metalMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "SwingPostL", new Vector3(-6.4f, 1.6f, -6f), new Vector3(0.2f, 1.6f, 0.2f), metalMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "SwingPostR", new Vector3(-1.6f, 1.6f, -6f), new Vector3(0.2f, 1.6f, 0.2f), metalMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "PlaygroundSlide", new Vector3(5f, 1.1f, -6f), new Vector3(1.6f, 2.2f, 3.6f), metalMat, true);

            // Flagpole in Assembly Courtyard
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "Flagpole", new Vector3(0f, 4f, 4f), new Vector3(0.15f, 4f, 0.15f), fenceMat, true);

            // School Safe Assembly Zone
            CreateSafeZonePad(center + new Vector3(0f, 0f, -15f), "School Assembly Safe Zone", safeZoneManager);
        }

        private void BuildCollegeCampus(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            Material lawnMat = ProceduralModelFactory.GetMaterial(new Color(0.22f, 0.54f, 0.24f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "CampusQuad", new Vector3(0f, 0.02f, 0f), new Vector3(44f, 0.05f, 44f), lawnMat, true);

            BuildBuilding(root, new Vector3(0f, 0f, 18f), new Vector3(28f, 12f, 10f), new Color(0.86f, 0.82f, 0.76f), "AcademicMainBlock", true);
            BuildBuilding(root, new Vector3(-16f, 0f, -2f), new Vector3(9f, 9f, 16f), new Color(0.82f, 0.76f, 0.70f), "LibraryBlock", true);
            BuildBuilding(root, new Vector3(16f, 0f, -2f), new Vector3(9f, 9f, 16f), new Color(0.82f, 0.76f, 0.70f), "EngineeringBlock", true);

            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(-6f, 0f, 2f), 1.1f, true);
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(6f, 0f, 2f), 1.1f, true);

            CreateSafeZonePad(center + new Vector3(0f, 0f, -16f), "College Auditorium Safe Zone", safeZoneManager);
        }

        private void BuildShoppingMarket(Transform root, Vector3 center)
        {
            Material plazaMat = ProceduralModelFactory.GetMaterial(new Color(0.56f, 0.54f, 0.50f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "MarketPlaza", new Vector3(0f, 0.02f, 0f), new Vector3(40f, 0.05f, 38f), plazaMat, true);

            Color[] awnings =
            {
                new Color(0.90f, 0.28f, 0.22f),
                new Color(0.20f, 0.62f, 0.84f),
                new Color(0.94f, 0.68f, 0.16f),
                new Color(0.24f, 0.68f, 0.36f)
            };

            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    Vector3 stallPos = new Vector3(-12f + col * 8f, 0f, row == 0 ? 10f : -8f);
                    BuildMarketStall(root, stallPos, awnings[(row * 4 + col) % awnings.Length], $"MarketStall_{row}_{col}");
                }
            }
        }

        private void BuildMarketStall(Transform root, Vector3 pos, Color awningColor, string name)
        {
            GameObject stall = new GameObject(name);
            stall.transform.SetParent(root, false);
            stall.transform.position = pos;

            Material counterMat = ProceduralModelFactory.GetMaterial(new Color(0.52f, 0.36f, 0.22f));
            Material awningMat = ProceduralModelFactory.GetMaterial(awningColor);

            GameObject baseBox = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, stall.transform, "Counter", new Vector3(0f, 0.7f, 0f), new Vector3(4.5f, 1.4f, 3.0f), counterMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, stall.transform, "Awning", new Vector3(0f, 2.8f, 0f), new Vector3(5.0f, 0.25f, 3.8f), awningMat, true, new Vector3(10f, 0f, 0f));
            AddNavObstacle(baseBox, Vector3.one);
        }

        private void BuildBusTerminal(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            Material concreteMat = ProceduralModelFactory.GetMaterial(new Color(0.46f, 0.47f, 0.49f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "TerminalApron", new Vector3(0f, 0.02f, 0f), new Vector3(42f, 0.05f, 40f), concreteMat, true);

            BuildBuilding(root, new Vector3(0f, 0f, 15f), new Vector3(24f, 4.8f, 8f), new Color(0.24f, 0.46f, 0.72f), "TerminalBuilding", true);

            // Chennai MTC buses parked in bays
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(-11f, 0f, -2f), 0f, new Color(0.86f, 0.22f, 0.18f), true);
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(0f, 0f, -2f), 0f, new Color(0.18f, 0.56f, 0.82f), true);
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(11f, 0f, -2f), 0f, new Color(0.86f, 0.22f, 0.18f), true);

            CreateSafeZonePad(center + new Vector3(16f, 0f, 14f), "Bus Terminal Safe Lounge", safeZoneManager);
        }

        private void BuildRailwayStation(Transform root, Vector3 center)
        {
            Material platformMat = ProceduralModelFactory.GetMaterial(new Color(0.55f, 0.52f, 0.48f));
            Material railMat = ProceduralModelFactory.GetMaterial(new Color(0.24f, 0.24f, 0.26f), 0.7f, 0.6f);
            Material trainMat = ProceduralModelFactory.GetMaterial(new Color(0.16f, 0.36f, 0.68f), 0.2f, 0.5f);

            BuildBuilding(root, new Vector3(-14f, 0f, 0f), new Vector3(10f, 10f, 28f), new Color(0.76f, 0.30f, 0.22f), "StationFacade", true);
            // Clock Tower
            BuildBuilding(root, new Vector3(-14f, 0f, 0f), new Vector3(5f, 17f, 5f), new Color(0.84f, 0.40f, 0.28f), "StationClockTower", true);

            // Platform & Track
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "Platform", new Vector3(-2f, 0.25f, 0f), new Vector3(8f, 0.5f, 34f), platformMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "Track1", new Vector3(6f, 0.08f, 0f), new Vector3(0.2f, 0.15f, 40f), railMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "Track2", new Vector3(8f, 0.08f, 0f), new Vector3(0.2f, 0.15f, 40f), railMat);

            // Stationary Express Coaches
            for (int c = -1; c <= 1; c++)
            {
                GameObject coach = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, $"TrainCoach_{c}", new Vector3(7f, 1.8f, c * 11f), new Vector3(3.1f, 3.3f, 9.8f), trainMat, true);
                AddNavObstacle(coach, Vector3.one);
            }
        }

        private void BuildCommercialDistrict(Transform root, Vector3 center)
        {
            BuildBuilding(root, new Vector3(-12f, 0f, 12f), new Vector3(12f, 22f, 12f), new Color(0.32f, 0.44f, 0.56f), "CommerceTowerA", true);
            BuildBuilding(root, new Vector3(12f, 0f, 12f), new Vector3(12f, 28f, 12f), new Color(0.28f, 0.38f, 0.48f), "CommerceTowerB", true);
            BuildBuilding(root, new Vector3(-12f, 0f, -12f), new Vector3(11f, 18f, 11f), new Color(0.46f, 0.52f, 0.58f), "CommercePlazaC", true);
            BuildBuilding(root, new Vector3(12f, 0f, -12f), new Vector3(11f, 16f, 11f), new Color(0.58f, 0.56f, 0.52f), "CommercePlazaD", true);
        }

        private void BuildPublicPark(Transform root, Vector3 center)
        {
            Material lawnMat = ProceduralModelFactory.GetMaterial(new Color(0.20f, 0.56f, 0.22f));
            Material stoneMat = ProceduralModelFactory.GetMaterial(new Color(0.75f, 0.74f, 0.70f));
            Material waterMat = ProceduralModelFactory.GetMaterial(new Color(0.16f, 0.64f, 0.86f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "PublicParkGrass", new Vector3(0f, 0.02f, 0f), new Vector3(44f, 0.05f, 44f), lawnMat, true);

            // Central Fountain
            GameObject fount = ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "FountainBasin", new Vector3(0f, 0.4f, 0f), new Vector3(6f, 0.4f, 6f), stoneMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "FountainWater", new Vector3(0f, 0.65f, 0f), new Vector3(5f, 0.2f, 5f), waterMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "FountainSpire", new Vector3(0f, 1.5f, 0f), new Vector3(1.1f, 1.2f, 1.1f), stoneMat);
            AddNavObstacle(fount, Vector3.one);

            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(Mathf.Cos(ang) * 16f, 0f, Mathf.Sin(ang) * 16f), 1.0f, i % 2 == 0);
            }
        }

        private void BuildCityHospital(Transform root, Vector3 center, SafeZoneManager safeZoneManager)
        {
            BuildBuilding(root, new Vector3(4f, 0f, 10f), new Vector3(24f, 14f, 14f), new Color(0.94f, 0.96f, 0.98f), "HospitalMainBuilding", true);

            // Red Cross Emblem on front wall
            Material redMat = ProceduralModelFactory.GetMaterial(new Color(0.90f, 0.14f, 0.14f), 0f, 0.4f, new Color(0.3f, 0f, 0f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "HospitalCrossH", new Vector3(4f, 9f, 2.9f), new Vector3(4.2f, 1.2f, 0.3f), redMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "HospitalCrossV", new Vector3(4f, 9f, 2.9f), new Vector3(1.2f, 4.2f, 0.3f), redMat);

            // Ambulances
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(-10f, 0f, -6f), 90f, Color.white, false, true);
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(-10f, 0f, -12f), 90f, Color.white, false, true);

            CreateSafeZonePad(center + new Vector3(-14f, 0f, 10f), "Hospital Emergency Safe Wing", safeZoneManager);
        }

        private void BuildTempleArea(Transform root, Vector3 center)
        {
            Material stoneMat = ProceduralModelFactory.GetMaterial(new Color(0.76f, 0.68f, 0.56f));
            Color gopuramColor = new Color(0.86f, 0.54f, 0.26f);
            Material gopuramMat = ProceduralModelFactory.GetMaterial(gopuramColor);
            Material tankWaterMat = ProceduralModelFactory.GetMaterial(new Color(0.14f, 0.54f, 0.62f));

            // Stepped Gopuram Tower
            BuildBuilding(root, new Vector3(0f, 0f, 12f), new Vector3(10f, 6f, 7f), gopuramColor, "TempleGopuramBase", true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "GopuramTier2", new Vector3(0f, 8f, 12f), new Vector3(7.5f, 4f, 5.2f), gopuramMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "GopuramTier3", new Vector3(0f, 11.5f, 12f), new Vector3(5.0f, 3f, 3.6f), gopuramMat);

            // Temple Tank (Kulam)
            GameObject tank = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "TempleTank", new Vector3(0f, 0.15f, -8f), new Vector3(14f, 0.4f, 12f), stoneMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "TempleTankWater", new Vector3(0f, 0.36f, -8f), new Vector3(12f, 0.1f, 10f), tankWaterMat);
            AddNavObstacle(tank, Vector3.one);
        }

        private void BuildParkingZone(Transform root, Vector3 center)
        {
            Material lotMat = ProceduralModelFactory.GetMaterial(new Color(0.24f, 0.25f, 0.27f));
            Material lineMat = ProceduralModelFactory.GetMaterial(new Color(0.95f, 0.85f, 0.20f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "ParkingAsphalt", new Vector3(0f, 0.02f, 0f), new Vector3(38f, 0.05f, 38f), lotMat, true);
            for (int i = -2; i <= 2; i++)
            {
                ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, $"BayLine_{i}", new Vector3(i * 6f, 0.05f, 0f), new Vector3(0.25f, 0.02f, 24f), lineMat);
            }

            Color[] carColors = { Color.white, new Color(0.75f, 0.18f, 0.18f), new Color(0.20f, 0.42f, 0.72f), new Color(0.85f, 0.72f, 0.18f) };
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + (i % 3) * 12f;
                float z = (i < 3) ? 8f : -8f;
                ProceduralModelFactory.CreateVehicle(_vehiclesRoot, center + new Vector3(x, 0f, z), 0f, carColors[i % carColors.Length]);
            }
            BuildBuilding(root, new Vector3(-16f, 0f, -15f), new Vector3(3.5f, 3f, 3.5f), new Color(0.22f, 0.50f, 0.68f), "ParkingBooth", true);
        }

        private void BuildChennaiZoo(Transform root, Vector3 center)
        {
            Material fenceMat = ProceduralModelFactory.GetMaterial(new Color(0.32f, 0.44f, 0.28f));
            BuildBuilding(root, new Vector3(-10f, 0f, 12f), new Vector3(7f, 4.5f, 6f), new Color(0.68f, 0.54f, 0.36f), "ZooTicketGate", true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "ZooArchTop", new Vector3(0f, 5.2f, 15f), new Vector3(12f, 1.4f, 1.2f), fenceMat);
            BuildBuilding(root, new Vector3(10f, 0f, -8f), new Vector3(8f, 3.5f, 8f), new Color(0.56f, 0.48f, 0.38f), "ZooAviary", true);
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(0f, 0f, -2f), 1.2f, false);
            ProceduralModelFactory.CreateTree(_propsRoot, center + new Vector3(-12f, 0f, -10f), 1.1f, true);
        }

        private void BuildWildlifeRescueEnclosure(Transform root, Vector3 center)
        {
            Material padMat = ProceduralModelFactory.GetMaterial(new Color(0.26f, 0.52f, 0.28f));
            Material fenceMat = ProceduralModelFactory.GetMaterial(new Color(0.22f, 0.58f, 0.34f), 0.3f, 0.5f);
            Material beaconMat = ProceduralModelFactory.GetMaterial(new Color(0.15f, 0.95f, 0.35f), 0f, 0.8f, new Color(0.10f, 0.80f, 0.25f));

            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "EnclosureGrass", new Vector3(0f, 0.03f, 0f), new Vector3(34f, 0.06f, 30f), padMat, true);

            // Fenced enclosure with wide open North Gate (facing road at Z = -157)
            CreateFenceWall(root, "EnclosureSouth", new Vector3(0f, 1.8f, -14f), new Vector3(34f, 3.6f, 0.8f), fenceMat);
            CreateFenceWall(root, "EnclosureWest", new Vector3(-17f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 28f), fenceMat);
            CreateFenceWall(root, "EnclosureEast", new Vector3(17f, 1.8f, 0f), new Vector3(0.8f, 3.6f, 28f), fenceMat);
            CreateFenceWall(root, "EnclosureNorthW", new Vector3(-11.5f, 1.8f, 14f), new Vector3(11f, 3.6f, 0.8f), fenceMat);
            CreateFenceWall(root, "EnclosureNorthE", new Vector3(11.5f, 1.8f, 14f), new Vector3(11f, 3.6f, 0.8f), fenceMat);

            // Gate Pillars with green rescue beacons
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "GatePostL", new Vector3(-5.8f, 2.5f, 14f), new Vector3(0.8f, 2.5f, 0.8f), fenceMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "GatePostR", new Vector3(5.8f, 2.5f, 14f), new Vector3(0.8f, 2.5f, 0.8f), fenceMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, root, "BeaconL", new Vector3(-5.8f, 5.4f, 14f), new Vector3(1.1f, 1.1f, 1.1f), beaconMat);
            ProceduralModelFactory.CreatePart(PrimitiveType.Sphere, root, "BeaconR", new Vector3(5.8f, 5.4f, 14f), new Vector3(1.1f, 1.1f, 1.1f), beaconMat);

            // Ranger Care Station inside corner
            BuildBuilding(root, new Vector3(-11f, 0f, -8f), new Vector3(6f, 3.5f, 5f), new Color(0.58f, 0.48f, 0.34f), "RangerCareCabin", true);

            // Rescue Target Trigger Zone inside the enclosure
            GameObject targetZone = new GameObject("RescueEnclosureTarget");
            targetZone.transform.SetParent(root, false);
            targetZone.transform.localPosition = new Vector3(0f, 1.5f, -1f);
            targetZone.tag = "RescueEnclosure";
            BoxCollider triggerCol = targetZone.AddComponent<BoxCollider>();
            triggerCol.isTrigger = true;
            triggerCol.size = new Vector3(24f, 5f, 20f);

            WildlifeEnclosureTarget = targetZone.transform;
        }

        private void CreateFenceWall(Transform root, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, name, pos, scale, mat, true);
            AddNavObstacle(wall, Vector3.one);
        }

        private void BuildIndustrialArea(Transform root, Vector3 center)
        {
            BuildBuilding(root, new Vector3(-10f, 0f, 8f), new Vector3(14f, 8f, 12f), new Color(0.45f, 0.48f, 0.52f), "WarehouseA", true);
            BuildBuilding(root, new Vector3(12f, 0f, -8f), new Vector3(14f, 8f, 12f), new Color(0.52f, 0.46f, 0.42f), "WarehouseB", true);

            Material stackMat = ProceduralModelFactory.GetMaterial(new Color(0.35f, 0.35f, 0.38f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "Smokestack1", new Vector3(-14f, 7f, -10f), new Vector3(1.6f, 7f, 1.6f), stackMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "Smokestack2", new Vector3(-10f, 7f, -10f), new Vector3(1.6f, 7f, 1.6f), stackMat, true);

            // Shipping Containers
            Material contRed = ProceduralModelFactory.GetMaterial(new Color(0.75f, 0.24f, 0.20f));
            Material contBlue = ProceduralModelFactory.GetMaterial(new Color(0.20f, 0.42f, 0.68f));
            GameObject c1 = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "Container1", new Vector3(12f, 1.5f, 10f), new Vector3(6f, 3f, 2.6f), contRed, true);
            GameObject c2 = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "Container2", new Vector3(12f, 1.5f, 14f), new Vector3(6f, 3f, 2.6f), contBlue, true);
            AddNavObstacle(c1, Vector3.one);
            AddNavObstacle(c2, Vector3.one);
        }

        private void BuildHighwayJunction(Transform root, Vector3 center)
        {
            Material roadMat = ProceduralModelFactory.GetMaterial(new Color(0.20f, 0.21f, 0.24f));
            Material islandMat = ProceduralModelFactory.GetMaterial(new Color(0.26f, 0.56f, 0.26f));

            // Roundabout Island
            GameObject island = ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "RoundaboutIsland", new Vector3(0f, 0.25f, 0f), new Vector3(12f, 0.25f, 12f), islandMat, true);
            AddNavObstacle(island, Vector3.one);

            // Highway Gantry Sign Frame
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "GantryPostL", new Vector3(-11f, 3.5f, -10f), new Vector3(0.4f, 3.5f, 0.4f), roadMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, root, "GantryPostR", new Vector3(11f, 3.5f, -10f), new Vector3(0.4f, 3.5f, 0.4f), roadMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, root, "GantryBeam", new Vector3(0f, 6.8f, -10f), new Vector3(23f, 1.4f, 0.5f), new Material(ProceduralModelFactory.GetMaterial(new Color(0.12f, 0.48f, 0.24f))));
        }

        private void BuildBuilding(Transform parent, Vector3 localPos, Vector3 size, Color wallColor, string name, bool addWindows = false)
        {
            GameObject bldg = new GameObject(name);
            bldg.transform.SetParent(parent, false);
            bldg.transform.localPosition = localPos;

            Material wallMat = ProceduralModelFactory.GetMaterial(wallColor, 0.05f, 0.25f);
            Material roofMat = ProceduralModelFactory.GetMaterial(wallColor * 0.65f, 0.05f, 0.2f);
            Material winMat = ProceduralModelFactory.GetMaterial(new Color(0.22f, 0.36f, 0.48f), 0.3f, 0.85f);

            GameObject body = ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bldg.transform, "Walls",
                new Vector3(0f, size.y * 0.5f, 0f), size, wallMat, true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bldg.transform, "RoofRim",
                new Vector3(0f, size.y + 0.2f, 0f), new Vector3(size.x + 0.4f, 0.4f, size.z + 0.4f), roofMat);

            if (addWindows && size.y >= 5f)
            {
                int floors = Mathf.Max(1, Mathf.FloorToInt(size.y / 4f));
                for (int f = 0; f < floors; f++)
                {
                    float y = 2.2f + f * 3.6f;
                    ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bldg.transform, $"WinFront_{f}",
                        new Vector3(0f, y, -size.z * 0.5f - 0.05f), new Vector3(size.x * 0.72f, 1.3f, 0.12f), winMat);
                    ProceduralModelFactory.CreatePart(PrimitiveType.Cube, bldg.transform, $"WinBack_{f}",
                        new Vector3(0f, y, size.z * 0.5f + 0.05f), new Vector3(size.x * 0.72f, 1.3f, 0.12f), winMat);
                }
            }

            AddNavObstacle(body, Vector3.one);
        }

        private void BuildSlopedRoofHouse(Transform parent, Vector3 localPos, Vector3 size, Color wallColor, string name)
        {
            BuildBuilding(parent, localPos, size, wallColor, name, false);
            Material tileMat = ProceduralModelFactory.GetMaterial(new Color(0.72f, 0.30f, 0.18f));
            ProceduralModelFactory.CreatePart(PrimitiveType.Cube, parent, $"{name}_Roof",
                localPos + new Vector3(0f, size.y + 0.7f, 0f), new Vector3(size.x + 0.8f, 1.1f, size.z + 0.8f), tileMat);
        }

        private void CreateSafeZonePad(Vector3 worldPos, string zoneName, SafeZoneManager safeZoneManager)
        {
            GameObject pad = new GameObject($"SafeZone_{zoneName}");
            pad.transform.SetParent(_safeZonesRoot, false);
            pad.transform.position = worldPos;
            pad.tag = "SafeZone";

            Material padMat = ProceduralModelFactory.GetMaterial(new Color(0.16f, 0.78f, 0.38f, 0.45f), 0f, 0.4f, new Color(0.05f, 0.35f, 0.12f), true);
            ProceduralModelFactory.CreatePart(PrimitiveType.Cylinder, pad.transform, "SafePadRing", new Vector3(0f, 0.06f, 0f), new Vector3(9f, 0.05f, 9f), padMat);

            SafeZonePoint sz = pad.AddComponent<SafeZonePoint>();
            sz.ZoneName = zoneName;
            sz.SafeRadius = 5.5f;
            CreatedSafeZones.Add(sz);

            if (safeZoneManager != null)
            {
                safeZoneManager.RegisterSafeZone(sz);
            }
        }

        private void BuildStreetLightsAndVehicles()
        {
            float[] roadLines = { -120f, -40f, 40f, 120f };
            foreach (float x in roadLines)
            {
                for (float z = -150f; z <= 150f; z += 50f)
                {
                    ProceduralModelFactory.CreateStreetLight(_propsRoot, new Vector3(x - 6.2f, 0f, z), 90f);
                }
            }

            // Ambient parked city vehicles along main roads (outside intersections)
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, new Vector3(-43.5f, 0f, 5f), 0f, new Color(0.88f, 0.72f, 0.16f)); // Taxi
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, new Vector3(43.5f, 0f, -5f), 180f, new Color(0.24f, 0.56f, 0.78f));
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, new Vector3(80f, 0f, 43.5f), 90f, new Color(0.78f, 0.22f, 0.22f));
            ProceduralModelFactory.CreateVehicle(_vehiclesRoot, new Vector3(80f, 0f, -43.5f), 270f, new Color(0.90f, 0.90f, 0.92f));
        }

        private void AddNavObstacle(GameObject target, Vector3 multiplier)
        {
            if (target == null) return;
            NavMeshObstacle obs = target.GetComponent<NavMeshObstacle>();
            if (obs == null) obs = target.AddComponent<NavMeshObstacle>();
            obs.carving = true;
            obs.size = multiplier;
        }

        public void BakeCityNavMesh()
        {
            _navMeshSurface = _envRoot.GetComponent<NavMeshSurface>();
            if (_navMeshSurface == null)
            {
                _navMeshSurface = _envRoot.gameObject.AddComponent<NavMeshSurface>();
            }
            _navMeshSurface.collectObjects = CollectObjects.Children;
            _navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            _navMeshSurface.BuildNavMesh();
        }
    }
}
