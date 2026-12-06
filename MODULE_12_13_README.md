# Desi Drift: Blossom Valley - Modules 12 and 13

Unity 2022.3 LTS, URP 14, C#, Android ARM64, IL2CPP, Vulkan + GLES3 fallback.
Target: mid-range phones (4 GB RAM), 60 FPS with a 30 FPS low mode, AAB under 150 MB base + Play Asset Delivery.

## Assumptions

- Module 1 services exist as specified: `ServiceLocator`, `ISaveService` (with `PlayerSaveData.graphicsPreset`, `musicVolume`, `sfxVolume`, `musicMuted`, `sfxMuted`), `IAudioService` (`PlayMusic` / `PlaySFX`, 8-source SFX pool), `PoolManager` (`CreatePool` / `Get` / `Release`), `GameStateMachine`.
- Audio clips, particle prefabs and music tracks are assigned in the inspector. Every script degrades gracefully when a clip or prefab is left unassigned (loops stay silent, spawns are skipped) instead of throwing.
- No real ads, IAP, Firebase or Sentry SDK is integrated in these modules. Ads/IAP remain Module 1 stubs; crash reporting is a file logger with an `ICrashReporter` interface for a real backend later.
- Keystore credentials are never stored in the repo. They come from environment variables at build time.
- Engine RPM, gear, slip, speed and race intensity are supplied by the car controller / race controller (Modules 2, 3, 7). These modules only consume those values through the public methods documented on each class.
- URP Volume profile is created at runtime if missing, so the post-process presets work in a fresh URP project with no pre-made profile asset.

## Folder tree (new in Modules 12-13)

```
Assets/_Project/
  Scripts/
    Audio/
      EngineAudio.cs
      TireAudio.cs
      NitroAudio.cs
      CrashAudio.cs
      TakedownAudio.cs
      AmbienceAudio.cs
      AdaptiveMusicManager.cs
    VFX/
      VFXManager.cs
      PostProcessPresets.cs
      PetalParticleSystem.cs
      SpeedLinesEffect.cs
      CameraShake.cs
    Optimization/
      GraphicsPresetManager.cs
      PerformanceMonitor.cs
      MemoryBudget.cs
      BuildConfig.cs
      CrashReportingStub.cs
      PlayStoreListing.cs
      QAMatrix.cs
  Editor/
    DesiDriftBuild.cs
play_store_listing.txt
qa_matrix.csv
build_checklist.md
MODULE_12_13_README.md (this file)
```

## Files created (22 total)

C# scripts (18): 7 Audio, 5 VFX, 6 Optimization, 1 Editor build script.
Project files (4): `play_store_listing.txt`, `qa_matrix.csv`, `build_checklist.md`, `MODULE_12_13_README.md`.

## Module 12 - Audio + VFX: what each script does

| Script | Job |
|---|---|
| EngineAudio.cs | Looping engine + turbo whine. Pitch/volume curves over RPM 0..1, gear-shift pitch dip + blip. `SetEngineState(rpm, gear, throttle)`, `StartEngine` / `StopEngine` / `Rev`. |
| TireAudio.cs | Looping screech. `SetSlip(0..1)` drives volume/pitch curves; silent below 0.05 slip. |
| NitroAudio.cs | Whoosh one-shot, looping roar with fade in/out, Perfect Burn sting, Dhamaka sting + roar burst. `StartRoar` / `StopRoar` / `PlayPerfectBurn` / `PlayDhamaka`. |
| CrashAudio.cs | Light/medium/heavy impact by intensity, scrape, landing. Through `IAudioService` so SFX volume/mute apply; local fallback source if the service is not registered. |
| TakedownAudio.cs | Takedown impact + sting, wrecked, near-miss, combo sting (pitch rises with combo count), meme-moment sting. |
| AmbienceAudio.cs | Wind, birds (day), crickets (night), rain, temple bells every 25-70s. Driven by `TimeOfDay` (0..24) and `RainAmount` (0..1). |
| AdaptiveMusicManager.cs | Hub / race / results / menu tracks with 1.5s crossfade. Race adds drums + lead layers whose volume follows `SetRaceIntensity(intensity, position, totalRacers)`. |
| VFXManager.cs | Pooled petal bursts, tire smoke, sparks, crash debris, takedown explosions, attachable nitro flames. Uses `PoolManager`; falls back to Instantiate/Destroy in test scenes. |
| PostProcessPresets.cs | Day, Golden Hour, Night Neon, Rain presets (exposure, saturation, contrast, bloom, vignette, fog, white balance). `ApplyPreset` blends over 2s; `ApplyPresetImmediate` snaps. Creates Volume overrides if missing. |
| PetalParticleSystem.cs | Procedural falling petals, no prefab needed. Sine sway, recycles inside a box around the follow target, density scales with graphics preset. |
| SpeedLinesEffect.cs | Builds a radial streak texture in code, draws it on a full-screen UI Image. Alpha/rotation follow speed; extra alpha on nitro. |
| CameraShake.cs | Trauma-based shake (trauma squared). `AddShake`, `AddCrashShake`, `AddTakedownShake`, `AddLandingShake`, `AddNitroShake`. Put on a child transform under the camera rig. |

## Module 13 - Optimization + Release: what each script does

| Script | Job |
|---|---|
| GraphicsPresetManager.cs | Low / Medium / High presets + auto-detect from `SystemInfo.systemMemorySize`, `processorCount`, `graphicsMemorySize`. Persists to `SaveService.graphicsPreset` or PlayerPrefs. |
| PerformanceMonitor.cs | Rolling FPS / frame-time, dynamic resolution (URP renderScale steps of 0.1), `Application.lowMemory` handling, debug overlay in debug builds. |
| MemoryBudget.cs | Budgets: total app 700 MB, textures 256 MB, audio 64 MB, meshes 96 MB, managed heap 128 MB, gfx driver 180 MB. `CheckBudgets()` logs breach or OK. |
| BuildConfig.cs | Single source of truth for build settings: package, version, SDK levels, 150 MB AAB budget, PAD pack names, ASTC / shader-stripping / batching constants. No UnityEditor references. |
| CrashReportingStub.cs | `ICrashReporter` + `FileCrashReporter` (rotating log in persistentDataPath, 512 KB cap). Hooks `Application.logMessageReceived`. `CrashReportingStub` MonoBehaviour registers it once. |
| PlayStoreListing.cs | Store title, short/long descriptions EN + HI, keywords, category, content-rating and privacy notes. Same text as `play_store_listing.txt`. |
| QAMatrix.cs | 14-device test matrix (4 GB / 6 GB / 8 GB / 12 GB, Snapdragon 7/8, Exynos, Dimensity, Tensor, Helio; Android 13-15; phones + tablets) and 12 test areas. `ToCsv()` matches `qa_matrix.csv`. |
| Editor/DesiDriftBuild.cs | Menu `Desi Drift / Build Android AAB (Release)`, `Build Android APK (Debug)`, `Apply Android Player Settings`. Keystore from env vars only; unsigned warning build if unset. Warns if AAB exceeds 150 MB. |

## Graphics presets

| Setting | Low | Medium | High |
|---|---|---|---|
| Target FPS | 30 | 60 | 60 |
| URP render scale | 0.65 | 0.80 | 1.00 |
| MSAA | 0x | 2x | 4x |
| Shadows | Off | On, Medium, 60 m | On, High, 100 m |
| Particles | 40% | 70% | 100% |
| Texture quality (master limit) | 2 | 1 | 0 (full) |
| Bloom | Off | On | On |
| Max pixel lights | 1 | 2 | 4 |
| HDR | Off | Off | On |

Auto-detect: RAM <= 3 GB or <= 4 CPU cores or low GLES3 GPU = Low; RAM >= 8 GB and >= 8 cores and GPU >= 2 GB = High; everything else = Medium.

## Unity setup steps

### Audio
1. Window > Package Manager: confirm TextMeshPro and Addressables are installed (Module 1).
2. Create an Audio Mixer (Assets > Create > Audio Mixer) with groups Master, Music, SFX, Ambience. Route `AudioService` sources to it when wiring Module 1 audio (optional; scripts work without it).
3. Import engine loop, turbo whine, gear-shift, tyre screech, nitro whoosh/roar, impact, sting, bell, bird, wind, rain and music clips as loops where noted. Set music clips to Streaming, SFX to Decompress on Load, ambience loops to Streaming.
4. On the player car prefab: add `EngineAudio` (assign engine loop + whine + shift clip), `TireAudio` (screech clip), `NitroAudio` (whoosh + roar + perfect-burn + dhamaka clips), `CrashAudio`, `TakedownAudio`. On rivals, add `EngineAudio` + `TireAudio` only.
5. In the hub scene: add an empty `Ambience` GameObject with `AmbienceAudio` (wind, birds, crickets, rain, bell clips) and call `StartAmbience(10f, 0f)` on load.
6. In the Boot scene: add `AdaptiveMusicManager` (hub, race, drums, lead, results, menu clips) and call `SetContext(MusicContext.Menu)` after services initialise; call `SetContext(Race)` on race start and `SetRaceIntensity` every frame from the race controller.

### VFX
7. Create a URP Volume on the race/hub camera rig (GameObject > Rendering > Volume, Global, new profile) and add `PostProcessPresets` to the same object. Set starting preset to Day.
8. Create particle prefabs for petal burst, tire smoke, sparks, nitro flame, crash debris and takedown explosion (ParticleSystem, pink/white/grey/orange as appropriate, Play On Awake off, Stop Action None). Assign them to `VFXManager` and add `VFXManager` to the race scene root. It registers pools on Awake.
9. Add `PetalParticleSystem` to the hub scene and to each track scene; set its follow target to the player car / hub camera.
10. Add `SpeedLinesEffect` to the race scene (it finds the HUD Canvas automatically) and `CameraShake` to a child transform under the race camera rig. Wire them from the race controller: `SetSpeed(speed01, nitroActive)` every frame; `AddCrashShake` / `AddTakedownShake` on those events.

### Optimization
11. In the Boot scene: add `GraphicsPresetManager` (auto-detects and applies on Awake), `PerformanceMonitor` (DontDestroyOnLoad, dynamic resolution on), and `CrashReportingStub`.
12. Project Settings > Player > Android: confirm settings match `BuildConfig` (package `com.pandit.desidrift`, min SDK 24, target SDK 34, IL2CPP, ARM64, Vulkan then GLES3). Or run menu Desi Drift / Apply Android Player Settings.
13. Project Settings > Quality: set the three preset levels to match the table above (shadow distance, pixel lights, texture quality). URP asset: enable/disable HDR per preset at runtime via `GraphicsPresetManager`.
14. Textures: set all textures to ASTC 6x6, max 1024 (2048 for hero car/character textures only), mipmaps on. UI textures: ASTC, no Crunch.
15. Project Settings > Graphics: enable shader stripping for unused variants; remove unused shader keywords. Project Settings > Player: enable Static Batching, GPU Instancing where used.
16. Play Asset Delivery: Window > Asset Management > Addressables > Groups. Create groups `tracks_fast_follow` (Delivery: Fast Follow), `music_on_demand` and `characters_on_demand` (Delivery: On Demand). Move track scenes and music clips into them; keep Boot/MainMenu/Garage/core audio in the install-time group. Build Addressables before the AAB.
17. Set keystore env vars before a store release (do not commit them):
    `DESI_DRIFT_KEYSTORE_PATH`, `DESI_DRIFT_KEYSTORE_PASS`, `DESI_DRIFT_KEY_ALIAS`, `DESI_DRIFT_KEY_PASS`.
    Then run menu Desi Drift / Build Android AAB (Release). Output goes to `Builds/Android/desi-drift-release.aab`.
18. Copy the store text from `play_store_listing.txt` into Play Console; use `qa_matrix.csv` to track device testing and `build_checklist.md` for the release gate.

## Test checklist

- Engine: RPM 0 to 1 raises pitch smoothly, gear change dips pitch and plays the blip, engine stops cleanly on race end.
- Tyres: no screech on straights, screech volume rises with slip while drifting, stops within 0.5s of regaining grip.
- Nitro: whoosh on activation, roar fades in/out, Perfect Burn and Dhamaka stings play, no roar leak after race end.
- Crash/takedown: light tap = light clip, wall hit = heavy clip, takedown plays impact + sting + meme sting, near-miss plays whoosh.
- Ambience: birds audible at 10:00, crickets at 22:00, bell every 25-70s, rain loop rises with rain amount and ducks birds.
- Music: hub to race crossfades without a cut, drums enter at mid intensity, lead enters at high intensity, results music plays on the results screen.
- VFX: petal burst, tire smoke, sparks, debris and takedown explosion all spawn; nitro flame attaches to exhaust and stops; no allocation spike over 20 spawns.
- Post-process: Day, Golden Hour, Night Neon, Rain all render; blending takes about 2s with no pop; fog density/colour change per preset.
- Petals: visible in hub, follow the player, density drops on Low preset.
- Speed lines: invisible below 55% speed, visible at top speed and on nitro, hidden on pause.
- Camera shake: crash and takedown shake hard, nitro shakes lightly, camera returns exactly to base when trauma decays.
- Graphics: Low = 30 FPS, Medium/High = 60 FPS; preset applies immediately and persists after restart; auto-detect picks Low on a 4 GB phone.
- Performance: sustained FPS within target minus 5 for 60s; render scale drops after two low windows and recovers; low-memory event drops to minimum scale without a crash.
- Memory: `MemoryBudget.CheckBudgets()` returns true after 3 consecutive races.
- Build: AAB builds from the menu, size under 150 MB, installs on a 4 GB phone, first launch reaches Main Menu in under 5s on Low.
- Crash log: forced test exception via `CrashReportingStub.LogTestException()` appears in `persistentDataPath/crash_log.txt`.
- QA: every row in `qa_matrix.csv` marked Tested with a Result, and every item in `build_checklist.md` checked before promoting to production.
