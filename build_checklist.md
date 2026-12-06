# Desi Drift: Blossom Valley - Build / Release Checklist

Package: `com.pandit.desidrift` | Version: 1.0.0 (bundleVersionCode 1) | Min SDK 24, Target SDK 34

## Pre-build
- [ ] All 7 scenes in Build Settings, Boot at index 0: Boot, MainMenu, CareerMap, Garage, PreRace, Race, Results
- [ ] Unity 2022.3 LTS, URP 14, IL2CPP, ARM64 only, Vulkan then GLES3
- [ ] No compile errors or warnings in player code (Editor warnings reviewed)
- [ ] Addressables groups built: install-time, tracks_fast_follow, music_on_demand, characters_on_demand
- [ ] Textures: ASTC 6x6, max 1024 (2048 hero only), mipmaps on, Crunch off for UI
- [ ] Shader stripping enabled: unused variants stripped, debug shaders stripped
- [ ] Static batching on for valley scenery, GPU instancing on for petals/trees, draw calls <= 120 target
- [ ] Save migration tested: old save_v1.json loads, corrupt save falls back to defaults + backup

## Build
- [ ] Run menu: Desi Drift / Apply Android Player Settings
- [ ] Keystore configured via env vars (never committed): DESI_DRIFT_KEYSTORE_PATH, DESI_DRIFT_KEYSTORE_PASS, DESI_DRIFT_KEY_ALIAS, DESI_DRIFT_KEY_PASS
- [ ] Run menu: Desi Drift / Build Android AAB (Release)
- [ ] Base AAB under 150 MB (BuildConfig.BaseAabBudgetBytes). If over, move tracks/music to PAD packs
- [ ] AAB installs on a 4 GB test phone; first launch reaches Main Menu in under 5s on Low, under 3s on High

## Performance (per device in qa_matrix.csv)
- [ ] 60 FPS sustained 60s on Medium/High; 30 FPS sustained on Low (tolerance: target minus 5)
- [ ] Dynamic resolution drops render scale under sustained low FPS and recovers
- [ ] Low-memory event: no crash, render scale drops, unused assets unloaded
- [ ] Memory within budget after 3 consecutive races: total allocated <= 700 MB, managed heap <= 128 MB, gfx driver <= 180 MB (see MemoryBudget.CheckBudgets)
- [ ] No crash after 10 races, background/foreground cycles, incoming call interruption

## Audio + VFX
- [ ] Engine pitch rises with RPM, gear-shift blip audible
- [ ] Tyre screech only while drifting/slipping, silent on straights
- [ ] Nitro whoosh + roar on burn, Perfect Burn and Dhamaka stings play
- [ ] Crash / takedown / near-miss sounds play, meme sting on big takedowns
- [ ] Hub ambience: birds by day, crickets at night, temple bell every 25-70s, wind + rain mix
- [ ] Adaptive music crossfades hub to race without a cut; drums/lead layers rise with intensity
- [ ] Petals visible in hub, density scales down on Low; tire smoke, sparks, nitro flames visible
- [ ] Speed lines appear above 55% speed and on nitro; camera shake on crash/takedown, none at rest
- [ ] Post-process presets render correctly: Day, Golden Hour, Night Neon, Rain (blend 2s, no pop)

## Gameplay / UX spot checks
- [ ] Safe area: HUD not clipped on notch / punch-hole phones
- [ ] Hindi + English strings present on all screens
- [ ] Offline play: career races work with no network
- [ ] Settings: graphics preset Low/Medium/High applies immediately and persists after restart
- [ ] Auto-detect: 4 GB phone starts on Low, 8 GB / 8-core phone starts on High

## Store
- [ ] Play Store listing copied from play_store_listing.txt (title, short/long description EN + HI, keywords)
- [ ] Store screenshots: phone 1080x1920 (min 2, max 8), tablet 7in + 10in if claiming tablet support
- [ ] Feature graphic 1024x500, app icon 512x512
- [ ] Privacy policy URL live, data safety form filled (no personal data in v1.0)
- [ ] Content rating questionnaire completed (Everyone, mild cartoon violence)
- [ ] Internal testing track first, then closed, then production. Monitor crash_log.txt reports for 48h before promoting.
