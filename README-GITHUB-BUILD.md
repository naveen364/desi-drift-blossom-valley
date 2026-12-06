# Desi Drift: Blossom Valley - GitHub Actions Build (Free, Rs 0)

Unity 2022.3 LTS (pinned `UNITY_VERSION`) + URP 14 + GameCI. This repo builds an
Android APK on GitHub Actions - no Unity install needed on your PC, no paid
service. Public repo = unlimited free GitHub Actions minutes; private repo =
2,000 min/month free.

## What is in this repo right now

- `Assets/_Project/Scripts/` - Modules 1-13, 125 C# files (architecture, driving,
  nitro, cars, characters, valley, tracks + AI, career, UI, economy, multiplayer,
  audio, VFX, optimization). See `MODULE_*_README.md` files.
- `Assets/Scenes/` - 7 minimal scenes: Boot, MainMenu, CareerMap, Garage,
  PreRace, Race, Results. Boot contains the GameManager; Race contains a
  placeholder cube car (ArcadeCarController + NitroSystem), a ground slab and a
  CarCamera. Menu scenes are camera + light + empty Canvas - UI screens are
  added in the editor (see "First open in Unity" below).
- `Assets/Settings/` - URP asset + renderer asset (BEST-EFFORT hand-written
  YAML, see "Known risks").
- `Assets/Editor/BuildScript.cs` - batch-safe Android APK/AAB build used by CI.
- `Assets/Editor/CreateUrpAssets.cs` - regenerates the URP assets via API.
- `.github/workflows/` - `activation.yml` (one-time license) and
  `build-android.yml` (the build).

## 5 manual steps (you must do these - no agent can do them for you)

### Step 1 - Create the GitHub repo (public, free)
```bash
# On github.com: New repository -> name: desi-drift-blossom-valley -> Public -> Create
# Then, from this project folder on your machine:
git init
git add .
git commit -m "Desi Drift: Unity 2022.3 project + GameCI Android build"
git branch -M main
git remote add origin https://github.com/<YOUR-USERNAME>/desi-drift-blossom-valley.git
git push -u origin main
```
Notes: `gh` CLI is NOT logged in here, so no repo was created by the agent.
`.gitignore` already excludes `Library/`, `Builds/`, `*.apk`, `*.keystore`.
If git warns about large files, enable LFS first: `git lfs install` (the
`.gitattributes` already marks png/jpg/fbx/mp3/wav/mp4 for LFS).

### Step 2 - Create a free Unity ID
Sign up at https://id.unity.com (free). No card needed for Unity Personal
(revenue/funding under $200,000 in the last 12 months).

### Step 3 - Get the Unity license file (.ulf) - run once
1. Repo -> Actions tab -> `Acquire activation file` -> Run workflow.
2. When it finishes, download the `.alf` artifact from that run.
3. Go to https://license.unity3d.com/manual, upload the `.alf` file,
   download the `.ulf` file it returns.
4. Open the `.ulf` file in a text editor, copy its ENTIRE contents.

### Step 4 - Add the 3 secrets (never paste them in chat)
Repo -> Settings -> Secrets and variables -> Actions -> New repository secret:
- `UNITY_LICENSE` = entire contents of the `.ulf` file from Step 3
- `UNITY_EMAIL` = your Unity ID email
- `UNITY_PASSWORD` = your Unity ID password
GameCI uses these only to activate the license during the build; it does not
store them.

### Step 5 - Run the build, download the APK
1. Repo -> Actions tab -> `Build Android APK` -> Run workflow.
2. Wait for the green tick (first build 20-40 min, later builds 10-15 min
   thanks to the Library cache).
3. Click the completed run -> Artifacts -> `desi-drift-android-apk` -> download.
4. Unzip, copy `desi-drift.apk` to your phone, tap it to install.
   If Android blocks it: Settings -> allow "Install unknown apps" for your
   file manager/browser. This is an unsigned debug APK for testing, not a
   Play Store release.

## First open in Unity (optional but recommended before trusting CI)
1. Unity Hub -> Add this folder -> open with 2022.3.62f3 (or the fallback
   2022.3.62f1 if GameCI has no 62f3 image - see "Known risks").
2. Let it import (first import takes a while; Addressables/URP/TMP download).
3. If `Assets/Settings/UniversalRenderPipelineAsset.asset` shows as broken:
   run `Desi Drift > Create URP Assets`, then set it in
   Project Settings > Graphics > Scriptable Render Pipeline Settings.
4. Open `Assets/Scenes/Boot.unity`, press Play. Expect: no compile errors,
   MainMenu loads. Race scene: the cube car should sit on the ground slab;
   arrow keys / A-D steer once InputService is wired (see MODULE_2_3_README.md).
5. Menu UI (Home, Career Map, Garage screens) is not built yet in scenes -
   the Canvas objects are placeholders; wire the Module 9 screen scripts in
   the editor (see MODULE_8_9_README.md steps 6-10).

## Troubleshooting - 5 most likely GameCI failures
1. **License activation fails** ("Failed to activate license" / "No license"):
   the `.ulf` is wrong or expired, or a secret is mistyped. Re-run Step 3
   and re-paste all 3 secrets. Personal licenses need the manual .alf -> .ulf
   step; email+password alone is not enough.
2. **Disk space** ("No space left on device"): the `free-disk-space` step
   already runs before the build. If it still fails, remove the Library cache
   step once (Actions -> Caches -> delete `Library-Android-*`) and re-run;
   the next build re-creates it.
3. **Android SDK/NDK not found**: GameCI's `unityci/editor:*-android` image
   bundles the SDK/NDK - this error usually means the workflow picked a
   non-Android image. Check `unityVersion` matches a published GameCI image;
   if `2022.3.62f3` has no image yet, change it to `2022.3.62f1` in
   `build-android.yml` AND `ProjectSettings/ProjectVersion.txt`.
4. **IL2CPP build fails** (il2cpp.exe error / out of memory): GitHub runners
   have 16 GB RAM; a first IL2CPP Android build is heavy but fits. If it
   OOMs, the fix is not more RAM - it is a compile error in a script (read
   the log from the bottom up; the first `error CS` line is the real cause).
5. **Missing scenes / empty build** ("No scenes in build" / 0-byte APK):
   scenes come from `ProjectSettings/EditorBuildSettings.asset` (7 scenes,
   Boot first). If Unity ignored it, open the project once locally and check
   File -> Build Settings lists all 7 scenes, then commit the regenerated
   `EditorBuildSettings.asset`.

## Assumptions
- Unity 2022.3.62f3 (verified latest 2022.3 LTS, Oct 2025); fallback 62f1.
- GameCI `unity-builder@v4` and `unity-request-activation-file@v2` (verified
  to exist). `actions/checkout@v4`, `actions/cache@v4`,
  `actions/upload-artifact@v4`, `jlumbroso/free-disk-space@main`.
- No WebGL smoke workflow: skipped deliberately - Android-only keeps CI
  minutes and complexity low; add it later once the Android build is green.
- No keystore in CI: the APK is unsigned/debug for phone testing. Release
  signing (AAB + Play Asset Delivery) is a later step in MODULE_12_13_README.md.
- No GitHub repo was created by the agent: `gh` is not logged in here.

## Known risks (honest, not yet verified)
- **No Unity compile has ever run.** No Unity exists in this environment.
  The first GameCI run is also the first compile. Expect 1-3 rounds of
  fixing `error CS` lines from the log.
- **URP .asset YAML is best-effort.** The UniversalRendererData script GUID
  cannot be verified without a Unity install (URP 14 renamed
  ForwardRendererData -> UniversalRendererData). If the asset fails to
  import, Unity falls back to the built-in pipeline and the build still
  succeeds; run `Desi Drift > Create URP Assets` in the editor to fix it
  properly. Same for the enum values marked BEST-EFFORT in
  `ProjectSettings.asset` (graphics APIs, target architectures) -
  `BuildScript.cs` sets them through the Unity API at build time and is
  authoritative.
- **No separate `PlayerSettings.asset`.** In Unity 2022.3 the PlayerSettings
  object lives inside `ProjectSettings.asset` (verified against real 2022
  projects). Creating a second file would duplicate the object.
- **No `URPProjectSettings.asset`.** Unity generates it on first URP import.
- **`PlayerSaveData.eventStars` is a Dictionary** - JsonUtility cannot
  serialise it, so it is in-memory only; CareerManager mirrors stars into
  `career_save.json` (see INTEGRATION_FIX.md).
- **Blueprint inventories still live in 3 files** (`progression_v1.json`
  canonical, `rewards_save.json`, `blueprints_v1.json`) - route both garage
  screens through ProgressionManager before release (see INTEGRATION_FIX.md).
- **Scenes are minimal placeholders**, not the designed game: no real car
  models, tracks, characters or UI screens yet - only the code + scene shells
  needed for a first compile + smoke APK.
