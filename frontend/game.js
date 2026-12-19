(function () {
  "use strict";

  const WORLD_HALF = 200;
  const GRID_STEP = 5;
  const GRID_N = Math.floor((WORLD_HALF * 2) / GRID_STEP); // 80x80

  const LOCATIONS = [
    { id: "dense_forest", name: "Dense Forest", zone: "Nature", x: -145, z: 125, r: 36, safe: false, desc: "Thick tropical woodland bordering the western riverbank." },
    { id: "riverbank", name: "Riverbank", zone: "Nature", x: -108, z: -20, r: 28, safe: false, desc: "Sandy shoreline along the Adyar-Cooum river channel." },
    { id: "riverside_park", name: "Riverside Park", zone: "Nature", x: -145, z: 40, r: 32, safe: true, desc: "Shaded riverside promenade leading onto the Suspension Bridge." },
    { id: "suspension_bridge", name: "Suspension Bridge", zone: "Nature", x: -85, z: 40, r: 24, safe: false, desc: "Main cable-stayed crossing linking the Nature Zone to Central Chennai." },
    { id: "residential_area", name: "Residential Area", zone: "Residential", x: -40, z: 135, r: 34, safe: true, desc: "Multi-story Chennai apartments and gated community courtyards." },
    { id: "village_streets", name: "Village Streets", zone: "Residential", x: -145, z: -105, r: 32, safe: false, desc: "Traditional tiled-roof lanes lined with coconut palms." },
    { id: "government_school", name: "Government School", zone: "Residential", x: 40, z: 135, r: 34, safe: true, desc: "Public school classrooms, assembly courtyard, and playground." },
    { id: "college_campus", name: "College Campus", zone: "Residential", x: 135, z: 135, r: 36, safe: true, desc: "University campus blocks, library hall, and student lawn." },
    { id: "shopping_market", name: "Shopping Market", zone: "Urban", x: -35, z: 40, r: 32, safe: false, desc: "Busy open-air bazaar with shaded stalls and shoppers." },
    { id: "bus_terminal", name: "Bus Terminal", zone: "Urban", x: 40, z: 40, r: 32, safe: true, desc: "Central MTC bus terminus with boarding bays and transit shelter." },
    { id: "railway_station", name: "Railway Station", zone: "Urban", x: 135, z: 40, r: 34, safe: false, desc: "Heritage clock-tower rail terminus with covered platforms." },
    { id: "commercial_district", name: "Commercial District", zone: "Urban", x: 40, z: -40, r: 34, safe: false, desc: "High-rise office towers, plazas, and busy intersections." },
    { id: "public_park", name: "Public Park", zone: "Public Facilities", x: -35, z: -40, r: 32, safe: false, desc: "Central civic park with fountain, gazebos, and walking trails." },
    { id: "city_hospital", name: "City Hospital", zone: "Public Facilities", x: 135, z: -40, r: 34, safe: true, desc: "Emergency medical center with ambulance bay and safe wing." },
    { id: "temple_area", name: "Temple Area", zone: "Public Facilities", x: -35, z: -125, r: 30, safe: false, desc: "Dravidian temple complex with gopuram tower and stepped tank." },
    { id: "parking_zone", name: "Parking Zone", zone: "Public Facilities", x: 135, z: -125, r: 30, safe: false, desc: "Multi-bay vehicle lot adjacent to the hospital and industrial road." },
    { id: "chennai_zoo", name: "Chennai Zoo", zone: "Wildlife", x: -145, z: -165, r: 30, safe: false, desc: "Zoological park grounds near the southern river crossing." },
    { id: "wildlife_rescue_enclosure", name: "Wildlife Rescue Enclosure", zone: "Wildlife", x: -35, z: -172, r: 26, safe: false, desc: "Secure forest department sanctuary — target destination for the tiger." },
    { id: "industrial_area", name: "Industrial Area", zone: "Wildlife", x: 40, z: -125, r: 30, safe: false, desc: "Warehouses, freight containers, and southern logistics yards." },
    { id: "highway_junction", name: "Highway Junction", zone: "Wildlife", x: 40, z: -176, r: 28, safe: false, desc: "Southern arterial roundabout and overpass interchange." }
  ];

  const ENCLOSURE = { x: -35, z: -172, r: 12 };
  const SAFE_ZONES = [
    { name: "Riverside Park Shelter", x: -155, z: 50, r: 6 },
    { name: "Residential Community Hall", x: -40, z: 157, r: 6 },
    { name: "School Assembly Safe Zone", x: 40, z: 120, r: 6.5 },
    { name: "College Auditorium Safe Zone", x: 135, z: 119, r: 6.5 },
    { name: "Bus Terminal Safe Lounge", x: 56, z: 54, r: 6 },
    { name: "Hospital Emergency Safe Wing", x: 121, z: -30, r: 6.5 }
  ];

  // --- STATE ---
  let scene, camera, renderer, droneCam, droneRT;
  let officer, tiger, drone;
  let officerRig, tigerRig, droneRig;
  let worldRouteLine;
  const obstacles = []; // { minX, maxX, minZ, maxZ, blockTiger, blockOfficer }
  const blockedGrid = new Uint8Array(GRID_N * GRID_N);
  const civilians = [];
  const warningLights = [];
  const barricades = [];
  const tigerTrail = [];
  let safeRoute = [];
  let initialRouteDist = 180;
  let remainingRouteDist = 180;

  const game = {
    state: "menu", // menu | playing | paused | won | lost
    mode: "challenge", // challenge | freeroam
    mapOpen: false,
    remainingSec: 180,
    elapsedSec: 0,
    panic: 0,
    peakPanic: 0,
    evacuated: 0,
    inDanger: 0,
    nearTiger: 0,
    droneActive: true,
    hasFix: true,
    lastKnownTiger: { x: -130, z: 95, dirX: 0, dirZ: 1 },
    lastFixTime: 0,
    trackedLocName: "Dense Forest",
    outcomeReason: "",
    lastTrailPos: { x: -130, z: 95 },
    routeTimer: 0,
    mapZoom: 1,
    mapPanX: 0,
    mapPanY: 0,
    selectedLoc: null
  };

  const keys = {};
  let camYaw = 0;
  let camPitch = 0.34;
  let draggingLook = false;
  let draggingMap = false;
  let lastMouse = { x: 0, y: 0 };

  // --- DOM ---
  const $ = (id) => document.getElementById(id);
  const miniCanvas = $("minimap-canvas");
  const miniCtx = miniCanvas.getContext("2d");
  const droneCanvas = $("drone-canvas");
  const droneCtx = droneCanvas.getContext("2d");
  const fullCanvas = $("fullmap-canvas");
  const fullCtx = fullCanvas.getContext("2d");

  // --- AUDIO ---
  let audioCtx = null;
  function playTone(freq1, freq2, dur) {
    try {
      if (!audioCtx) audioCtx = new (window.AudioContext || window.webkitAudioContext)();
      const osc = audioCtx.createOscillator();
      const gain = audioCtx.createGain();
      osc.type = "triangle";
      osc.frequency.setValueAtTime(freq1, audioCtx.currentTime);
      osc.frequency.linearRampToValueAtTime(freq2, audioCtx.currentTime + dur);
      gain.gain.setValueAtTime(0.12, audioCtx.currentTime);
      gain.gain.exponentialRampToValueAtTime(0.001, audioCtx.currentTime + dur);
      osc.connect(gain);
      gain.connect(audioCtx.destination);
      osc.start();
      osc.stop(audioCtx.currentTime + dur);
    } catch (_) {}
  }

  // --- INITIALIZATION ---
  function init() {
    if (typeof THREE === "undefined") {
      $("tool-toast").textContent = "Three.js failed to load.";
      return;
    }

    const canvas = $("game-canvas");
    renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    renderer.shadowMap.enabled = true;

    scene = new THREE.Scene();
    scene.background = new THREE.Color(0x9bc4e2);
    scene.fog = new THREE.Fog(0xaed0e8, 120, 390);

    camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.3, 460);
    droneCam = new THREE.PerspectiveCamera(54, 256 / 144, 0.5, 220);
    droneRT = new THREE.WebGLRenderTarget(256, 144);

    // Lighting
    scene.add(new THREE.HemisphereLight(0xcbe2f8, 0x45503b, 0.75));
    const sun = new THREE.DirectionalLight(0xfff3dd, 1.15);
    sun.position.set(110, 160, 90);
    sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048);
    sun.shadow.camera.left = -210;
    sun.shadow.camera.right = 210;
    sun.shadow.camera.top = 210;
    sun.shadow.camera.bottom = -210;
    sun.shadow.camera.far = 420;
    scene.add(sun);

    buildChennaiCity();
    buildNavGrid();
    spawnActors();
    setupEvents();

    window.addEventListener("resize", () => {
      camera.aspect = window.innerWidth / window.innerHeight;
      camera.updateProjectionMatrix();
      renderer.setSize(window.innerWidth, window.innerHeight);
    });

    requestAnimationFrame(loop);
  }

  // --- MATERIAL HELPERS ---
  const matCache = {};
  function getMat(hex, opts = {}) {
    const key = hex + JSON.stringify(opts);
    if (!matCache[key]) {
      matCache[key] = new THREE.MeshStandardMaterial({
        color: hex,
        roughness: opts.roughness ?? 0.75,
        metalness: opts.metalness ?? 0.08,
        emissive: opts.emissive ?? 0x000000,
        transparent: !!opts.transparent,
        opacity: opts.opacity ?? 1
      });
    }
    return matCache[key];
  }

  function addBox(parent, x, y, z, w, h, d, color, cast = true, collide = false) {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), getMat(color));
    mesh.position.set(x, y, z);
    mesh.castShadow = cast;
    mesh.receiveShadow = true;
    parent.add(mesh);
    if (collide) {
      obstacles.push({
        minX: x - w * 0.5 - 0.6,
        maxX: x + w * 0.5 + 0.6,
        minZ: z - d * 0.5 - 0.6,
        maxZ: z + d * 0.5 + 0.6,
        blockTiger: true,
        blockOfficer: true
      });
    }
    return mesh;
  }

  function addSignSprite(x, z, text, colorHex) {
    const c = document.createElement("canvas");
    c.width = 512;
    c.height = 112;
    const ctx = c.getContext("2d");
    ctx.fillStyle = "rgba(12, 18, 26, 0.92)";
    ctx.fillRect(0, 0, 512, 112);
    ctx.fillStyle = colorHex;
    ctx.fillRect(0, 0, 512, 14);
    ctx.fillStyle = "#ffffff";
    ctx.font = "bold 36px Segoe UI, Arial";
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(text.toUpperCase(), 256, 62);
    const tex = new THREE.CanvasTexture(c);
    const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex }));
    sp.position.set(x, 8.5, z);
    sp.scale.set(16, 3.5, 1);
    scene.add(sp);
  }

  function buildChennaiCity() {
    const city = new THREE.Group();
    scene.add(city);

    // West nature grass & East urban base
    addBox(city, -142, -0.5, 0, 114, 1, 410, 0x4f6d3c, false);
    addBox(city, 62, -0.5, 0, 292, 1, 410, 0x676b66, false);

    // River at X = -85
    const water = new THREE.Mesh(
      new THREE.BoxGeometry(16, 0.4, 406),
      getMat(0x1b719e, { roughness: 0.2, transparent: true, opacity: 0.85 })
    );
    water.position.set(-85, -0.22, 0);
    city.add(water);
    // Block river except bridges at Z = -120, 40, 120
    [[-198, -128], [-112, 31], [49, 112], [128, 198]].forEach(([z1, z2]) => {
      obstacles.push({ minX: -94, maxX: -76, minZ: z1, maxZ: z2, blockTiger: true, blockOfficer: true });
    });

    // Roads
    [-120, -40, 40, 120].forEach((z) => {
      addBox(city, -144.5, 0.03, z, 95, 0.08, 10, 0x2a2d32, false);
      addBox(city, 60, 0.03, z, 266, 0.08, 10, 0x2a2d32, false);
    });
    addBox(city, -144.5, 0.03, -165, 95, 0.08, 9, 0x2a2d32, false);
    addBox(city, 45, 0.03, -172, 230, 0.08, 10, 0x2a2d32, false);
    [-120, -40, 40, 120].forEach((x) => {
      addBox(city, x, 0.035, -15, 10, 0.08, 340, 0x2a2d32, false);
    });

    // 3 Bridges
    [120, -120].forEach((bz) => {
      addBox(city, -85, 0.06, bz, 26, 0.2, 11, 0x3b3f47, false);
      addBox(city, -85, 0.7, bz + 5.2, 26, 1.0, 0.4, 0x9aa0a6, true);
      addBox(city, -85, 0.7, bz - 5.2, 26, 1.0, 0.4, 0x9aa0a6, true);
    });
    // Suspension Bridge at (-85, 40)
    addBox(city, -85, 0.06, 40, 28, 0.22, 12, 0x363a42, false);
    [-7.5, 7.5].forEach((px) => {
      addBox(city, -85 + px, 7.5, 46.2, 1.1, 15, 1.1, 0xd85328, true);
      addBox(city, -85 + px, 7.5, 33.8, 1.1, 15, 1.1, 0xd85328, true);
      addBox(city, -85 + px, 14.2, 40, 1.0, 1.0, 13.4, 0xd85328, true);
    });

    // Trees in Dense Forest, Riverside Park, Public Park, Zoo
    for (let i = 0; i < 34; i++) {
      const a = i * 2.399;
      const r = 8 + (i % 7) * 4.2;
      addTree(city, -145 + Math.cos(a) * r, 125 + Math.sin(a) * r);
    }
    for (let i = 0; i < 8; i++) {
      const a = (i * Math.PI) / 4;
      addTree(city, -35 + Math.cos(a) * 16, -40 + Math.sin(a) * 16);
    }

    // Location structures & labels
    const zoneColor = {
      Nature: "#36c963",
      Residential: "#f29f2e",
      Urban: "#3399f0",
      "Public Facilities": "#e3464b",
      Wildlife: "#35d48f"
    };
    LOCATIONS.forEach((l) => addSignSprite(l.x, l.z - l.r * 0.45, l.name, zoneColor[l.zone]));

    // Residential Area & Village Streets
    addBox(city, -54, 6, 151, 12, 12, 10, 0xe0c49e, true, true);
    addBox(city, -26, 7, 151, 12, 14, 10, 0xc3d6de, true, true);
    addBox(city, -54, 5, 131, 12, 10, 10, 0xe5d6b8, true, true);
    addBox(city, -157, 2.2, -95, 8, 4.4, 7, 0xeadbbc, true, true);
    addBox(city, -133, 2.2, -113, 8, 4.4, 7, 0xd8c2b2, true, true);

    // Government School + playground
    addBox(city, 40, 0.05, 131, 38, 0.06, 34, 0xb8845c, false);
    addBox(city, 40, 3.2, 151, 26, 6.4, 8, 0xf0d693, true, true);
    addBox(city, 26, 2.8, 139, 7, 5.6, 14, 0xf0d693, true, true);
    addBox(city, 54, 2.8, 139, 7, 5.6, 14, 0xf0d693, true, true);

    // College Campus
    addBox(city, 135, 0.05, 135, 44, 0.06, 44, 0x3b8a3e, false);
    addBox(city, 135, 6, 153, 28, 12, 10, 0xdcd5cb, true, true);
    addBox(city, 119, 4.5, 133, 9, 9, 16, 0xd1c2b2, true, true);
    addBox(city, 151, 4.5, 133, 9, 9, 16, 0xd1c2b2, true, true);

    // Shopping Market stalls
    const stallColors = [0xe54738, 0x339ed6, 0xf0ad29, 0x3dae5c];
    for (let r = 0; r < 2; r++) {
      for (let c = 0; c < 4; c++) {
        const sx = -47 + c * 8;
        const sz = r === 0 ? 50 : 32;
        addBox(city, sx, 0.7, sz, 4.5, 1.4, 3, 0x855c38, true, true);
        addBox(city, sx, 2.7, sz, 5, 0.25, 3.8, stallColors[(r * 4 + c) % 4], true, false);
      }
    }

    // Bus Terminal & Railway Station & Commercial
    addBox(city, 40, 2.4, 55, 24, 4.8, 8, 0x3d75b8, true, true);
    addBox(city, 29, 1.5, 38, 2.4, 3, 8, 0xd9382e, true, true);
    addBox(city, 40, 1.5, 38, 2.4, 3, 8, 0x2e8fd1, true, true);
    addBox(city, 121, 5, 40, 10, 10, 28, 0xc24d38, true, true);
    addBox(city, 121, 8.5, 40, 5, 17, 5, 0xd66647, true, false);
    addBox(city, 142, 1.8, 40, 3.1, 3.3, 28, 0x295cad, true, true);
    addBox(city, 28, 11, -28, 12, 22, 12, 0x52708f, true, true);
    addBox(city, 52, 14, -28, 12, 28, 12, 0x47617a, true, true);
    addBox(city, 28, 9, -52, 11, 18, 11, 0x758594, true, true);

    // City Hospital, Temple, Parking, Industrial, Zoo, Highway
    addBox(city, 139, 7, -30, 24, 14, 14, 0xf0f4f8, true, true);
    addBox(city, 139, 9, -37.2, 4.5, 1.3, 0.3, 0xe62424, false);
    addBox(city, 139, 9, -37.2, 1.3, 4.5, 0.3, 0xe62424, false);
    addBox(city, -35, 3, -113, 10, 6, 7, 0xdb8a42, true, true);
    addBox(city, -35, 8, -113, 7, 4, 5, 0xdb8a42, true, false);
    addBox(city, -35, 0.25, -133, 13, 0.5, 11, 0x248aa0, true, true);
    addBox(city, 30, 4, -117, 14, 8, 12, 0x737a85, true, true);
    addBox(city, 52, 4, -133, 14, 8, 12, 0x85756b, true, true);
    addBox(city, -155, 2.2, -153, 7, 4.4, 6, 0xad8a5c, true, true);
    addBox(city, 40, 0.3, -176, 12, 0.6, 12, 0x428f42, false, true);

    // Wildlife Rescue Enclosure (-35, -172) with open North gate
    addBox(city, -35, 0.05, -172, 34, 0.08, 30, 0x428547, false);
    addBox(city, -35, 1.8, -186, 34, 3.6, 0.8, 0x389457, true, true);
    addBox(city, -52, 1.8, -172, 0.8, 3.6, 28, 0x389457, true, true);
    addBox(city, -18, 1.8, -172, 0.8, 3.6, 28, 0x389457, true, true);
    addBox(city, -46.5, 1.8, -158, 11, 3.6, 0.8, 0x389457, true, true);
    addBox(city, -23.5, 1.8, -158, 11, 3.6, 0.8, 0x389457, true, true);
    const beaconMat = getMat(0x26f259, { emissive: 0x19cc40 });
    [-40.8, -29.2].forEach((bx) => {
      const b = new THREE.Mesh(new THREE.SphereGeometry(0.75, 12, 12), beaconMat);
      b.position.set(bx, 5.2, -158);
      city.add(b);
    });

    // Safe Zone Ground Rings
    SAFE_ZONES.forEach((sz) => {
      const ring = new THREE.Mesh(
        new THREE.CylinderGeometry(sz.r, sz.r, 0.08, 24),
        getMat(0x29c761, { transparent: true, opacity: 0.45, emissive: 0x0d5924 })
      );
      ring.position.set(sz.x, 0.06, sz.z);
      city.add(ring);
    });

    // Dynamic 3D World Green Route Line
    const routeGeo = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(0, 0.3, 0), new THREE.Vector3(0, 0.3, 1)]);
    worldRouteLine = new THREE.Line(routeGeo, new THREE.LineBasicMaterial({ color: 0x26f266 }));
    scene.add(worldRouteLine);
  }

  function addTree(parent, x, z) {
    const trunk = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.42, 4, 8), getMat(0x5c3d24));
    trunk.position.set(x, 2, z);
    trunk.castShadow = true;
    parent.add(trunk);
    const crown = new THREE.Mesh(new THREE.SphereGeometry(2.2, 10, 10), getMat(0x1f6b29));
    crown.position.set(x, 5.1, z);
    crown.castShadow = true;
    parent.add(crown);
    obstacles.push({ minX: x - 0.6, maxX: x + 0.6, minZ: z - 0.6, maxZ: z + 0.6, blockTiger: true, blockOfficer: true });
  }

  // --- A* GRID PATHFINDER ---
  function worldToGrid(x, z) {
    const gx = Math.max(0, Math.min(GRID_N - 1, Math.floor((x + WORLD_HALF) / GRID_STEP)));
    const gz = Math.max(0, Math.min(GRID_N - 1, Math.floor((z + WORLD_HALF) / GRID_STEP)));
    return [gx, gz];
  }
  function gridToWorld(gx, gz) {
    return { x: -WORLD_HALF + (gx + 0.5) * GRID_STEP, z: -WORLD_HALF + (gz + 0.5) * GRID_STEP };
  }
  function buildNavGrid() {
    blockedGrid.fill(0);
    for (let gz = 0; gz < GRID_N; gz++) {
      for (let gx = 0; gx < GRID_N; gx++) {
        const w = gridToWorld(gx, gz);
        for (let i = 0; i < obstacles.length; i++) {
          const o = obstacles[i];
          if (w.x >= o.minX && w.x <= o.maxX && w.z >= o.minZ && w.z <= o.maxZ) {
            blockedGrid[gz * GRID_N + gx] = 1;
            break;
          }
        }
      }
    }
  }
  function findNearestFreeCell(gx, gz) {
    if (!blockedGrid[gz * GRID_N + gx]) return [gx, gz];
    for (let r = 1; r <= 6; r++) {
      for (let dz = -r; dz <= r; dz++) {
        for (let dx = -r; dx <= r; dx++) {
          const nx = gx + dx, nz = gz + dz;
          if (nx >= 0 && nx < GRID_N && nz >= 0 && nz < GRID_N && !blockedGrid[nz * GRID_N + nx]) {
            return [nx, nz];
          }
        }
      }
    }
    return [gx, gz];
  }

  function findPathAStar(sx, sz, tx, tz, avoidCivilians = false) {
    const [sgx0, sgz0] = worldToGrid(sx, sz);
    const [tgx0, tgz0] = worldToGrid(tx, tz);
    const [sgx, sgz] = findNearestFreeCell(sgx0, sgz0);
    const [tgx, tgz] = findNearestFreeCell(tgx0, tgz0);

    const size = GRID_N * GRID_N;
    const gScore = new Float32Array(size).fill(1e9);
    const cameFrom = new Int32Array(size).fill(-1);
    const closed = new Uint8Array(size);
    const startIdx = sgz * GRID_N + sgx;
    const goalIdx = tgz * GRID_N + tgx;
    gScore[startIdx] = 0;

    // Danger penalty grid when computing safe route
    let dangerCells = null;
    if (avoidCivilians && civilians.length > 0) {
      dangerCells = [];
      for (let i = 0; i < civilians.length; i++) {
        if (!civilians[i].safe) dangerCells.push({ x: civilians[i].mesh.position.x, z: civilians[i].mesh.position.z });
      }
    }

    const open = [{ idx: startIdx, f: Math.hypot(tgx - sgx, tgz - sgz) }];
    const dirs = [[1, 0, 1], [-1, 0, 1], [0, 1, 1], [0, -1, 1], [1, 1, 1.41], [-1, 1, 1.41], [1, -1, 1.41], [-1, -1, 1.41]];

    let iter = 0;
    while (open.length > 0 && iter++ < 4000) {
      let bestPos = 0;
      for (let i = 1; i < open.length; i++) {
        if (open[i].f < open[bestPos].f) bestPos = i;
      }
      const cur = open.splice(bestPos, 1)[0].idx;
      if (cur === goalIdx) {
        const path = [];
        let p = cur;
        while (p !== -1) {
          const px = p % GRID_N, pz = Math.floor(p / GRID_N);
          path.push(gridToWorld(px, pz));
          p = cameFrom[p];
        }
        path.reverse();
        path[path.length - 1] = { x: tx, z: tz };
        return path;
      }
      closed[cur] = 1;
      const cx = cur % GRID_N, cz = Math.floor(cur / GRID_N);

      for (let d = 0; d < 8; d++) {
        const nx = cx + dirs[d][0], nz = cz + dirs[d][1];
        if (nx < 0 || nx >= GRID_N || nz < 0 || nz >= GRID_N) continue;
        const nIdx = nz * GRID_N + nx;
        if (closed[nIdx] || blockedGrid[nIdx]) continue;

        let extraCost = 0;
        if (dangerCells) {
          const wp = gridToWorld(nx, nz);
          for (let c = 0; c < dangerCells.length; c++) {
            const dx = wp.x - dangerCells[c].x, dz = wp.z - dangerCells[c].z;
            if (dx * dx + dz * dz < 400) { extraCost += 4.5; break; }
          }
        }

        const tentative = gScore[cur] + dirs[d][2] + extraCost;
        if (tentative < gScore[nIdx]) {
          cameFrom[nIdx] = cur;
          gScore[nIdx] = tentative;
          const h = Math.hypot(tgx - nx, tgz - nz);
          open.push({ idx: nIdx, f: tentative + h });
        }
      }
    }
    return [{ x: sx, z: sz }, { x: tx, z: tz }];
  }

  // --- ACTORS ---
  function spawnActors() {
    // 1. Forest Rescue Officer in Khaki Uniform
    officer = new THREE.Group();
    officer.position.set(-35, 0, -142);
    officerRig = buildHumanoid(officer, 0xb89c66, 0x385c33, 0x735933);
    scene.add(officer);

    // 2. Articulated 3D Bengal Tiger
    tiger = new THREE.Group();
    tiger.position.set(-130, 0, 95);
    tigerRig = buildTigerMesh(tiger);
    scene.add(tiger);
    tigerTrail.push({ x: -130, z: 95 });
    tiger.ai = {
      path: [],
      pathIdx: 0,
      state: "walking", // walking | running | resting | guided
      restTimer: 0,
      reactCooldown: 0,
      lastLocId: "",
      gaitTime: 0
    };
    pickTigerDestination();

    // 3. Quadcopter Drone
    drone = new THREE.Group();
    drone.position.set(-125, 24, 95);
    droneRig = buildDroneMesh(drone);
    scene.add(drone);

    // 4. Civilians across populated Chennai locations
    const civSpawns = [
      ["government_school", 0xf2f4f8, 5],
      ["government_school", 0x943d7a, 2],
      ["college_campus", 0x2e9ec7, 5],
      ["residential_area", 0x529e66, 4],
      ["village_streets", 0x4ca168, 3],
      ["shopping_market", 0xe6a633, 3],
      ["shopping_market", 0xcc5c52, 3],
      ["bus_terminal", 0xcc5c52, 3],
      ["railway_station", 0x4d80cc, 3],
      ["commercial_district", 0xd47a42, 3],
      ["public_park", 0x52b86d, 3],
      ["city_hospital", 0xf5f8fc, 3],
      ["temple_area", 0xe08d3c, 2]
    ];
    civSpawns.forEach(([locId, shirt, count]) => {
      const loc = LOCATIONS.find((l) => l.id === locId);
      if (!loc) return;
      for (let i = 0; i < count; i++) {
        const g = new THREE.Group();
        const ox = loc.x + (Math.random() - 0.5) * 18;
        const oz = loc.z + (Math.random() - 0.5) * 18;
        g.position.set(ox, 0, oz);
        const rig = buildHumanoid(g, shirt, 0x2e333d, null);
        scene.add(g);
        civilians.push({
          mesh: g,
          rig,
          homeX: loc.x,
          homeZ: loc.z,
          targetX: ox,
          targetZ: oz,
          state: "patrol", // patrol | danger | safe
          safe: false,
          assignedSafe: null,
          animTime: Math.random() * 6
        });
      }
    });

    recalculateSafeRoute();
  }

  function buildHumanoid(parent, shirtHex, pantsHex, hatHex) {
    const legL = new THREE.Group(); legL.position.set(-0.14, 0.82, 0);
    const legR = new THREE.Group(); legR.position.set(0.14, 0.82, 0);
    const lMesh = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.8, 0.18), getMat(pantsHex));
    lMesh.position.y = -0.4; lMesh.castShadow = true; legL.add(lMesh);
    const rMesh = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.8, 0.18), getMat(pantsHex));
    rMesh.position.y = -0.4; rMesh.castShadow = true; legR.add(rMesh);
    parent.add(legL, legR);

    const torso = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.65, 0.26), getMat(shirtHex));
    torso.position.y = 1.18; torso.castShadow = true;
    parent.add(torso);

    const armL = new THREE.Group(); armL.position.set(-0.33, 1.45, 0);
    const armR = new THREE.Group(); armR.position.set(0.33, 1.45, 0);
    const alM = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.56, 0.14), getMat(shirtHex));
    alM.position.y = -0.28; armL.add(alM);
    const arM = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.56, 0.14), getMat(shirtHex));
    arM.position.y = -0.28; armR.add(arM);
    parent.add(armL, armR);

    const head = new THREE.Mesh(new THREE.SphereGeometry(0.18, 10, 10), getMat(0xa8734f));
    head.position.y = 1.68; head.castShadow = true;
    parent.add(head);

    if (hatHex !== null) {
      const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.28, 0.28, 0.04, 12), getMat(hatHex));
      brim.position.y = 1.82;
      const crown = new THREE.Mesh(new THREE.CylinderGeometry(0.17, 0.19, 0.16, 12), getMat(hatHex));
      crown.position.y = 1.9;
      parent.add(brim, crown);
    }
    return { legL, legR, armL, armR };
  }

  function buildTigerMesh(parent) {
    const body = new THREE.Group();
    body.position.y = 0.78;
    parent.add(body);
    const coat = getMat(0xeb7a1a);
    const stripe = getMat(0x1b1714);
    const belly = getMat(0xf5e6cc);

    const torso = new THREE.Mesh(new THREE.BoxGeometry(0.75, 0.65, 1.75), coat);
    torso.castShadow = true;
    body.add(torso);
    for (let i = -2; i <= 2; i++) {
      const st = new THREE.Mesh(new THREE.BoxGeometry(0.78, 0.36, 0.10), stripe);
      st.position.set(0, 0.16, i * 0.32);
      body.add(st);
    }
    const head = new THREE.Group();
    head.position.set(0, 0.24, 1.0);
    const cranium = new THREE.Mesh(new THREE.BoxGeometry(0.52, 0.46, 0.52), coat);
    const muzzle = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.22, 0.26), belly);
    muzzle.position.set(0, -0.08, 0.32);
    head.add(cranium, muzzle);
    body.add(head);

    const tail = new THREE.Group();
    tail.position.set(0, 0.1, -0.88);
    const tMesh = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.9, 8), coat);
    tMesh.rotation.x = Math.PI * 0.35;
    tMesh.position.z = -0.35;
    tail.add(tMesh);
    body.add(tail);

    const legs = [];
    [[-0.26, 0.58], [0.26, 0.58], [-0.26, -0.58], [0.26, -0.58]].forEach(([lx, lz]) => {
      const lg = new THREE.Group();
      lg.position.set(lx, -0.1, lz);
      const lm = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.68, 0.2), coat);
      lm.position.y = -0.34; lm.castShadow = true;
      lg.add(lm);
      body.add(lg);
      legs.push(lg);
    });
    return { body, head, tail, legs };
  }

  function buildDroneMesh(parent) {
    const hull = new THREE.Mesh(new THREE.BoxGeometry(1.0, 0.25, 1.2), getMat(0x28303d, { metalness: 0.5 }));
    parent.add(hull);
    const rotors = [];
    [[-0.8, 0.8], [0.8, 0.8], [-0.8, -0.8], [0.8, -0.8]].forEach(([rx, rz]) => {
      const rot = new THREE.Mesh(new THREE.BoxGeometry(0.95, 0.03, 0.12), getMat(0x22d3ee, { emissive: 0x0ea5e9 }));
      rot.position.set(rx, 0.18, rz);
      parent.add(rot);
      rotors.push(rot);
    });
    const cone = new THREE.Mesh(
      new THREE.ConeGeometry(4.5, 14, 16, 1, true),
      getMat(0x22d3ee, { transparent: true, opacity: 0.18, emissive: 0x0ea5e9 })
    );
    cone.position.y = -7.2;
    parent.add(cone);
    return { rotors, cone };
  }

  // --- TIGER AI ---
  function pickTigerDestination() {
    const candidates = LOCATIONS.filter((l) => l.id !== "wildlife_rescue_enclosure" && l.id !== tiger.ai.lastLocId);
    const pick = candidates[Math.floor(Math.random() * candidates.length)];
    tiger.ai.lastLocId = pick.id;
    const tx = pick.x + (Math.random() - 0.5) * 14;
    const tz = pick.z + (Math.random() - 0.5) * 14;
    tiger.ai.path = findPathAStar(tiger.position.x, tiger.position.z, tx, tz, false);
    tiger.ai.pathIdx = 0;
    tiger.ai.state = pick.zone === "Urban" || Math.random() < 0.45 ? "running" : "walking";
  }

  function steerTigerAway(fromX, fromZ) {
    const dx = tiger.position.x - fromX;
    const dz = tiger.position.z - fromZ;
    const dLen = Math.hypot(dx, dz) || 1;
    const ex = ENCLOSURE.x - tiger.position.x;
    const ez = ENCLOSURE.z - tiger.position.z;
    const eLen = Math.hypot(ex, ez) || 1;
    const bias = eLen < 70 ? 0.72 : 0.48;
    const vx = (dx / dLen) * (1 - bias) + (ex / eLen) * bias;
    const vz = (dz / dLen) * (1 - bias) + (ez / eLen) * bias;
    const vLen = Math.hypot(vx, vz) || 1;
    const tx = Math.max(-188, Math.min(188, tiger.position.x + (vx / vLen) * 34));
    const tz = Math.max(-188, Math.min(188, tiger.position.z + (vz / vLen) * 34));
    tiger.ai.path = findPathAStar(tiger.position.x, tiger.position.z, tx, tz, false);
    tiger.ai.pathIdx = 0;
    tiger.ai.state = "guided";
  }

  function updateTiger(dt) {
    if (tiger.ai.reactCooldown > 0) tiger.ai.reactCooldown -= dt;

    // Check warning lights & officer proximity
    if (tiger.ai.reactCooldown <= 0) {
      for (let i = 0; i < warningLights.length; i++) {
        const wl = warningLights[i];
        if (Math.hypot(tiger.position.x - wl.x, tiger.position.z - wl.z) < 19) {
          steerTigerAway(wl.x, wl.z);
          tiger.ai.reactCooldown = 2.4;
          playTone(110, 85, 0.28);
          break;
        }
      }
      if (tiger.ai.reactCooldown <= 0 && Math.hypot(tiger.position.x - officer.position.x, tiger.position.z - officer.position.z) < 11) {
        steerTigerAway(officer.position.x, officer.position.z);
        tiger.ai.reactCooldown = 2.6;
      }
    }

    if (tiger.ai.state === "resting") {
      tiger.ai.restTimer -= dt;
      tigerRig.body.position.y = THREE.MathUtils.lerp(tigerRig.body.position.y, 0.44, dt * 5);
      tigerRig.head.rotation.y = Math.sin(game.elapsedSec * 1.5) * 0.35;
      if (tiger.ai.restTimer <= 0) pickTigerDestination();
      return;
    }

    tigerRig.body.position.y = THREE.MathUtils.lerp(tigerRig.body.position.y, 0.78, dt * 8);
    const speed = tiger.ai.state === "running" ? 8.8 : (tiger.ai.state === "guided" ? 7.8 : 4.8);
    const wp = tiger.ai.path[tiger.ai.pathIdx];
    if (!wp) {
      if (Math.random() < 0.35) {
        tiger.ai.state = "resting";
        tiger.ai.restTimer = 2.2 + Math.random() * 2.5;
      } else {
        pickTigerDestination();
      }
      return;
    }

    const dx = wp.x - tiger.position.x;
    const dz = wp.z - tiger.position.z;
    const dist = Math.hypot(dx, dz);
    if (dist < 1.8) {
      tiger.ai.pathIdx++;
    } else {
      const step = Math.min(dist, speed * dt);
      tiger.position.x += (dx / dist) * step;
      tiger.position.z += (dz / dist) * step;
      tiger.rotation.y = Math.atan2(dx, dz);

      tiger.ai.gaitTime += dt * (speed > 6.5 ? 12 : 7.5);
      const a = Math.sin(tiger.ai.gaitTime) * 0.65;
      tigerRig.legs[0].rotation.x = a;
      tigerRig.legs[3].rotation.x = a;
      tigerRig.legs[1].rotation.x = -a;
      tigerRig.legs[2].rotation.x = -a;
      tigerRig.tail.rotation.y = Math.sin(game.elapsedSec * 4) * 0.35;
    }

    // Record trail
    if (Math.hypot(tiger.position.x - game.lastTrailPos.x, tiger.position.z - game.lastTrailPos.z) >= 4) {
      game.lastTrailPos = { x: tiger.position.x, z: tiger.position.z };
      tigerTrail.push({ x: tiger.position.x, z: tiger.position.z });
      if (tigerTrail.length > 220) tigerTrail.shift();
    }

    // Win check: Wildlife Rescue Enclosure
    if (Math.hypot(tiger.position.x - ENCLOSURE.x, tiger.position.z - ENCLOSURE.z) <= ENCLOSURE.r) {
      endGame(true, "Tiger safely guided into the Wildlife Rescue Enclosure!");
    }
  }

  // --- OFFICER MOVEMENT & CAMERA ---
  function moveWithCollisions(pos, dx, dz, isTiger = false) {
    let nx = Math.max(-193, Math.min(193, pos.x + dx));
    let nz = Math.max(-193, Math.min(193, pos.z + dz));
    for (let i = 0; i < obstacles.length; i++) {
      const o = obstacles[i];
      if (isTiger && !o.blockTiger) continue;
      if (nx > o.minX && nx < o.maxX && nz > o.minZ && nz < o.maxZ) {
        if (pos.x <= o.minX || pos.x >= o.maxX) nx = pos.x;
        if (pos.z <= o.minZ || pos.z >= o.maxZ) nz = pos.z;
      }
    }
    pos.x = nx;
    pos.z = nz;
  }

  function updateOfficer(dt) {
    let ix = 0, iz = 0;
    if (keys["KeyW"] || keys["ArrowUp"]) iz += 1;
    if (keys["KeyS"] || keys["ArrowDown"]) iz -= 1;
    if (keys["KeyA"] || keys["ArrowLeft"]) ix -= 1;
    if (keys["KeyD"]) { /* D toggles drone on keydown; use ArrowRight or separate? Wait: Prompt says W/A/S/D Move AND D Drone! */ }
    // Wait: D key is BOTH in WASD AND Drone shortcut in prompt spec! Let's support ArrowRight + let D strafe while held OR toggle drone on quick tap? Better: ArrowRight OR E/Q? No — in browser, keep WASD moving cleanly: if A/D/W/S held, move; toggle Drone via D only if not holding W/S or use Drone button + D tap? Wait: in Unity we used Input.GetAxisRaw("Horizontal") which maps A/D AND Left/Right, AND D toggled drone! Here let's let A/D strafe AND D tap toggle drone (only on keydown without repeat), OR use [V] / button too!
    if (keys["KeyD"] || keys["ArrowRight"]) ix += 1;

    const len = Math.hypot(ix, iz);
    const running = !!(keys["ShiftLeft"] || keys["ShiftRight"]);
    if (len > 0.01) {
      const spd = running ? 13.5 : 7.5;
      const fwdX = -Math.sin(camYaw);
      const fwdZ = -Math.cos(camYaw);
      const rightX = Math.cos(camYaw);
      const rightZ = -Math.sin(camYaw);
      const mx = (fwdX * (iz / len) + rightX * (ix / len)) * spd * dt;
      const mz = (fwdZ * (iz / len) + rightZ * (ix / len)) * spd * dt;
      moveWithCollisions(officer.position, mx, mz, false);
      officer.rotation.y = Math.atan2(mx, mz);

      const swing = Math.sin(game.elapsedSec * (running ? 13 : 8)) * 0.55;
      officerRig.legL.rotation.x = swing;
      officerRig.legR.rotation.x = -swing;
      officerRig.armL.rotation.x = -swing * 0.8;
      officerRig.armR.rotation.x = swing * 0.8;
    } else {
      officerRig.legL.rotation.x = 0;
      officerRig.legR.rotation.x = 0;
      officerRig.armL.rotation.x = 0;
      officerRig.armR.rotation.x = 0;
    }

    const camDist = 8.5;
    const cx = officer.position.x + Math.sin(camYaw) * Math.cos(camPitch) * camDist;
    const cz = officer.position.z + Math.cos(camYaw) * Math.cos(camPitch) * camDist;
    const cy = Math.max(1.2, officer.position.y + 2.4 + Math.sin(camPitch) * camDist);
    camera.position.lerp(new THREE.Vector3(cx, cy, cz), 1 - Math.exp(-12 * dt));
    camera.lookAt(officer.position.x, officer.position.y + 1.5, officer.position.z);
  }

  // --- DRONE & TRACKING ---
  function updateDrone(dt) {
    droneRig.rotors.forEach((r) => { r.rotation.y += (game.droneActive ? 22 : 4) * dt; });
    droneRig.cone.visible = game.droneActive;

    let tx, ty, tz;
    if (game.droneActive) {
      const ang = game.elapsedSec * 0.55;
      tx = tiger.position.x + Math.cos(ang) * 7.5;
      tz = tiger.position.z + Math.sin(ang) * 7.5;
      ty = 24;
    } else {
      tx = officer.position.x - 2.5;
      tz = officer.position.z - 3.5;
      ty = 12;
    }
    drone.position.x += (tx - drone.position.x) * Math.min(1, dt * 3.5);
    drone.position.z += (tz - drone.position.z) * Math.min(1, dt * 3.5);
    drone.position.y += (ty - drone.position.y) * Math.min(1, dt * 3.5);

    if (game.droneActive) {
      const dist = Math.hypot(drone.position.x - tiger.position.x, drone.position.z - tiger.position.z);
      if (dist <= 115) {
        game.hasFix = true;
        game.lastFixTime = game.elapsedSec;
        game.lastKnownTiger = {
          x: tiger.position.x,
          z: tiger.position.z,
          dirX: Math.sin(tiger.rotation.y),
          dirZ: Math.cos(tiger.rotation.y)
        };
        game.trackedLocName = getLocationName(tiger.position.x, tiger.position.z);
      }
      droneCam.position.set(drone.position.x, drone.position.y - 0.5, drone.position.z);
      droneCam.lookAt(tiger.position.x, 0.8, tiger.position.z);
    }
  }

  // --- CIVILIANS & PANIC ---
  function updateCivilians(dt) {
    let danger = 0, near = 0, safeCount = 0;

    for (let i = 0; i < civilians.length; i++) {
      const c = civilians[i];
      if (c.safe) { safeCount++; continue; }

      const dTiger = Math.hypot(c.mesh.position.x - tiger.position.x, c.mesh.position.z - tiger.position.z);
      if (dTiger <= 1.65) {
        endGame(false, "A civilian came into direct physical contact with the tiger!");
        return;
      }

      if (dTiger <= 26) {
        if (c.state === "patrol") {
          c.state = "danger";
          assignNearestSafeZone(c);
        }
      }

      // Barricade check: deflect approaching civilians cleanly
      for (let b = 0; b < barricades.length; b++) {
        if (Math.hypot(c.mesh.position.x - barricades[b].x, c.mesh.position.z - barricades[b].z) < 4.8 && c.state === "patrol") {
          c.state = "danger";
          assignNearestSafeZone(c);
        }
      }

      if (c.state === "danger" || c.state === "evac") {
        danger++;
        if (dTiger <= 15) near++;
        const sz = c.assignedSafe;
        if (sz) {
          const dSafe = Math.hypot(c.mesh.position.x - sz.x, c.mesh.position.z - sz.z);
          if (dSafe <= sz.r) {
            c.safe = true;
            c.state = "safe";
            game.panic = Math.max(0, game.panic - 5.5);
            safeCount++;
            continue;
          }
          moveCivilianToward(c, sz.x, sz.z, 4.7, dt);
        }
      } else {
        if (Math.hypot(c.mesh.position.x - c.targetX, c.mesh.position.z - c.targetZ) < 1.2) {
          c.targetX = c.homeX + (Math.random() - 0.5) * 20;
          c.targetZ = c.homeZ + (Math.random() - 0.5) * 20;
        }
        moveCivilianToward(c, c.targetX, c.targetZ, 2.1, dt);
      }
    }

    game.inDanger = danger;
    game.nearTiger = near;
    game.evacuated = safeCount;

    if (danger === 0 && near === 0) {
      game.panic = Math.max(0, game.panic - 2.6 * dt);
    } else {
      game.panic = Math.min(100, game.panic + (danger * 1.4 + near * 3.2) * dt);
    }
    if (game.panic > game.peakPanic) game.peakPanic = game.panic;
    if (game.panic >= 100) {
      endGame(false, "Public panic reached 100%!");
    }
  }

  function assignNearestSafeZone(civ) {
    let best = SAFE_ZONES[0], bestScore = 1e9;
    for (let i = 0; i < SAFE_ZONES.length; i++) {
      const sz = SAFE_ZONES[i];
      const dCiv = Math.hypot(civ.mesh.position.x - sz.x, civ.mesh.position.z - sz.z);
      const dTig = Math.hypot(tiger.position.x - sz.x, tiger.position.z - sz.z);
      const score = dCiv + (dTig < 24 ? 45 : 0);
      if (score < bestScore) { bestScore = score; best = sz; }
    }
    civ.assignedSafe = best;
  }

  function moveCivilianToward(c, tx, tz, spd, dt) {
    const dx = tx - c.mesh.position.x;
    const dz = tz - c.mesh.position.z;
    const dist = Math.hypot(dx, dz) || 1;
    const step = Math.min(dist, spd * dt);
    moveWithCollisions(c.mesh.position, (dx / dist) * step, (dz / dist) * step, false);
    c.mesh.rotation.y = Math.atan2(dx, dz);
    c.animTime += dt * spd * 2.4;
    const s = Math.sin(c.animTime) * 0.45;
    c.rig.legL.rotation.x = s;
    c.rig.legR.rotation.x = -s;
  }

  // --- RESCUE TOOLS ---
  function deployWarningLight() {
    if (warningLights.length >= 6) {
      const old = warningLights.shift();
      scene.remove(old.mesh);
    }
    const fx = Math.sin(officer.rotation.y) * 2.6;
    const fz = Math.cos(officer.rotation.y) * 2.6;
    const wx = officer.position.x + fx, wz = officer.position.z + fz;
    const g = new THREE.Group();
    g.position.set(wx, 0, wz);
    const stand = new THREE.Mesh(new THREE.CylinderGeometry(0.15, 0.25, 1.4, 8), getMat(0x2d333b));
    stand.position.y = 0.7;
    const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.35, 10, 10), getMat(0xff7711, { emissive: 0xff5500 }));
    bulb.position.y = 1.55;
    g.add(stand, bulb);
    scene.add(g);
    warningLights.push({ x: wx, z: wz, mesh: g, ttl: 45 });
    playTone(520, 760, 0.2);
    $("tool-toast").textContent = `Warning Light deployed (${warningLights.length}/6) — steering tiger toward safe corridor!`;
  }

  function deployBarricade() {
    if (barricades.length >= 8) {
      const old = barricades.shift();
      scene.remove(old.mesh);
    }
    const fx = Math.sin(officer.rotation.y) * 2.8;
    const fz = Math.cos(officer.rotation.y) * 2.8;
    const bx = officer.position.x + fx, bz = officer.position.z + fz;
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(4.2, 1.1, 0.35), getMat(0xeab308));
    mesh.position.set(bx, 0.55, bz);
    mesh.rotation.y = officer.rotation.y;
    scene.add(mesh);
    barricades.push({ x: bx, z: bz, mesh });
    playTone(220, 150, 0.16);
    $("tool-toast").textContent = `Safety Barricade placed (${barricades.length}/8) — restricting civilians without trapping tiger.`;
  }

  function triggerEvacuationAlert() {
    let count = 0;
    for (let i = 0; i < civilians.length; i++) {
      const c = civilians[i];
      if (c.safe) continue;
      const dOff = Math.hypot(c.mesh.position.x - officer.position.x, c.mesh.position.z - officer.position.z);
      const dTig = Math.hypot(c.mesh.position.x - tiger.position.x, c.mesh.position.z - tiger.position.z);
      if (dOff <= 85 || dTig <= 50) {
        c.state = "evac";
        assignNearestSafeZone(c);
        count++;
      }
    }
    playTone(580, 920, 0.35);
    $("tool-toast").textContent = `Evacuation Alert sent! ${count} civilians heading to safe zones.`;
  }

  function recalculateSafeRoute() {
    safeRoute = findPathAStar(tiger.position.x, tiger.position.z, ENCLOSURE.x, ENCLOSURE.z, true);
    let len = 0;
    for (let i = 1; i < safeRoute.length; i++) {
      len += Math.hypot(safeRoute[i].x - safeRoute[i - 1].x, safeRoute[i].z - safeRoute[i - 1].z);
    }
    remainingRouteDist = len;
    if (safeRoute.length >= 2) {
      const pts = safeRoute.map((p) => new THREE.Vector3(p.x, 0.35, p.z));
      worldRouteLine.geometry.dispose();
      worldRouteLine.geometry = new THREE.BufferGeometry().setFromPoints(pts);
    }
  }

  // --- MAP RENDERING ---
  function drawTacticalMap(ctx, size, zoom, panX, panY, isFull) {
    ctx.save();
    ctx.clearRect(0, 0, size, size);
    ctx.fillStyle = "#16202a";
    ctx.fillRect(0, 0, size, size);

    ctx.translate(size * 0.5 + panX, size * 0.5 + panY);
    ctx.scale(zoom, zoom);
    ctx.translate(-size * 0.5, -size * 0.5);

    const toPx = (wx, wz) => [
      ((wx + WORLD_HALF) / (WORLD_HALF * 2)) * size,
      ((WORLD_HALF - wz) / (WORLD_HALF * 2)) * size
    ];

    // Nature West vs City East
    const [rx] = toPx(-85, 0);
    ctx.fillStyle = "#263d28";
    ctx.fillRect(0, 0, rx, size);

    // River
    const rW = (16 / 400) * size;
    ctx.fillStyle = "#196791";
    ctx.fillRect(rx - rW * 0.5, 0, rW, size);

    // Roads
    ctx.strokeStyle = "#3c4552";
    ctx.lineWidth = Math.max(2, (10 / 400) * size);
    [-120, -40, 40, 120].forEach((z) => {
      const [, py] = toPx(0, z);
      ctx.beginPath(); ctx.moveTo(0, py); ctx.lineTo(size, py); ctx.stroke();
    });
    [-120, -40, 40, 120].forEach((x) => {
      const [px] = toPx(x, 0);
      ctx.beginPath(); ctx.moveTo(px, 0); ctx.lineTo(px, size); ctx.stroke();
    });
    const [, sy] = toPx(0, -172);
    ctx.beginPath(); ctx.moveTo(0, sy); ctx.lineTo(size, sy); ctx.stroke();

    // Yellow Tiger Trail
    if (tigerTrail.length > 1) {
      ctx.strokeStyle = "#ffe029";
      ctx.lineWidth = isFull ? 2.5 : 2;
      ctx.beginPath();
      tigerTrail.forEach((p, idx) => {
        const [px, py] = toPx(p.x, p.z);
        if (idx === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
      });
      ctx.stroke();
    }

    // Green Dynamic Safe Route
    if (safeRoute.length > 1) {
      ctx.strokeStyle = "#22ee68";
      ctx.lineWidth = isFull ? 3.2 : 2.4;
      ctx.beginPath();
      safeRoute.forEach((p, idx) => {
        const [px, py] = toPx(p.x, p.z);
        if (idx === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
      });
      ctx.stroke();
    }

    // Enclosure Target
    const [ex, ey] = toPx(ENCLOSURE.x, ENCLOSURE.z);
    ctx.fillStyle = "#19f073";
    ctx.fillRect(ex - 6, ey - 6, 12, 12);

    // Full map location pins
    if (isFull) {
      ctx.font = "bold 10px Segoe UI, Arial";
      ctx.textAlign = "center";
      LOCATIONS.forEach((loc) => {
        const [lx, ly] = toPx(loc.x, loc.z);
        ctx.fillStyle = loc.id === "wildlife_rescue_enclosure" ? "rgba(25,180,90,0.85)" : "rgba(15,24,36,0.85)";
        ctx.fillRect(lx - 48, ly - 10, 96, 18);
        ctx.fillStyle = "#ffffff";
        ctx.fillText(loc.name, lx, ly + 3);
      });
    }

    // Red Civilians in Danger
    ctx.fillStyle = "#f22c2c";
    civilians.forEach((c) => {
      if (!c.safe && c.state !== "patrol") {
        const [cx, cy] = toPx(c.mesh.position.x, c.mesh.position.z);
        ctx.beginPath(); ctx.arc(cx, cy, isFull ? 4.5 : 3, 0, Math.PI * 2); ctx.fill();
      }
    });

    // Blue Drone
    const [dx, dy] = toPx(drone.position.x, drone.position.z);
    ctx.fillStyle = "#2ea8ff";
    ctx.beginPath(); ctx.arc(dx, dy, isFull ? 6.5 : 4.5, 0, Math.PI * 2); ctx.fill();

    // Green Officer
    const [ox, oy] = toPx(officer.position.x, officer.position.z);
    ctx.fillStyle = "#2ce864";
    ctx.beginPath(); ctx.arc(ox, oy, isFull ? 7 : 5, 0, Math.PI * 2); ctx.fill();

    // Orange Tiger
    const [tx, ty] = toPx(game.lastKnownTiger.x, game.lastKnownTiger.z);
    ctx.fillStyle = "#ff7a14";
    ctx.strokeStyle = "#000000";
    ctx.lineWidth = 2;
    ctx.beginPath(); ctx.arc(tx, ty, isFull ? 8.5 : 6, 0, Math.PI * 2); ctx.fill(); ctx.stroke();

    ctx.restore();
  }

  // --- HUD & GAME FLOW ---
  function getLocationName(x, z) {
    let best = null, bestD = 1e9;
    for (let i = 0; i < LOCATIONS.length; i++) {
      const d = Math.hypot(x - LOCATIONS[i].x, z - LOCATIONS[i].z);
      if (d <= LOCATIONS[i].r && d < bestD) { bestD = d; best = LOCATIONS[i]; }
    }
    if (best) return best.name;
    let nearest = LOCATIONS[0];
    let minD = 1e9;
    LOCATIONS.forEach((l) => {
      const d = Math.hypot(x - l.x, z - l.z);
      if (d < minD) { minD = d; nearest = l; }
    });
    return `Near ${nearest.name}`;
  }

  function updateHUD() {
    $("officer-loc").textContent = `OFFICER LOC: ${getLocationName(officer.position.x, officer.position.z)}`;
    $("tiger-loc").textContent = game.droneActive
      ? `TIGER LOC (LIVE): ${game.trackedLocName}`
      : `TIGER LAST-KNOWN: ${game.trackedLocName}`;

    if (game.mode === "freeroam") {
      $("phase-text").textContent = "FREE-ROAM MODE: Explore Chennai and test Tiger AI, Drone, Map & Evacuation.";
    } else if (game.elapsedSec < 30) {
      $("phase-text").textContent = "PHASE 1 (0-30s): Track the tiger via Drone [D] and inspect map [M].";
    } else if (game.elapsedSec < 90) {
      $("phase-text").textContent = "PHASE 2 (30-90s): Monitor tiger movement and send Evacuation Alerts [3].";
    } else if (game.elapsedSec < 150) {
      $("phase-text").textContent = "PHASE 3 (90-150s): Control panic with Warning Lights [1] & Barricades [2].";
    } else {
      $("phase-text").textContent = "FINAL PHASE (150-180s): Guide the tiger into Wildlife Rescue Enclosure!";
    }

    const tVal = game.mode === "challenge" ? game.remainingSec : game.elapsedSec;
    const m = String(Math.floor(tVal / 60)).padStart(2, "0");
    const s = String(Math.floor(tVal % 60)).padStart(2, "0");
    $("timer-text").textContent = game.mode === "challenge" ? `${m}:${s}` : `FREE ${m}:${s}`;
    $("timer-text").classList.toggle("urgent", game.mode === "challenge" && game.remainingSec <= 30);

    const p = Math.round(game.panic);
    $("panic-label").textContent = `CITY PANIC METER: ${p}%`;
    const pBar = $("panic-bar");
    pBar.style.width = `${p}%`;
    pBar.className = "bar-fill " + (p < 40 ? "green" : (p < 75 ? "amber" : "red"));

    const prog = Math.max(0, Math.min(100, Math.round((1 - remainingRouteDist / (initialRouteDist * 1.15)) * 100)));
    $("progress-label").textContent = `RESCUE PROGRESS: ${prog}% | Route: ${Math.round(remainingRouteDist)}m`;
    $("progress-bar").style.width = `${prog}%`;

    $("danger-count").textContent = `Civilians in Danger: ${game.inDanger}`;
    $("safe-count").textContent = `Safely Evacuated: ${game.evacuated} / ${civilians.length}`;
    $("tools-count").textContent = `Warning Lights: ${warningLights.length}/6 | Barricades: ${barricades.length}/8`;

    $("drone-status").textContent = game.droneActive ? "DRONE: ACTIVE SURVEILLANCE [D]" : "DRONE: STANDBY [D]";
    $("tracking-status").textContent = game.droneActive ? "TRACKING: LIVE LOCK" : "DRONE OFF — LAST KNOWN";
  }

  function startMode(mode) {
    game.mode = mode;
    game.state = "playing";
    game.remainingSec = 180;
    game.elapsedSec = 0;
    game.panic = 0;
    game.peakPanic = 0;
    game.mapOpen = false;
    $("main-menu").classList.add("hidden");
    $("pause-menu").classList.add("hidden");
    $("end-screen").classList.add("hidden");
    $("fullmap-modal").classList.add("hidden");
    $("hud").classList.remove("hidden");
  }

  function resetWorld(mode) {
    // Reload page cleanly for fresh actor placements
    sessionStorage.setItem("tr_autostart", mode);
    location.reload();
  }

  function endGame(won, reason) {
    game.state = won ? "won" : "lost";
    game.outcomeReason = reason;
    $("hud").classList.add("hidden");
    $("fullmap-modal").classList.add("hidden");
    $("end-screen").classList.remove("hidden");
    $("end-title").textContent = won ? "RESCUE MISSION COMPLETE!" : "GAME OVER — MISSION FAILED";
    $("end-title").style.color = won ? "#46e883" : "#ff5252";
    $("end-summary").textContent =
      `Outcome: ${reason}\n\n` +
      `Mode: ${game.mode === "challenge" ? "Challenge (3 Min)" : "Free-Roam"}\n` +
      `Mission Time: ${game.elapsedSec.toFixed(1)}s\n` +
      `Final Panic: ${Math.round(game.panic)}% (Peak: ${Math.round(game.peakPanic)}%)\n` +
      `Civilians Evacuated: ${game.evacuated} / ${civilians.length}\n` +
      `Civilians in Danger: ${game.inDanger}`;
    playTone(won ? 523 : 240, won ? 784 : 130, 0.5);
    if (document.pointerLockElement) document.exitPointerLock();
  }

  function toggleMap(open) {
    if (game.state !== "playing") return;
    game.mapOpen = open === undefined ? !game.mapOpen : open;
    $("fullmap-modal").classList.toggle("hidden", !game.mapOpen);
    if (game.mapOpen && document.pointerLockElement) document.exitPointerLock();
  }

  function togglePause() {
    if (game.state === "playing") {
      game.state = "paused";
      $("pause-menu").classList.remove("hidden");
      if (document.pointerLockElement) document.exitPointerLock();
    } else if (game.state === "paused") {
      game.state = "playing";
      $("pause-menu").classList.add("hidden");
    }
  }

  // --- EVENTS ---
  function setupEvents() {
    window.addEventListener("keydown", (e) => {
      keys[e.code] = true;
      if (e.repeat) return;
      if (e.code === "KeyM") toggleMap();
      else if (e.code === "Escape") {
        if (game.mapOpen) toggleMap(false);
        else togglePause();
      } else if (game.state === "playing" && !game.mapOpen) {
        if (e.code === "Digit1") deployWarningLight();
        else if (e.code === "Digit2") deployBarricade();
        else if (e.code === "Digit3") triggerEvacuationAlert();
        else if (e.code === "KeyE") {
          recalculateSafeRoute();
          $("tool-toast").textContent = `Route updated (${Math.round(remainingRouteDist)}m to Rescue Enclosure).`;
        } else if (e.code === "KeyD" && !keys["KeyW"] && !keys["KeyS"]) {
          game.droneActive = !game.droneActive;
          playTone(620, 880, 0.16);
        }
      }
    });
    window.addEventListener("keyup", (e) => { keys[e.code] = false; });

    const c = $("game-canvas");
    c.addEventListener("mousedown", (e) => {
      if (game.state === "playing" && !game.mapOpen) {
        draggingLook = true;
        lastMouse = { x: e.clientX, y: e.clientY };
      }
    });
    window.addEventListener("mouseup", () => { draggingLook = false; draggingMap = false; });
    window.addEventListener("mousemove", (e) => {
      if (draggingLook && game.state === "playing" && !game.mapOpen) {
        camYaw -= (e.clientX - lastMouse.x) * 0.006;
        camPitch = Math.max(0.08, Math.min(1.05, camPitch + (e.clientY - lastMouse.y) * 0.005));
        lastMouse = { x: e.clientX, y: e.clientY };
      } else if (draggingMap && game.mapOpen) {
        game.mapPanX += e.clientX - lastMouse.x;
        game.mapPanY += e.clientY - lastMouse.y;
        lastMouse = { x: e.clientX, y: e.clientY };
      }
    });

    // HUD buttons
    document.querySelectorAll(".tool-btn").forEach((btn) => {
      btn.addEventListener("click", () => {
        const k = btn.dataset.key;
        if (k === "D") { game.droneActive = !game.droneActive; playTone(620, 880, 0.16); }
        else if (k === "1") deployWarningLight();
        else if (k === "2") deployBarricade();
        else if (k === "3") triggerEvacuationAlert();
        else if (k === "E") { recalculateSafeRoute(); $("tool-toast").textContent = `Route updated (${Math.round(remainingRouteDist)}m).`; }
        else if (k === "M") toggleMap();
        else if (k === "ESC") togglePause();
      });
    });

    $("btn-open-map").onclick = () => toggleMap(true);
    $("btn-close-map").onclick = () => toggleMap(false);
    $("btn-zoom-in").onclick = () => { game.mapZoom = Math.min(3.5, game.mapZoom + 0.35); $("zoom-label").textContent = `${game.mapZoom.toFixed(1)}x`; };
    $("btn-zoom-out").onclick = () => { game.mapZoom = Math.max(1, game.mapZoom - 0.35); $("zoom-label").textContent = `${game.mapZoom.toFixed(1)}x`; };
    $("btn-zoom-reset").onclick = () => { game.mapZoom = 1; game.mapPanX = 0; game.mapPanY = 0; $("zoom-label").textContent = "1.0x"; };

    fullCanvas.addEventListener("mousedown", (e) => {
      draggingMap = true;
      lastMouse = { x: e.clientX, y: e.clientY };
      // Click location inspection
      const rect = fullCanvas.getBoundingClientRect();
      const px = ((e.clientX - rect.left) / rect.width) * fullCanvas.width;
      const py = ((e.clientY - rect.top) / rect.height) * fullCanvas.height;
      const cx = (px - fullCanvas.width * 0.5 - game.mapPanX) / game.mapZoom + fullCanvas.width * 0.5;
      const cy = (py - fullCanvas.height * 0.5 - game.mapPanY) / game.mapZoom + fullCanvas.height * 0.5;
      const wx = (cx / fullCanvas.width) * 400 - 200;
      const wz = 200 - (cy / fullCanvas.height) * 400;
      let hit = null, minD = 26;
      LOCATIONS.forEach((l) => {
        const d = Math.hypot(wx - l.x, wz - l.z);
        if (d < minD) { minD = d; hit = l; }
      });
      if (hit) {
        $("inspector-title").textContent = hit.name.toUpperCase();
        const dOff = Math.round(Math.hypot(hit.x - officer.position.x, hit.z - officer.position.z));
        const dTig = Math.round(Math.hypot(hit.x - tiger.position.x, hit.z - tiger.position.z));
        $("inspector-body").textContent =
          `Zone: ${hit.zone}\nSafe Shelter: ${hit.safe ? "YES" : "No"}\nDistance from Officer: ${dOff}m\nDistance from Tiger: ${dTig}m\n\n${hit.desc}`;
      }
    });
    fullCanvas.addEventListener("wheel", (e) => {
      e.preventDefault();
      game.mapZoom = Math.max(1, Math.min(3.5, game.mapZoom + (e.deltaY < 0 ? 0.25 : -0.25)));
      $("zoom-label").textContent = `${game.mapZoom.toFixed(1)}x`;
    }, { passive: false });

    $("btn-start-challenge").onclick = () => startMode("challenge");
    $("btn-start-freeroam").onclick = () => startMode("freeroam");
    $("btn-resume").onclick = () => togglePause();
    $("btn-restart").onclick = () => resetWorld(game.mode);
    $("btn-to-menu").onclick = () => { sessionStorage.removeItem("tr_autostart"); location.reload(); };
    $("btn-retry-challenge").onclick = () => resetWorld("challenge");
    $("btn-play-freeroam").onclick = () => resetWorld("freeroam");
    $("btn-end-menu").onclick = () => { sessionStorage.removeItem("tr_autostart"); location.reload(); };

    const auto = sessionStorage.getItem("tr_autostart");
    if (auto) {
      sessionStorage.removeItem("tr_autostart");
      startMode(auto);
    }
  }

  // --- MAIN LOOP ---
  let prevTime = performance.now();
  const dronePixelBuf = new Uint8Array(256 * 144 * 4);
  const droneImgData = droneCtx.createImageData(256, 144);

  function loop(now) {
    requestAnimationFrame(loop);
    const dt = Math.min(0.05, (now - prevTime) / 1000);
    prevTime = now;

    if (game.state === "playing" && !game.mapOpen) {
      game.elapsedSec += dt;
      if (game.mode === "challenge") {
        game.remainingSec = Math.max(0, game.remainingSec - dt);
        if (game.remainingSec <= 0) {
          endGame(false, "180-second Challenge timer expired before rescue completion!");
        }
      }

      // Expire warning lights
      for (let i = warningLights.length - 1; i >= 0; i--) {
        warningLights[i].ttl -= dt;
        if (warningLights[i].ttl <= 0) {
          scene.remove(warningLights[i].mesh);
          warningLights.splice(i, 1);
        }
      }

      updateOfficer(dt);
      updateTiger(dt);
      updateDrone(dt);
      updateCivilians(dt);

      game.routeTimer += dt;
      if (game.routeTimer >= 0.7) {
        game.routeTimer = 0;
        recalculateSafeRoute();
      }
      updateHUD();
    } else if (game.state === "menu") {
      // Orbit preview camera slowly over Chennai while in menu
      const a = now * 0.00018;
      camera.position.set(Math.cos(a) * 140, 68, Math.sin(a) * 140);
      camera.lookAt(0, 0, 0);
    }

    renderer.setRenderTarget(null);
    renderer.render(scene, camera);

    if (game.state === "playing") {
      drawTacticalMap(miniCtx, 240, 1, 0, 0, false);
      if (game.mapOpen) {
        drawTacticalMap(fullCtx, 840, game.mapZoom, game.mapPanX, game.mapPanY, true);
      }
      if (game.droneActive) {
        renderer.setRenderTarget(droneRT);
        renderer.render(scene, droneCam);
        renderer.readRenderTargetPixels(droneRT, 0, 0, 256, 144, dronePixelBuf);
        renderer.setRenderTarget(null);
        // Flip Y from WebGL framebuffer to 2D canvas
        for (let y = 0; y < 144; y++) {
          const srcRow = (143 - y) * 256 * 4;
          const dstRow = y * 256 * 4;
          droneImgData.data.set(dronePixelBuf.subarray(srcRow, srcRow + 256 * 4), dstRow);
        }
        droneCtx.putImageData(droneImgData, 0, 0);
      } else {
        droneCtx.fillStyle = "#121820";
        droneCtx.fillRect(0, 0, 256, 144);
        droneCtx.fillStyle = "#ffb85c";
        droneCtx.font = "bold 14px Segoe UI";
        droneCtx.textAlign = "center";
        droneCtx.fillText("DRONE IN STANDBY [D]", 128, 74);
      }
    }
  }

  init();
})();
