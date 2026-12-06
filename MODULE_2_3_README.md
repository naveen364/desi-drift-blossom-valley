# Desi Drift: Blossom Valley — Modules 2 and 3

Unity 2022.3 LTS, URP, C#, Android ARM64, IL2CPP. Modules 2 (Driving + Controls) and 3 (Nitro System).
Module 1 is the prerequisite: namespaces `DesiDrift.Core`, `DesiDrift.Data`, `DesiDrift.Services`, `DesiDrift.UI`,
`ServiceLocator`, `EventBus`, `GameStateMachine`, `SaveService` (`PlayerSaveData` with `controlMode`,
`autoDriveAssist`, `carProgress`), `EconomyService`, `AudioService` (`IAudioService`), `InputService`
(`IInputService`), `AnalyticsService`, Ads/IAP stubs, `SceneLoader`, `PoolManager`, `AddressablesLoader`,
and data SOs `CarData`, `CharacterData`, `TrackData`, `RaceEventData`.

## Assumptions

- Custom raycast arcade model was chosen over WheelColliders (see below). No WheelColliders are used.
- One player car plus up to 7 rivals. Full rival racing-line AI is Module 7; Module 2 ships a
  `RivalCar` that implements `ITakedownTarget` so takedowns, near-misses, shockwaves and stunts work
  now, and Module 7 AI will implement the same interface.
- Nitro is hold-to-burn by default. Tap-to-toggle is supported: set `NitroSystem.holdToBurn = false`.
- Perfect Burn sweet spot is 0.72–0.92 on a 1.6 s ping-pong bar. Dhamaka needs a full tank and has an 8 s cooldown.
- Nitro tiers come from `CarProgress.stars` in `SaveService`: 0 stars = Tier 1, 1 = Tier 2, 2 = Tier 3,
  3 = Tier 4, 4–5 = Tier 5. Each tier adds 10 to max tank. No separate currency is charged in this module;
  star upgrades are priced in Module 4 / Module 10.
- Default starting nitro is 30/100. Speeds are in km/h on the HUD, m/s internally.
- Touch controls are built for landscape racing. Auto-Drive Assist is the default control mode.
- URP Volume post-processing is optional: `NitroFX` guards for a missing profile and still works
  (flames, speed lines, audio, FOV) without it.
- Layers expected: `Player` for the player car, `Rival` for rivals, `Ground` / `Default` for track.
  `NitroPad` uses a trigger collider; rivals use normal colliders so `OnCollisionEnter` fires.

## Why custom raycast instead of WheelColliders

WheelColliders are a full Pacejka-style simulation: they are twitchy at arcade speeds, expensive
on 4 GB phones (one collider + friction solve per wheel, per FixedUpdate), hard to tune for forgiving
drift, and their grip changes with Unity version. The raycast model here does 4 short raycasts per
car per FixedUpdate, applies spring + damper force at each wheel point, splits velocity into forward
and lateral parts and damps the lateral part by a single grip number. That gives: predictable drift
(reduce grip to 36%), predictable high-speed stability (steer angle falls with speed, downforce rises
with speed), cheap airborne detection (fewer than 2 wheels grounded), and one place to tune everything
from `CarData`. It is the standard approach for mobile arcade racers targeting 60 FPS on mid-range phones.

## Folder tree (Modules 2 + 3 only)

```
Assets/_Project/Scripts/
  Driving/
    ArcadeCarController.cs   # raycast suspension, accel, brake, steering, grip, drift, airborne
    CarRuntimeStats.cs       # CarData + CarProgress -> runtime stats, nitro tier table
    CarCamera.cs             # follow, look-ahead, FOV kick, shake
    DriftSystem.cs           # drift charge 0-100, score, nitro + mini-boost on release
    TakedownSystem.cs        # ram -> wreck, slow-mo, +150 score, +25 nitro
    StuntSystem.cs           # barrel roll / 360 spin on ramps, bonus nitro
    RivalCar.cs              # ITakedownTarget + minimal rival (Wreck, shockwave, slow)
    NearMissDetector.cs      # overlap check, +8 nitro per near-miss
    TouchControls.cs         # hold buttons, tilt, auto-assist steering, Dhamaka button
    ControlSettings.cs       # SaveService controlMode / autoDriveAssist load + save
    RaceCarFactory.cs        # builds a complete player car from CarData (or placeholder cube)
  Nitro/
    NitroSystem.cs           # tank 0-100, burn, fill sources, Perfect Burn hook, events
    NitroFX.cs               # blue/orange flames, speed lines, URP vignette/chromatic, roar
    PerfectBurn.cs           # 0-1 ping-pong timing bar, sweet spot, 2 s 1.22x boost
    DhamakaBurst.cs          # full-tank burst 2.1x for 3 s, 18 m shockwave, 8 s cooldown
    NitroPad.cs              # trigger pad, +35 nitro, small boost, 3 s cooldown, emissive
  UI/
    NitroHUD.cs              # gas canister gauge, tier text, Perfect Burn bar, Dhamaka glow
    RaceHUD.cs               # speedometer, drift charge, score, takedowns, position, lap, popups
MODULE_2_3_README.md         # this file
```

## Files created

- `Assets/_Project/Scripts/Driving/ArcadeCarController.cs`
- `Assets/_Project/Scripts/Driving/CarRuntimeStats.cs`
- `Assets/_Project/Scripts/Driving/CarCamera.cs`
- `Assets/_Project/Scripts/Driving/DriftSystem.cs`
- `Assets/_Project/Scripts/Driving/TakedownSystem.cs`
- `Assets/_Project/Scripts/Driving/StuntSystem.cs`
- `Assets/_Project/Scripts/Driving/RivalCar.cs`
- `Assets/_Project/Scripts/Driving/NearMissDetector.cs`
- `Assets/_Project/Scripts/Driving/TouchControls.cs`
- `Assets/_Project/Scripts/Driving/ControlSettings.cs`
- `Assets/_Project/Scripts/Driving/RaceCarFactory.cs`
- `Assets/_Project/Scripts/Nitro/NitroSystem.cs`
- `Assets/_Project/Scripts/Nitro/NitroFX.cs`
- `Assets/_Project/Scripts/Nitro/PerfectBurn.cs`
- `Assets/_Project/Scripts/Nitro/DhamakaBurst.cs`
- `Assets/_Project/Scripts/Nitro/NitroPad.cs`
- `Assets/_Project/Scripts/UI/NitroHUD.cs`
- `Assets/_Project/Scripts/UI/RaceHUD.cs`

## Key code summary

- `ArcadeCarController`: Rigidbody + 4 raycast wheels. Spring force = compression x stiffness,
  damper = vertical velocity x damping. Engine force capped by `TopSpeedMs x NitroBoostMultiplier`.
  Steering angle falls with speed. Lateral velocity is damped by grip (full) or drift grip (36%).
  Drift needs speed above 55 km/h, steering above 0.25, and drift held. Airborne when fewer than
  2 wheels are grounded; `OnBecameAirborne` / `OnLanded(airTime)` events feed stunts.
- `CarStatsResolver.FromCarData`: top speed, acceleration, handling, grip, nitro power and capacity
  from `CarData`, scaled by stars (+6% per star) and by per-stat upgrade levels (+4–5% per level).
- `DriftSystem`: charge fills at 34/s, faster with drift angle and speed. On release, charge 25+
  converts to nitro (28 at full charge) and charge 80+ gives a 0.7 s mini-boost. Score 120/s.
- `TakedownSystem`: `OnCollisionEnter` and `OnTriggerEnter` both call `TryTakedown`. Needs player
  above 70 km/h, at least 18 km/h faster than the rival, and a front/side ram angle. Wrecks the rival
  for 3.5 s, slow-mo 0.25x for 0.6 s real time, +150 score, +25 nitro, sting via `IAudioService`.
- `StuntSystem`: accumulates yaw and roll from rotation deltas while airborne. On landing, yaw
  300+ degrees = 360 Spin (+200, +22 nitro), roll 300+ = Barrel Roll (+300, +30 nitro). Air time
  alone fills nitro at 10/s after 0.45 s.
- `CarCamera`: SmoothDamp follow at offset (0, 2.6, -7.5), look-ahead grows with speed, FOV 62 base
  + 8 at top speed + 6 drifting + 16 on nitro, Perlin shake scaled by speed / drift / nitro.
- `TouchControls` / `ControlSettings`: `HoldButton` implements pointer down/up/exit and feeds
  `IInputService.SetTouchSteering / SetTouchDrift / SetTouchNitro / SetTouchBrake`. Auto-Assist
  auto-accelerates and smooths/centres steering; Manual shows left/right/brake buttons; Tilt uses
  `Input.acceleration.x`. Mode is persisted in `SaveService.Data.controlMode` (0 Auto, 1 Manual, 2 Tilt).
- `NitroSystem`: tank 0–100, drain 32/s while burning, boost 1 + nitroPower x 0.055 (about 1.28x at
  power 5). Fill sources are a single `AddNitro(amount, NitroFillSource)` path so drift, near-miss,
  takedown, air time, pads and stunts all publish `NitroFilledEvent`. Release while burning evaluates
  Perfect Burn. `ConfigureFromStats` sets max tank and boost from the car.
- `PerfectBurn`: ping-pong bar, 1.6 s cycle, sweet spot 0.72–0.92. A perfect release gives 2 s at
  1.22x on top of the normal burn multiplier.
- `DhamakaBurst`: only when tank is full and cooldown is clear. Consumes the whole tank, 2.1x boost
  for 3 s, `Physics.OverlapSphere` 18 m pushes every non-wrecked rival with 900 impulse and slows it,
  camera shake impulse, 8 s cooldown. Triggered by the Dhamaka button, the B key, or `DhamakaRequestedEvent`.
- `NitroPad`: trigger collider, +35 nitro and a 0.8 s +4 m/s boost, 3 s per-pad cooldown, emissive
  colour flips from cyan to grey while cooling.
- `NitroFX`: blue flames while burning, orange flames on Perfect Burn / Dhamaka, speed-line particles
  above 40% FX amount, URP Vignette up to 0.45 and Chromatic Aberration up to 0.6, looping roar whose
  pitch rises with speed and volume follows burn state. FOV widening itself lives in `CarCamera`.
- `NitroHUD` / `RaceHUD`: canister fill + percent + tier text, Dhamaka glow when ready, Perfect Burn
  bar visible only while burning, speed in km/h, drift charge bar, score, takedown count, position,
  lap, and a 1.6 s popup line for takedowns, stunts, drift rewards, Perfect Burn and Dhamaka.

## Unity setup steps

1. Open the Module 1 project. Confirm it compiles with no errors before adding these files.
2. Copy the `Driving/`, `Nitro/` and `UI/` files above into `Assets/_Project/Scripts/`. No WheelColliders:
   do not add any WheelCollider components. The car uses a Rigidbody plus 4 empty wheel-point Transforms.
3. Layers: add `Player` and `Rival` layers (Edit > Project Settings > Tags and Layers). Set the player
   car layer to `Player`, rivals to `Rival`. Ground/track colliders stay on `Default` or a `Ground` layer
   included in `ArcadeCarController.groundMask`.
4. Player car prefab: create an empty GameObject, add Rigidbody (mass 1200, drag 0.12, angular drag 1.2,
   interpolation Interpolate, collision detection Continuous Dynamic), add a BoxCollider for the body,
   add 4 empty child Transforms at (-0.85, 0.45, 1.35), (0.85, 0.45, 1.35), (-0.85, 0.45, -1.35),
   (0.85, 0.45, -1.35) and assign them to `ArcadeCarController.wheelPoints` in that order (front-left,
   front-right, rear-left, rear-right). Or call `RaceCarFactory.BuildPlayerCar(carData, spawnPoint)` at
   race start and it creates the wheel points, body placeholder, and wires every system for you.
5. On the same player root, add: `ArcadeCarController`, `NitroSystem`, `DriftSystem`, `TakedownSystem`,
   `StuntSystem`, `NearMissDetector`, `NitroFX`, `PerfectBurn`, `DhamakaBurst`. Set
   `ArcadeCarController.carData` to the selected `CarData` and call `ApplyCar(car, progress)`; call
   `NitroSystem.ConfigureFromStats(controller.Stats)`. `RaceCarFactory` does all of this.
6. Rival prefab: Rigidbody + collider + `RivalCar` (set `displayName`, `SetSpeedKmh`). No driving script
   is needed until Module 7; `RivalCar` is the takedown/shockwave target. Give rivals a non-trigger
   collider so `TakedownSystem.OnCollisionEnter` fires.
7. Camera: in the Race scene, add a Camera with `CarCamera`, set `target` to the player car transform,
   `car` to its `ArcadeCarController`, and drag the `DhamakaBurst` into `dhamaka` if you want the camera
   shake impulse on Dhamaka (or leave it and the camera still shakes from nitro/drift).
8. URP Volume (optional but recommended): GameObject > Rendering > Volume, set Mode Global, add a new
   Volume Profile, add Vignette and Chromatic Aberration overrides (both disabled by default is fine;
   `NitroFX` drives their intensity). Assign the Volume to `NitroFX.postVolume`.
9. Nitro FX: on the player root, create two ParticleSystems for `blueFlames` and `orangeFlames` at the
   rear (exhaust), one for `speedLines` around the camera, and assign a looping roar clip to
   `NitroFX.nitroRoarClip`. Assign `leftExhaust` / `rightExhaust` if you want flame positions later;
   the systems play/stop from `NitroFX` either way.
10. Nitro pads: create a flat box on the track, add a trigger BoxCollider, add `NitroPad`, assign a
    Renderer for the emissive colour change. Duplicate for each pad on a track.
11. Race HUD Canvas (landscape, safe-area aware): add `RaceHUD` and `NitroHUD` to the Canvas. Wire
    `RaceHUD.playerCar / nitro / perfectBurn / dhamaka / drift / takedown`, and `NitroHUD.canisterFill`
    (Image, Fill Method Vertical or Radial), `tankPercentText`, `tierText`, `perfectBurnFill`,
    `perfectBurnBarRoot`, `dhamakaReadyGlow`. `RaceHUD.Awake` calls `NitroHUD.Bind(...)` for you.
12. Touch controls Canvas: add `TouchControls` and `ControlSettings`. Wire `leftButton`, `rightButton`,
    `brakeButton`, `driftButton`, `nitroButton`, `dhamakaButton`, plus `autoDriftButton` /
    `autoNitroButton` for Auto mode, and `manualControlsRoot` / `autoControlsRoot` groups. Put
    `ControlSettings` on a persistent GameObject in the Race scene (or the Boot scene next to
    `GameManager`) so the mode loads from `SaveService` on start.
13. Settings screen: add three buttons calling `ControlSettings.SetControlMode(0/1/2)` and a toggle
    calling `SetAutoDriveAssist(bool)`. The display name is `ControlSettings.ModeDisplayName()`.
14. Player Settings check: Scripting Backend IL2CPP, ARM64, Vulkan then GLES3, target frame rate 60
    (already set by Module 1 `GameManager`).

## Test checklist

- Drive: car accelerates from a standstill, reaches roughly its `CarData.topSpeedKmh`, brakes to a
  stop, steers left/right, and does not flip at full speed on a flat straight.
- Raycast suspension: drive over a small bump/ramp; all 4 wheels stay visually planted, car does not
  sink through the ground, and `GroundedWheelCount` reads 4 on flat ground in the Inspector.
- High-speed stability: at top speed, steering is noticeably less twitchy than at 60 km/h, and the car
  does not spin from a single full-lock input.
- Drift: above 55 km/h, hold drift + steer; car slides, drift angle shows, charge bar fills, releasing
  drift grants nitro and (at 80+ charge) a short speed boost. Below 55 km/h drift does not engage.
- Drift HUD: charge bar fills while drifting, empties on release, score popup shows nitro gained.
- Takedown: ram a rival from the front/side at 70+ km/h and 18+ km/h faster; rival wrecks and spins,
  slow-mo plays for about 0.6 s, popup reads TAKEDOWN, score +150, nitro +25. Ramming slowly, or a
  slower rival, does not trigger it. Two takedowns within 1.2 s only count once.
- Near-miss: pass within 2.6 m of a rival at 40+ km/h and at least 5 km/h faster; nitro +8, no wreck.
- Stunts: drive off a ramp, rotate 360 degrees in the air, land; popup reads 360 Spin, +200, +22 nitro.
  A barrel roll gives +300 and +30 nitro. Air time alone (no spin) still fills nitro at 10/s.
- Camera: FOV widens on nitro, widens slightly on drift, shake increases with speed, camera follows
  smoothly and looks ahead of the car. No clipping through the car at the default offset.
- Auto-Drive Assist: default mode, car auto-accelerates with no throttle input, steering is smoothed
  and centres itself, tap drift and tap nitro buttons work.
- Manual: switch to Manual Buttons in settings, left/right buttons steer, brake button stops the car,
  drift and nitro buttons work, setting persists after closing and reopening the game.
- Tilt: switch to Tilt, tilt the device (or simulate with `Input.acceleration` in the editor via a test
  harness); steering follows tilt, dead zone near centre does nothing.
- Nitro burn: hold nitro with tank above 0; speed rises, blue flames play, speed lines appear, vignette
  and chromatic aberration rise, roar pitch rises with speed, FOV widens, tank drains at 32/s, burning
  stops at 0 and does not go negative.
- Nitro fill: drift, near-miss, takedown, air time and a nitro pad each raise the tank; the HUD percent
  and fill match the tank value in the Inspector.
- Perfect Burn: hold nitro, watch the timing bar ping-pong, release inside the gold 0.72–0.92 zone;
  popup reads PERFECT BURN and boost is visibly stronger for 2 s. Release outside the zone: no popup,
  normal boost only.
- Dhamaka: fill the tank to 100%; Dhamaka glow/button lights up; trigger it; tank empties, boost is
  much stronger for 3 s, nearby rivals are pushed away and slowed, cooldown blocks a second trigger
  for 8 s, triggering with a half-full tank does nothing.
- Nitro pad: drive over a pad; +35 nitro, small boost, pad turns grey for 3 s and does not retrigger.
- Nitro tiers: set a car's `CarProgress.stars` to 2 in the save file, reload; HUD tier text reads T3
  and max tank is 120 instead of 100.
- Performance: on a 4 GB mid-range phone, Race scene holds 60 FPS in Medium quality with one player
  car and 7 rivals; no per-frame allocations spike in the Profiler from these systems (raycasts are
  4 per car per FixedUpdate; `OnTankChanged` is the only per-frame event and only updates UI fields).
- Regression: quitting to Main Menu and re-entering a race resets tank to 30, drift charge to 0,
  takedown count to 0, and `Time.timeScale` back to 1 (no slow-mo leak after a takedown).

## What is intentionally not in this module

- Rival racing-line AI, rubber-banding and race positions (Module 7). `RivalCar` is a test target only.
- Tracks, checkpoints, minimap, laps (Module 7). Test on a flat ground plane with ramps and pads.
- Garage upgrade UI and nitro tier purchase UI (Modules 4 and 10). Tier maths is here; the shop is not.
- Character abilities (Module 5). `Chai Break` nitro refill and the other passives will call
  `NitroSystem.AddNitro` / `DhamakaBurst` / `TakedownSystem` through the same public methods used here.
- Music and engine audio beyond the nitro roar (Module 12). Engine sound will read
  `ArcadeCarController.SpeedNormalized` the same way `NitroFX` already does.
