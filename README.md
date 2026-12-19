# TIGER RUSH

**TRACK THE TIGER. PROTECT THE PEOPLE. COMPLETE THE RESCUE.**

A complete 3D open-world wildlife rescue simulation and strategy game built for **Unity 2022.3 LTS (2022.3.22f1)** on Windows PC.

---

## Story & Objective

A Bengal tiger has escaped from a wildlife enclosure in **Chennai** and is roaming independently across the city. You play as a **Forest Rescue Officer** tasked with:

1. Tracking the tiger live using an aerial surveillance drone.
2. Alerting and evacuating civilians from high-risk areas to designated safe zones.
3. Deploying warning lights and safety barricades to steer the tiger safely away from crowds without harming it.
4. Guiding the tiger safely back into the **Wildlife Rescue Enclosure**.

---

## Controls

| Key / Input | Action |
| :--- | :--- |
| **W / A / S / D** | Move Forest Rescue Officer |
| **Mouse** | Rotate third-person camera |
| **Shift** | Run / Sprint |
| **D** | Activate / Deactivate Surveillance Drone |
| **1** | Deploy Warning Light (guides tiger away from populated zones) |
| **2** | Place Safety Barricade (restricts civilian access without trapping tiger) |
| **3** | Broadcast Evacuation Alert to nearby civilians |
| **E** | Context Interact / Radio Route Update |
| **M** | Open / Close Full-Screen Interactive Tactical Map (Zoom, Pan, Click Locations) |
| **Esc** | Pause / Resume Mission |

---

## 20 Connected Chennai Locations

### Nature Zone
1. **Dense Forest** — Thick tropical woodland and watchtower
2. **Riverbank** — Sandy shoreline and wooden jetty along the river
3. **Riverside Park** — Shaded promenade and shelter pad
4. **Suspension Bridge** — Cable-stayed bridge linking Nature Zone to Central Chennai

### Residential Zone
5. **Residential Area** — Multi-story apartment blocks and community shelter
6. **Village Streets** — Tiled-roof houses and palm-lined lanes
7. **Government School** — Classrooms, assembly courtyard, playground, students & teachers
8. **College Campus** — Academic blocks, library hall, student quad & safe zone

### Urban Zone
9. **Shopping Market** — Open-air bazaar stalls, shopkeepers & shoppers
10. **Bus Terminal** — MTC bus bays, transit shelter & commuters
11. **Railway Station** — Clock tower station, covered platform & express coaches
12. **Commercial District** — High-rise office towers and busy avenues

### Public Facilities Zone
13. **Public Park** — Central lawn and water fountain
14. **City Hospital** — Emergency medical center, ambulances & safe wing
15. **Temple Area** — Dravidian gopuram tower and stepped temple tank
16. **Parking Zone** — Multi-bay vehicle lot and toll booth

### Wildlife & Outer Zone
17. **Chennai Zoo** — Entrance archway and animal habitats
18. **Wildlife Rescue Enclosure** — Secure sanctuary target with green entry beacons
19. **Industrial Area** — Warehouses, smokestacks & shipping containers
20. **Highway Junction** — Southern arterial roundabout and gantry

---

## Game Modes & Win / Lose Conditions

- **Challenge Mode (180 Seconds)**: Locate, contain panic, evacuate civilians, and guide the tiger into the Wildlife Rescue Enclosure before the 3-minute countdown expires.
- **Free-Roam Mode**: Unlimited time to explore Chennai and test Tiger AI, Drone Tracking, Dynamic NavMesh Routing, and Civilian Evacuation systems.

**Win Condition**: Tiger enters the Wildlife Rescue Enclosure while City Panic < 100%, with zero physical civilian contact (and before 180s in Challenge Mode).

**Game Over Conditions**:
- A civilian physically touches the tiger (instant Game Over).
- City Panic Meter reaches 100%.
- The 180-second timer expires in Challenge Mode.

---

## Map Marker Legend

- **Orange**: Tiger's live (or last-known) location
- **Green**: Forest Rescue Officer's location
- **Blue**: Surveillance Drone's live position
- **Red**: Civilians currently in danger
- **Yellow Line**: Continuous Tiger movement trail
- **Green Line**: Dynamic NavMesh safe route to the Wildlife Rescue Enclosure

---

## Opening & Building in Unity 2022.3 LTS

1. Open **Unity Hub** and click **Add -> Add project from disk**, selecting this folder.
2. Open the project with **Unity 2022.3.22f1** (or compatible 2022.3 LTS).
3. Open `Assets/Scenes/MainCity.unity` and press **Play** to play immediately!
4. Optional Editor Menu Utilities (`Tiger Rush` menu bar):
   - `Tiger Rush -> Preview City In Editor`: Inspect the full 20-location city & NavMesh in Edit Mode.
   - `Tiger Rush -> Build Windows x64 Executable`: Builds `Builds/Windows/TigerRush.exe`.
