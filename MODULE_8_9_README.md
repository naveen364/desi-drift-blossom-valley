# Desi Drift: Blossom Valley — Modules 8 & 9

Game Modes + Career (Module 8) and UI/UX (Module 9).
Unity 2022.3 LTS, URP, C#, Android ARM64, IL2CPP.
Namespaces: `DesiDrift.Career`, `DesiDrift.Modes`, `DesiDrift.UI`.
Built on Module 1 (`DesiDrift.Core`, `DesiDrift.Data`, `DesiDrift.Services`).

## Assumptions

- Module 1 scripts are present in the Unity project under
  `Assets/_Project/Scripts/Core/`, `Scripts/Data/`, `Scripts/Services/`
  (ServiceLocator, EventBus, GameManager, GameStateMachine, SaveService /
  PlayerSaveData, EconomyService, AudioService, InputService, BaseScreen,
  CarData, CharacterData, TrackData, RaceEventData). NOTE: at the time of
  writing, those Module 1 files existed only in the Module 1 chat delivery,
  not on disk in this workspace — copy them in before opening the project
  in Unity, or nothing in Modules 2–13 will compile. This is the one
  blocking integration step, not a code gap in Modules 8/9.
- No server: daily events are seeded from the UTC date, limited-time events
  are an authored calendar, saves are local JSON (`career_save.json`,
  `rewards_save.json` in `Application.persistentDataPath`).
- `PlayerSaveData` (Module 1) has no blueprint/shard fields, so blueprints
  and shards are persisted by `RewardsManager` in `rewards_save.json`;
  career stars are persisted by `CareerManager` in `career_save.json` and
  mirrored into `PlayerSaveData.completedEventIds` / `eventStars`.
- Race scene / vehicle physics (Modules 2, 3, 7) drive `RaceHUD` through its
  public `Set*` methods and the `RaceSetup` / `RaceResult` structs; the
  Race scene calls `GameModeManager.SubmitResult()` at the finish line.
- TextMeshPro is installed (TMP Essentials imported). No external
  localization package is used.
- Parallel-module overlaps, kept intentionally separate: `Scripts/Economy/`
  (Module 10) also contains a `SeasonPassManager` and `DailyLoginSystem`
  in namespace `DesiDrift.Economy`; the Module 8 versions live in
  `DesiDrift.Career` (`SeasonPassData.cs`, `RewardsManager.ClaimDailyLogin`).
  They do not collide at compile time (different namespaces). Before
  release, pick one owner for season-pass state and one for daily login
  and delete the other — do not run both.
- `Scripts/UI/RaceHUD.cs` already existed from the Modules 2/3 work
  (driving-bound: speedometer, drift, takedown/stunt popups). It was
  extended in place for Module 9 (race timer, nitro gauge fill,
  minimap, nitro/drift/pause touch buttons) — not replaced — so its
  existing `ArcadeCarController` / `NitroSystem` wiring still works.

## Folder tree (files created / extended by Modules 8 & 9)

```
Assets/_Project/Scripts/
  Career/
    CareerManager.cs        # seasons, unlocks, stars, completion, career_save.json
    CareerMapUI.cs          # runtime node map (locked/available/completed/perfect)
    CareerSeasonData.cs     # ScriptableObject authoring asset for one season
    RewardsManager.cs       # race/star/daily-login rewards, blueprints, shards, season-pass claims
    SeasonPassData.cs       # SeasonPassData SO (30 tiers) + SeasonPassManager
  Modes/
    GameModeManager.cs      # all modes, RaceSetup, RaceResult, SubmitResult, Car Hunt
    DailyEventSystem.cs     # UTC-seeded daily events + limited-time event calendar
  UI/
    UIManager.cs            # screen stack, toast, portrait/landscape orientation
    UIStyleGuide.cs         # desi-pop colours, fonts, truck-art border spec
    LocalizationSystem.cs   # EN + HI dictionaries, LocalizedText component
    SafeAreaFitter.cs       # notch / gesture-bar safe-area fitting
    HomeScreen.cs           # Main Menu: header, PLAY, mode grid, daily login, season pass
    CareerMapScreen.cs      # hosts CareerMapUI + star-milestone claim
    GarageScreen.cs         # 360-degree turntable, stats, upgrades, paint, select
    ShopScreen.cs           # buy cars (coins/tokens), token packs (IAP stub), rewarded ad
    SettingsScreen.cs       # graphics, 30 FPS low mode, controls, language, volume
    PauseScreen.cs          # pause overlay: resume / restart / settings / quit
    ResultsScreen.cs        # stars, stats, rewards breakdown, animated XP bar
    RaceHUD.cs              # EXTENDED (was Modules 2/3): + timer, nitro gauge, minimap, touch buttons
```

## Career seasons table

| Season | Name (EN / HI) | Class | Stars to unlock | Events | Boss race (last event) |
|---|---|---|---|---|---|
| 1 | Blossom Beginnings / Blossom Shuruaat | D | 0 (open) | 8 | s1e8_boss_chai_chacha |
| 2 | Tea Garden Rush / Chai Bagh Daud | C | 12 | 8 | s2e8_boss_sharmaji |
| 3 | Monastery Climb / Math Chadhai | B | 12 | 8 | s3e8_boss_jugaad |
| 4 | Neon Bazaar Nights / Neon Bazaar Raatein | A | 12 | 8 | s4e8_boss_reel_queen |

- 32 events total, max 96 stars (3 per event).
- Event unlock: previous event in the season completed (1+ stars). Boss
  race: all earlier events in that season completed.
- Season unlock: 12+ stars in the previous season.
- Stars — Circuit / Sprint / Elimination / Takedown / Drift / Car Hunt:
  1st = 3, 2nd–3rd = 2, finished 4th+ = 1, DNF = 0.
  Time Trial: par time = track length x 45 s; <= par = 3, <= par x 1.10 = 2,
  <= par x 1.25 = 1. Drift: >= 15,000 = 3, >= 8,000 = 2, else 1.
  Takedown: >= 5 = 3, >= 3 = 2, else 1.
- Star milestone rewards (claim once): 12 stars = +20 Chai Tokens,
  24 = +5 Blossom Hatch blueprints, 48 = +50 tokens, 72 = +5 Rickshaw
  Racer blueprints, 96 = +100 tokens.
- Season Pass: 30 tiers, 200 XP each. Free track: coins, +10 tokens every
  5th tier. Premium track: tokens, Hyper Blossom blueprints, tier 30 =
  Hyper Blossom (S Class) car unlock. Premium product id:
  `season_pass_premium`.
- Daily login (7-day cycle): Day 1 +500 coins, Day 2 +2 blueprints,
  Day 3 +1,000 coins, Day 4 +10 tokens, Day 5 +5 Chai Chacha shards,
  Day 6 +2,000 coins, Day 7 +25 tokens. Streak resets if a day is missed.

## Game modes

| Mode | How to start | Win / scoring |
|---|---|---|
| Career | Career map node | Stars per table above; boss races gate seasons |
| Quick Race | Home > Quick Race | 8 racers, 2 laps, 1st = 3 stars (mode rewards only) |
| Elimination | Home > Elimination | 8 racers, 3 laps, last place eliminated per lap |
| Time Trial | Home > Time Trial | Solo, 1 lap, beat par time (track length x 45 s) |
| Takedown Challenge | Home > Takedown | 2 laps, target 5 takedowns for 3 stars |
| Drift Challenge | Home > Drift | 2 laps, target 15,000 drift score for 3 stars |
| Car Hunt | Home > Car Hunt | Beat the target car (finish 1st) to win that car |
| Daily Events | Home (3 per day, UTC-seeded) | Same as its base mode; +800–1,600 coins, +5–10 tokens |
| Limited-Time Events | Home banner when active | Blossom Festival Cup (6–13 Dec 2026), Chai Week Takedown (14–21 Dec 2026), New Year Drift Jam (28 Dec 2026–4 Jan 2027) |

## Screens

| Screen | Orientation | Notes |
|---|---|---|
| HomeScreen (MainMenu) | Portrait | Coins/tokens/level/XP header, PLAY (next career event), 6 mode buttons, daily login, season-pass bar, limited-event banner |
| CareerMapScreen (CareerMap) | Portrait | Season headers + event nodes, total stars, milestone claim |
| GarageScreen (Garage) | Portrait | Turntable (drag + slow auto-rotate), stats, upgrade stars, paint, buy with blueprints |
| ShopScreen (overlay) | Portrait | Car list with prices, token packs, rewarded ad +500 coins |
| SettingsScreen (overlay) | Portrait | Graphics Low/Med/High, 30 FPS toggle, control mode, auto-drive, EN/HI, music/SFX volume + mute |
| PauseScreen (Race overlay) | Landscape | Resume / Restart / Settings / Quit, freezes `Time.timeScale` |
| ResultsScreen (Results) | Portrait | Win/lose, stars, position/time/takedowns/drift, rewards list, animated XP bar, Next/Retry/Menu |
| RaceHUD (Race) | Landscape | Speedometer + needle, nitro gauge, Perfect Burn prompt, position, lap, timer, minimap dots, drift score, takedown popups, nitro/drift/pause buttons |

## Unity setup steps

1. Copy the Module 1 scripts into `Scripts/Core/`, `Scripts/Data/`,
   `Scripts/Services/` (see Assumptions). Open the project in Unity
   2022.3 LTS; confirm zero compile errors before adding scenes.
2. Canvas setup: one Canvas per menu scene (MainMenu, CareerMap, Garage,
   Results). Canvas Scaler: Scale With Screen Size, reference resolution
   1080 x 1920 portrait, Match Width Or Height = 0. Race / PreRace scenes:
   reference resolution 1920 x 1080 landscape, Match = 1. `UIManager`
   switches these automatically on state change.
3. Add a `SafeAreaFitter` to the full-screen root panel of every Canvas.
4. Create a persistent `GameManager` GameObject in the Boot scene with
   `GameManager`, `GameStateMachine`, `PoolManager` (Module 1), plus
   `CareerManager`, `RewardsManager`, `SeasonPassManager`,
   `GameModeManager`, `DailyEventSystem`, `UIManager`. Mark the Boot scene
   first in Build Settings.
5. TMP font setup: Window > TextMeshPro > Font Asset Creator; create a
   bold rounded sans for headings and a regular weight for body. Assign
   them to `UIStyleGuide.HeadingFont` / `BodyFont` at runtime (or leave
   null — TMP defaults are used). For Hindi, use a Devanagari-capable
   font (e.g. Noto Sans Devanagari) as a TMP fallback font asset, or Hindi
   labels will render as boxes.
6. Home scene: add `HomeScreen` to the MainMenu Canvas, wire the header
   texts, PLAY/mode buttons, daily-login and season-pass UI in the
   inspector. Add `ShopScreen` and `SettingsScreen` to the same Canvas
   (hidden by default); they are shown via `UIManager.ShowScreen<T>()`.
7. CareerMap scene: add `CareerMapScreen` + `CareerMapUI` with a
   ScrollRect content root. Leave `nodePrefab` empty to use the built-in
   code-generated nodes, or assign a prefab with a Button, Image and two
   TextMeshProUGUI children (title, stars) plus an optional `BossTag` child.
8. Garage scene: add `GarageScreen`, assign the 12 `CarData` assets to
   `allCars`, assign an empty `showroomRoot` transform. Paint buttons:
   5 buttons in order (body, pink, gold, blue, green).
9. Race scene: add `RaceHUD` to the landscape Canvas, wire speed text /
   needle, nitro fill, position/lap/timer texts, minimap root, popup
   root + `popupPrefab`, nitro/drift/pause buttons. Wire
   `playerCar` (ArcadeCarController), `nitro` (NitroSystem),
   `drift` (DriftSystem), `takedown` (TakedownSystem) from Module 2/3.
   Add `PauseScreen` (hidden) to the same Canvas.
10. Results scene: add `ResultsScreen`, wire title/position/star images/
    stats/rewards/XP slider and the three buttons. It reads
    `RaceSetup.LastResult` automatically on enable.
11. Career content: create 32 `RaceEventData` assets with the event ids in
    the seasons table (`s1e1_blossom_sprint` … `s4e8_boss_reel_queen`),
    4 `CareerSeasonData` assets (or rely on the built-in table — events
    will be auto-created as fallbacks with default rewards), and one
    `SeasonPassData` asset (or rely on `CreateDefault()` 30 tiers).
    Assign season assets to `CareerManager.seasonAssets`, tracks to
    `GameModeManager.allTracks`, cars to `GameModeManager.allCars` and
    `GarageScreen.allCars` / `ShopScreen.shopCars`.
12. Orientation: in Player Settings > Android, set Orientation to Auto
    Rotation with Portrait + Landscape Left enabled; `UIManager` sets
    `Screen.orientation` per state. Test on a notched phone for safe area.
13. Build: File > Build Settings > Android, add Boot, MainMenu, CareerMap,
    Garage, PreRace, Race, Results in that order.

## Test checklist

- Boot: no compile errors, GameManager + all Module 8/9 managers persist,
  MainMenu loads, header shows 5,000 coins / 50 tokens / Level 1.
- Career: Season 1 Event 1 unlocked, Event 2 locked; finish Event 1 in
  1st — 3 stars, node turns gold, Event 2 unlocks, coins + XP granted once.
- Stars: finish 2nd = 2 stars, 4th = 1 star; replaying with fewer stars
  does not reduce stars or re-grant blueprint rewards.
- Boss: Season 1 boss node locked until Events 1–7 are done; beating it
  grants double coins + 5 Chai Chacha shards.
- Season unlock: 12 stars in Season 1 unlocks Season 2; fewer than 12
  keeps it locked with the "12★ needed" header.
- Modes: Quick Race, Elimination, Time Trial, Takedown, Drift each launch
  from Home and return to Results with a rewards breakdown.
- Car Hunt: pick an unowned car, finish 1st — car is unlocked and owned;
  finish 2nd — car is NOT unlocked.
- Daily events: three events shown, same three on every launch the same
  UTC day, different the next day; completing one marks it done.
- Limited events: Blossom Festival Cup is active 6–13 Dec 2026 UTC and
  inactive outside; countdown shows days remaining.
- Rewards: daily login Day 1 grants +500 coins once; claiming again the
  same UTC day grants nothing; star milestones at 12/24/48/72/96 claim
  once only.
- Persistence: force-quit after earning stars/blueprints, relaunch —
  stars, blueprints, shards and daily streak survive.
- Home: PLAY goes to the next uncompleted career event; after all 32
  events are 3-starred, PLAY starts a Quick Race.
- Garage: drag rotates the car, auto-rotate runs, upgrade spends coins
  and raises top speed, paint changes body colour, select persists.
- Shop: buying a car spends the exact price and unlocks it; buying with
  insufficient coins shows "Not enough coins!"; rewarded ad grants +500.
- Settings: Low/Medium/High changes QualitySettings; 30 FPS toggle sets
  targetFrameRate 30; language toggle switches all `LocalizedText`
  labels EN/HI immediately; volume sliders + mute persist after restart.
- Pause: pausing freezes the race (`Time.timeScale` 0), Resume restarts
  time, Restart returns to PreRace, Quit returns to MainMenu.
- Results: stars shown match finish, XP bar animates to the correct
  level progress, Next goes to the next career event, Retry re-runs,
  Menu returns home.
- Race HUD: speedometer + needle track speed, nitro gauge fills/drains,
  position/lap/timer update, minimap dots move, takedown shows a popup,
  nitro/drift/pause buttons work by touch.
- Safe area / orientation: menus are portrait, race is landscape, no UI
  is hidden under a notch or gesture bar on a notched phone.
- Hindi: switch to Hindi — no boxes/tofu in any label (Devanagari
  fallback font assigned).

## Files

- `Assets/_Project/Scripts/Career/CareerManager.cs`
- `Assets/_Project/Scripts/Career/CareerMapUI.cs`
- `Assets/_Project/Scripts/Career/CareerSeasonData.cs`
- `Assets/_Project/Scripts/Career/RewardsManager.cs`
- `Assets/_Project/Scripts/Career/SeasonPassData.cs`
- `Assets/_Project/Scripts/Modes/GameModeManager.cs`
- `Assets/_Project/Scripts/Modes/DailyEventSystem.cs`
- `Assets/_Project/Scripts/UI/UIManager.cs`
- `Assets/_Project/Scripts/UI/UIStyleGuide.cs`
- `Assets/_Project/Scripts/UI/LocalizationSystem.cs`
- `Assets/_Project/Scripts/UI/SafeAreaFitter.cs`
- `Assets/_Project/Scripts/UI/HomeScreen.cs`
- `Assets/_Project/Scripts/UI/CareerMapScreen.cs`
- `Assets/_Project/Scripts/UI/GarageScreen.cs`
- `Assets/_Project/Scripts/UI/ShopScreen.cs`
- `Assets/_Project/Scripts/UI/SettingsScreen.cs`
- `Assets/_Project/Scripts/UI/PauseScreen.cs`
- `Assets/_Project/Scripts/UI/ResultsScreen.cs`
- `Assets/_Project/Scripts/UI/RaceHUD.cs` (extended, originally Modules 2/3)
