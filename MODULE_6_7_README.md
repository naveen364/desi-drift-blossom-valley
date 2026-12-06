# Desi Drift: Blossom Valley — Modules 6 and 7

Unity 2022.3 LTS, URP, C#, Android ARM64, IL2CPP. Builds on Module 1 namespaces `DesiDrift.Core`, `DesiDrift.Data`, `DesiDrift.Services` (ServiceLocator, EventBus, SaveService, EconomyService, AudioService, SceneLoader, PoolManager, AddressablesLoader).

## Assumptions

- Module 1 code is already in the project and compiles. No Module 1 file was changed here.
- The player car is tagged `Player`, has a Rigidbody, and implements `INitroReceiver` (Module 3) for nitro pads; if it does not, `NitroPad` logs the pad crossing and the race still works.
- Valley hub uses one Terrain (2,000 x 2,000 m, about 4 km2) plus 9 Addressable chunks. Chunk Addressables are optional: if a chunk key is missing, the chunk falls back to its assigned `sceneRoot` GameObject in the scene.
- Collectibles use their own JSON file `collectibles.json` in `persistentDataPath` because Module 1 `PlayerSaveData` has no collectible list; coins and XP still go through `EconomyService`.
- Jump bests, speed-trap bests and photo-spot discovery use `PlayerPrefs` for simplicity and survive reinstalls of the same build only as far as PlayerPrefs does; the collectible coin economy is the authoritative reward path.
- RaceGate stores the chosen track in `PlayerPrefs` key `desidrift_pending_track` before loading PreRace, so PreRace can read it without a new cross-scene data service.
- AI uses Rigidbody impulse driving on the spline, not WheelColliders; the full vehicle physics from Module 2 is the player-car path, AI follows the same spline with speed, steering and rubber-banding.
- All scenery in this module is procedural / primitive fallback geometry with swap-ready prefab slots. No real-world brands, no copyrighted assets.

## Folder tree

```
workspace/projects/desi-drift/
  MODULE_6_7_README.md
  Assets/_Project/Scripts/
    World/
      ValleyWorldManager.cs
      ValleyEnvironment.cs
      PetalSystem.cs
      CollectibleSystem.cs
      JumpChallenge.cs
      SpeedTrap.cs
      PhotoSpot.cs
      RaceGate.cs
      TrafficSystem.cs
      ValleyAudioAmbience.cs
      InstancedScatter.cs
    Racing/
      SplineTrack.cs
      TrackDatabase.cs
      TrackBuilder.cs
      RaceManager.cs
      AIRivalController.cs
      AIDifficulty.cs
      RaceTypes.cs
      MinimapSystem.cs
```

## Files created — Module 6 (World, 11 files)

| File | What it does |
|---|---|
| `World/ValleyWorldManager.cs` | 3x3 chunk streaming (9 chunks, 650 m grid, 480 m radius). Loads within 520 m, unloads beyond 680 m, max 2 concurrent loads, Addressables first with scene-root fallback. |
| `World/ValleyEnvironment.cs` | Day/night cycle (600 s day), Dawn / Morning / Golden Hour / Night / Rain presets, sun colour/intensity/elevation, exponential-squared fog, ambient light, URP Volume profile blending, rain toggle with particles and loop. |
| `World/PetalSystem.cs` | Falling cherry-blossom petals with `Graphics.DrawMeshInstanced` (600 default, up to 1,200), sway, spin, 3 pink colours, follows the player, recycles petals that fall below or drift away. |
| `World/CollectibleSystem.cs` | 40 petals (+25 coins) and 24 chai cups (+50 coins) by default, pickup radius 3.5 m, spinning visuals, collected IDs saved to `collectibles.json`, coins via EconomyService, pickup SFX via AudioService. |
| `World/JumpChallenge.cs` | Airborne detection by ground raycast, distance from takeoff to landing, best distance in PlayerPrefs, target 30 m, reward 200 coins + 50 XP on first completion. |
| `World/SpeedTrap.cs` | Trigger radius 6 m, records speed in km/h from Rigidbody, best in PlayerPrefs, target 160 km/h, reward 150 coins, 5 s cooldown. |
| `World/PhotoSpot.cs` | Framing radius 8 m, requires 1.5 s still, discovery saved in PlayerPrefs, reward 100 coins, `TakePhoto()` captures a screenshot to `persistentDataPath`. |
| `World/RaceGate.cs` | Trigger radius 7 m, prompt UI, E key or UI button, saves pending track, loads PreRace through GameStateMachine or SceneLoader. |
| `World/TrafficSystem.cs` | Truck-art trucks on a spline loop, 8 vehicles, 35-60 km/h, 4 truck-art colours, slow to 40% within 18 m of the player, respawn on the far side when beyond 400 m. |
| `World/ValleyAudioAmbience.cs` | Wind and river loops, calm hub music, bird chirps every 6-18 s (not at night), temple bells every 25-60 s, wind volume reacts to Night and Rain. |
| `World/InstancedScatter.cs` | GPU-instanced pine / deodar / tea bushes / cherry trees / rocks with spacing, terrain-height raycast, seedable placement, batched `DrawMeshInstanced` (1,023 per batch), plus static `SetupLodGroup()` helper (high/low LOD, cross-fade, 220 m cull). |

## Files created — Module 7 (Racing, 8 files)

| File | What it does |
|---|---|
| `Racing/SplineTrack.cs` | Catmull-Rom spline, sampled points, cumulative lengths, `GetPointAtDistance`, `GetTangentAtDistance`, `GetClosestDistance`, lateral offset, off-track check, checkpoint list (12 default), minimap path/position, lap-time estimate. |
| `Racing/TrackDatabase.cs` | Static data for all 6 tracks (see table below), `GetById()`, `GetUnlocked(level)`, `ToTrackData()` conversion to Module 1 `TrackData`. |
| `Racing/TrackBuilder.cs` | Procedural road mesh (MeshCollider), guardrails both sides every 6 m, nitro pads (trigger + `NitroPad` component), stunt ramps (18-degree launch), checkpoints (trigger spheres), shortcut gates. Includes `NitroPad` and `INitroReceiver`. |
| `Racing/RaceManager.cs` | Countdown (3 s), Racing, Finished phases, participant building, lap/checkpoint progress, position calculation by progress score, Sprint finish at 98% distance, Circuit finish after total laps, Elimination hook, rewards (800/500/250 coins by position, 100 XP, 3/2/1 stars), analytics, load Results scene. |
| `Racing/AIRivalController.cs` | Racing-line following with look-ahead 28 m and lateral offset, speed control, rubber-banding, nitro use, mistake timer, takedown attempt within 9 m based on aggression, keep-on-track correction, wreck (3 s) and elimination. |
| `Racing/AIDifficulty.cs` | `Easy / Normal / Hard / Expert / Boss` with top-speed, acceleration, cornering, rubber-band strength/max distance, aggression, mistake chance, reaction time and nitro-use chance per level. |
| `Racing/RaceTypes.cs` | `Circuit / Sprint / Elimination / TimeTrial / Takedown / Drift / CarHunt`, `RaceTypeRules` (laps, objective text), `EliminationTracker` (last place eliminated each lap), `RaceParticipant` (progress score = laps x length + distance). |
| `Racing/MinimapSystem.cs` | Builds a 256x256 path texture from the spline, player marker with heading rotation, rival markers, `WorldToMapPosition()`. |

## Six tracks

| # | Track | Type | Laps | Length | Difficulty | Night | Unlock | Shortcuts | Nitro pads | Ramps | Avg speed | Lap time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Blossom Avenue Sprint | Sprint, point-to-point | 1 | 4.1 km | 1 | No | Level 1 | 1 | 6 | 2 | 165 km/h | ~89 s |
| 2 | Hairpin Heaven | Circuit, closed loop | 2 | 3.4 km | 3 | No | Level 3 | 2 | 5 | 1 | 118 km/h | ~104 s |
| 3 | Monastery Loop | Circuit, closed loop | 2 | 3.8 km | 2 | No | Level 2 | 1 | 6 | 2 | 142 km/h | ~96 s |
| 4 | Cliffside Waterfall | Circuit, closed loop | 2 | 4.4 km | 4 | No | Level 5 | 2 | 7 | 3 | 135 km/h | ~117 s |
| 5 | Tea Garden Circuit | Circuit, closed loop | 3 | 2.9 km | 2 | No | Level 4 | 1 | 5 | 1 | 148 km/h | ~71 s |
| 6 | Neon Bazaar Night | Circuit, closed loop, night | 2 | 3.6 km | 3 | Yes | Level 6 | 2 | 8 | 2 | 138 km/h | ~94 s |

All six are 2-3 minutes per race at the listed lap counts (lap time x laps, plus countdown). Track IDs: `blossom_avenue`, `hairpin_heaven`, `monastery_loop`, `cliffside_waterfall`, `tea_garden_circuit`, `neon_bazaar_night`.

## Scenery in the valley

Pink cherry-blossom avenues with falling petals (PetalSystem), pine and deodar forests (InstancedScatter), terraced tea gardens (InstancedScatter tea bushes + Tea Garden Circuit), prayer-flag bridges, a monastery (Monastery Loop / chunk MonasteryHill), waterfalls (Cliffside Waterfall / chunk WaterfallCliff), stone arch bridges, a wooden hill village with chai stalls and dhabas (chunk HillVillage, Neon Bazaar Night), truck-art trucks as traffic (TrafficSystem), snow peaks on the horizon (impostor skyline, see Performance notes).

## Unity setup steps

### Terrain

1. Create a Terrain GameObject, size 2,000 x 2,000 m, height 120 m. Paint heightmap: valley floor near y=0 in the centre, rising hills to the edges, a cliff band on the west side for Cliffside Waterfall.
2. Paint terrain layers: grass valley, dirt roadbed, tea-terrace green, rock cliff, snow above y=90 m.
3. Add Terrain Collider (default). Set the Terrain as the `terrainMask` layer for InstancedScatter raycasts.
4. Create a distant skyline: a low-poly mountain ring mesh or 4 large billboard planes at 1,800 m radius with a snow-peak texture, fog-coloured, unlit. This is the impostor skyline; it never moves and costs 4 draw calls.

### Spline setup (per track)

5. Create an empty GameObject `Track_BlossomAvenue`, add `SplineTrack`. Create 8-14 empty child Transforms as control points along the intended route, roughly 250-400 m apart, and assign them in order to Control Points. Tick Closed Loop for circuits, untick for Blossom Avenue Sprint.
6. Add `TrackBuilder` to the same GameObject. Assign guardrail / nitro-pad / ramp / checkpoint prefabs if you have them; if left empty, primitive fallbacks are built automatically. Press Play in the editor or call `TrackBuilder.Build(TrackDatabase.GetById("blossom_avenue"), spline)` from a setup script to generate road, guardrails, pads, ramps and checkpoints.
7. Repeat for the other five tracks, one SplineTrack + TrackBuilder pair per track scene or per Addressable track prefab. Keep each track in its own scene or Addressable prefab named by its `addressableKey` (for example `Tracks/MonasteryLoop`).

### Chunk setup (valley hub)

8. In the Valley scene, create an empty `ValleyWorldManager` GameObject, add `ValleyWorldManager`, assign the player Transform. Chunks are auto-built as a 3x3 grid if the list is empty; replace `addressableKey` values with real Addressable group keys (`Valley/BlossomAvenue`, and so on) or assign `sceneRoot` GameObjects per chunk for the non-Addressable fallback.
9. Add `ValleyEnvironment` to a `ValleyEnvironment` GameObject, assign the directional Sun Light and a URP Volume. Create four Volume Profiles (Day, Golden Hour, Night, Rain) with Color Adjustments / Bloom / Fog overrides and assign them; the script blends between them on phase change.
10. Add `PetalSystem` (assign a small quad Mesh and a pink URP Lit Material, or leave empty for the built-in quad and material), `CollectibleSystem`, `ValleyAudioAmbience`, and `InstancedScatter` (assign pine / deodar / tea-bush / cherry meshes and materials, set area 1,800 x 1,800 m).
11. Place gameplay objects: 1-3 `JumpChallenge` objects near ramps, 3-4 `SpeedTrap` objects on long straights, 4-6 `PhotoSpot` objects at viewpoints, and one `RaceGate` per track at the valley edge (set its TrackData or trackIdOverride). Assign the player Transform to each via `SetPlayer()` or rely on the `Player` tag lookup in Awake.
12. Add `TrafficSystem`, assign truck prefabs (or leave empty for primitive fallback trucks) and a spline-point Transform loop for the valley road.

### Lighting bake, LOD, performance

13. Lighting: set the Sun Light to Mixed or Baked, enable Baked Global Illumination in Lighting Settings, set Lightmap Resolution 20 texels/unit for the valley, bake. Keep the Sun as the only realtime directional light; all other lights baked or emissive.
14. LOD: use `InstancedScatter.SetupLodGroup()` for hero trees, buildings, monastery and village props (high mesh within 60 m, low mesh beyond, cull at 220 m). For scattered pines / tea bushes, rely on GPU instancing in InstancedScatter, not individual LODGroups.
15. In Project Settings > Player > Android, confirm the Module 1 settings (ARM64, IL2CPP, Vulkan + GLES3). In URP Asset, set MSAA 2x on High, off on Low; set Render Scale 1.0 High, 0.85 Medium, 0.7 Low.
16. Add the Valley scene and the Race scene to Build Settings. Mark track and chunk prefabs as Addressables (Window > Asset Management > Addressables > Groups) with the keys listed in TrackDatabase and ValleyWorldManager.

## Performance notes

- Baked lighting: one realtime directional sun, baked lightmaps for the valley, emissive windows / neon for the bazaar at night.
- GPU instancing: petals (`DrawMeshInstanced`, 600), scatter (one instanced draw per kind, 1,023 instances per batch, `enableInstancing = true`), guardrails share one material.
- LODs: `SetupLodGroup()` for hero props, cross-fade on, cull at 220 m; scattered vegetation uses instancing instead of per-object LODs.
- Impostor skyline: snow peaks are a static ring / billboards, not real geometry.
- Chunk streaming: only chunks within 520 m are loaded, unloaded beyond 680 m, max 2 concurrent Addressable loads, 0.5 s check interval.
- Minimap path texture is built once per race (256x256), not per frame. Race position is recalculated only while racing.

## Test checklist

### Module 6 — Valley

- [ ] Play Valley scene: no errors, player spawns, Terrain and skyline visible, fog present.
- [ ] Walk/drive 700 m in one direction: far chunk unloads, near chunk loads, no hitch longer than 200 ms, no missing ground.
- [ ] Time cycle: set time 0.25 (Morning), 0.50 (Golden Hour), 0.70 (Night) — sun colour, fog colour and Volume profile change; rain toggle starts rain particles and changes fog density to 0.004.
- [ ] Petals: 600 petals visible near Blossom Avenue, falling and swaying, following the player when driving away, no petals stuck at y=0.
- [ ] Collectibles: drive through a petal (+25 coins) and a chai cup (+50 coins); coin balance increases; quit and reopen — collected items stay collected.
- [ ] Jump: drive off a ramp, airborne distance shown in log, best distance saved, 30 m jump grants 200 coins + 50 XP once.
- [ ] Speed trap: drive through at over 160 km/h, best speed saved, 150 coins granted once; drive through slowly, no reward.
- [ ] Photo spot: stop inside a spot for 1.5 s, discovery grants 100 coins, screenshot file appears in persistentDataPath.
- [ ] Race gate: drive into a gate, prompt appears, press E — PreRace loads and `desidrift_pending_track` equals the gate track.
- [ ] Traffic: 8 trucks drive the loop, slow near the player, do not drive through the player car, respawn on the far side.
- [ ] Ambience: wind and river loops audible, birds chirp in the day and stop at night, temple bell plays within 60 s.
- [ ] Scatter: pine/deodar/tea counts match the inspector, no floating trees (raycast to terrain), no overlapping trees closer than min spacing.
- [ ] Android: build Valley scene to a mid-range 4 GB phone, 30 FPS low mode holds, memory under 600 MB in profiler.

### Module 7 — Tracks and AI

- [ ] Spline: each track Rebuilds with TotalLength within 5% of the table (for example Blossom Avenue about 4,100 m); GetPointAtDistance(0) equals the start, GetClosestDistance returns a value that increases smoothly while driving.
- [ ] TrackDatabase: `GetById("neon_bazaar_night")` returns night=true, unlockLevel 6; `GetUnlocked(1)` returns only Blossom Avenue.
- [ ] TrackBuilder: Build each track — road mesh has a MeshCollider, guardrails on both sides, nitro pads, ramps and checkpoints are present and counted in the log.
- [ ] Race start: 3 s countdown, then Racing phase; player and 7 AI spawn on the grid, no overlap.
- [ ] Lap logic: drive one full lap, lap increments to 2, checkpoint index advances; drive a Sprint to the end, race finishes at 98% distance.
- [ ] Positions: overtake an AI, position number decreases; fall behind, it increases; position is stable, not flickering every frame.
- [ ] Elimination: start an Elimination race, last place each lap is eliminated and its car disappears; race ends when only the player remains or the player is eliminated.
- [ ] AI difficulty: Easy AI top speed is about 82% of base, Boss about 110%; Hard AI attempts takedowns within 9 m; Easy AI makes visible mistakes.
- [ ] Rubber-banding: fall 150 m behind, AI ahead slows; get 150 m ahead, AI behind speeds up; gap never exceeds the difficulty max distance by a large margin.
- [ ] AI wreck: ram an AI (Module 2 takedown path) or call `Wreck()` — AI slows to 25% for 3 s, then recovers.
- [ ] Nitro pad: drive over a pad, nitro increases by 35 (check with the Module 3 nitro gauge or the log line).
- [ ] Minimap: path texture draws the full track shape, player marker moves and rotates with heading, rival markers move.
- [ ] Results: finish 1st — 3 stars, +800 coins, +100 XP, Results scene loads; finish 4th — 1 star, +250 coins.
- [ ] All six tracks: start and finish a race on each, no missing checkpoints, no spline gaps, no AI stuck on a hairpin for more than 5 s.

## Next module

Module 8 (Game Modes + Career) can now build on `RaceManager`, `RaceTypeRules`, `TrackDatabase` and `RaceEventData` from Module 1.
