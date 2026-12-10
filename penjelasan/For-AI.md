# For-AI — Living Handoff Document

## Project Context & Rules

- **Project:** *Fish The Abyss* — a Unity 2D pixel-art Metroidvania with a fishing mechanic (`MC` is the player character).
- **Engine & Stack:** Unity `6000.6.7f1`, URP 2D (`com.unity.render-pipelines.universal` `17.6.0`), uGUI + TextMeshPro (`com.unity.ugui` `2.6.0`), New Input System (`com.unity.inputsystem` `1.20.1`, `activeInputHandler: 1`).
- **Summary of `penjelasan/` Docs:**
  - `penjelasan/AI Enemy1.md`: `Enemy1AI` (`Assets/Scripts/Enemy1AI.cs`) chases horizontally within `detectionRange`, attacks on Animation Event `AttackHitFrame` via `PlayerAttack.PerformAttack`, and enters via `BeginBreach()` / `FinishBreach()` when fished up.
  - `penjelasan/Brine Brute.md`: `EnemyBrute` (`Assets/Scripts/EnemyBrute.cs`) spawns from `NextArea > Cave Pond > canFishLeft > EnemySpawnPointLeft` (`BruteFishingSpawn`), has 15 HP, guard/counter states, hit flash, and knockback.
  - `penjelasan/Movement dan World.md`: `CharMovement` (`Assets/Scripts/Main character/CharMovement.cs`) handles movement, coyote time, jump buffer, wall slide/jump, swimming, fishing (`F` inside `canFishleft`/`canfishright` facing away from pond), and `RoomTransition`. Note: keyboard Attack was changed from `Enter` to `K` and Jump from `Space` to `J` per user directive (superseding the older control table in `Movement dan World.md`).
- **Completed Progress:**
  1. **Global PNG Import Settings:** Scanned all 139 PNGs in `Assets/`. Configured and verified 138 PNGs (UI + non-UI gameplay sprites) to `TextureType = Sprite`, `FilterMode = Point`, `Compression = Uncompressed`, `MipMaps = Off` (preserving existing slicing/pivots/PPU). Skipped `Assets/Welcome/2d-template.png` (1 file). Configured `Panel_9Slice.png` as `SpriteImportMode.Single`, `MeshType.FullRect`, `Border (40,40,40,40)`.
  2. **Fonts & Input Actions:** Imported TMP Essentials (`Assets/TextMesh Pro/`), created dynamic SDF font assets `Assets/UI/Fonts/Cinzel-SemiBold SDF.asset` and `Assets/UI/Fonts/Cardo-Regular SDF.asset` (+ materials `Cinzel_CyanGlow.mat`, `Cinzel_DarkOutline.mat`). Updated `Assets/Settings/InputSystem_Actions.inputactions`: `Player/Attack = K`, `Player/Jump = J`, `UI/Submit` includes `Space`, added `UI/Backpack` (`Tab`/`I`/`Gamepad Select`), `UI/TabLeft` (`Q`/`Gamepad LB`), `UI/TabRight` (`E`/`Gamepad RB`).
  3. **Core Session & UI Systems:** Implemented `InputLock`, `UIState`, `ItemData`, `Inventory`, `GameSessionConfig`, `GameSession` (auto-bootstrapped via `BeforeSceneLoad`), `ScreenFader` (Canvas sort order 1000, `DontDestroyOnLoad`), `MenuButtonGroup`, `MenuButtonItem`, `UILayoutUtility`, `Checkpoint`.
  4. **Gameplay Hooks:**
     - `CharacterHealth`: added `CurrentHealth`, `MaxHealth`, `OnHealthChanged`, `OnMaxHealthChanged`, `OnPlayerDied`, `Heal`, `RestoreFullHealth`, `SetMaxHealth`, `ResetStatusForRespawn`; prevented `Destroy(gameObject)` on player death; added enemy defeat loot drop (`Worm Bait` + random fish) for `Enemy1AI`.
     - `Enemy2Spitter` & `EnemyBrute`: drop 1x `Worm Bait` + 1x random fish (`Cave Carp`, `Glow Fish`, `Red Snapper`) on death.
     - `Boss` & `BossArena`: added `Boss.IsAnyBossEmerging`, wired `"BossDefeated"` flag in `GameSession.flags`, drop 1x `Old Key` on boss defeat, removed `BossArena`'s immediate scene reload on player death so `RespawnScreen` handles death/respawn.
     - `BruteVictoryGate`: wired `"BruteDefeated"` flag to `GameSession.flags` instead of a static bool.
     - `CharMovement`: updated Attack to `K` and Jump to `J`, exposed `IsFishing`, respected `InputLock.IsLocked` & `IsDead`, added `SnapCameraToPlayer()`.
     - `SceneLoadingPortal`: wired `ScreenFader` transitions and `InputLock` checks.
  5. **Assets, Prefabs & Scenes:**
     - Created 6 `ItemData` assets in `Assets/Data/Items/` (`CaveCarp`, `GlowFish`, `RedSnapper`, `WormBait`, `SpinnerLure`, `OldKey`) and `Assets/Resources/GameSessionConfig.asset`.
     - Built prefabs in `Assets/Prefabs/UI/`: `ScreenFader`, `HealthDrop`, `HealthHUD`, `RespawnScreen`, `BackpackUI`, `CheckpointTestObject`.
     - **Checkpoint visuals:** `CheckpointTestObject` uses `Checkpoint-Spring-inactive.png` by default and switches to `Checkpoint-Spring-active.png` only when its scene and position match the saved MC spawn point. Updating or resetting the checkpoint refreshes the visuals; the prefab's sprite scale and trigger size are configured for the new art.
     - Created `Assets/Scenes/MainMenu.unity`, wired `Assets/Scenes/SampleScene.unity` (`HealthHUD`, `RespawnScreen`, `BackpackUI`, `ScreenFader`, `EventSystem`, `CheckpointTestObject`), updated `EditorBuildSettings` (`0: MainMenu`, `1: SampleScene`, `2: NextArea`, `3: BossArena`).
     - Converted the 20 sliced/trimmed UI PNGs in `Assets/Animation/UI-Extra/` (`Empty_Vessels.png`, `Back_to_Menu.png`, `Title_Sparkles.png`, `Tab_Selected.png`, `Tab_Icon_Gear.png`, plus 15 trimmed UI sprites) to `SpriteMode = Single` (`MeshType = FullRect`) and re-bound their Sprite references across `MainMenu`, `HealthHUD`, `HealthDrop`, `BackpackUI`, `RespawnScreen`, and the 6 `ItemData` assets.
     - Verified `MainMenu`, `Start -> SampleScene`, `HealthHUD`, `BackpackUI`, `Checkpoint`, `RespawnScreen` (`Respawn` & `Back to Menu`), loot drop logic, and boss flag persistence in Play Mode with fresh Game View captures and zero script/runtime errors.
  6. **Metroidvania World & Progression Expansion:**
     - Replaced the linear `SampleScene -> NextArea -> BossArena` flow with an interconnected 8-room 2D grid (`EditorBuildSettings` order `0..8`: `MainMenu`, `SampleScene`, `SunkenCrossroads`, `TidalShaft`, `FloodedDepths`, `SkySanctum`, `UpperGrotto`, `NextArea`, `BossArena`).
     - Added `RoomSpawnPoint` (`Assets/Scripts/RoomSpawnPoint.cs`) and upgraded `SceneLoadingPortal` (`Assets/Scripts/SceneLoadingPortal.cs`) to support multi-door spawn matching (`destinationSpawnId`), optional key/flag gating (`requiresOldKey`, `requiredFlag`, `unlockFlag`, `lockedHint`, `lockedVisual`), and world interaction prompts (`[E]`).
     - Added `AbilityUnlockPickup` (`Assets/Scripts/AbilityUnlockPickup.cs`) for **Tide Dash** (`FloodedDepths`), **Abyssal Wings / Double Jump** (`SkySanctum`), **Abyssal Key (`OldKey`)** (`UpperGrotto`), and bonus **Abyssal Vessel (+1 Max HP)** (`UpperGrotto`), persisted across scenes/respawns via `GameSession.flags` (`Ability_Dash`, `Ability_DoubleJump`).
     - Updated `CharMovement` (`SyncUnlockedAbilities()`, camera offset preservation in `SetFollowCamera()`, local `EnemySpawnPointLeft` fallback under `canFishLeft`) and `PlayerAttack` (allows player to hit pre-placed scene `Enemy1AI` / `Enemy2Spitter` / `EnemyBrute` targets).
     - Added `MetroidvaniaMapHUD` (`Assets/Scripts/UI/MetroidvaniaMapHUD.cs`) with auto-bootstrapped corner minimap, full map toggle (`M`, `Escape` closes expanded map), area name banner, ability/key badges, and unlock/checkpoint toasts.
  7. **Escape Pause Menu & Settings System:**
     - Added `GameSettings` (`Assets/Scripts/UI/GameSettings.cs`) persisting `MasterVolume` (`AudioListener.volume`), `Fullscreen` (`Screen.fullScreen`), `VSync` (`QualitySettings.vSyncCount`), and `ShowMinimap` via `PlayerPrefs`, auto-applied on `BeforeSceneLoad`.
     - Added `GameKeybinds` (`Assets/Scripts/UI/GameKeybinds.cs`) supporting runtime keyboard rebinding with `PlayerPrefs` persistence, automatic conflict swapping, `ESC` cancel while listening, and dynamic key label formatting across `CharMovement`, `SceneLoadingPortal`, `Checkpoint`, `AbilityUnlockPickup`, `MetroidvaniaMapHUD`, and `BackpackUIController`.
     - Added `PauseMenuController` (`Assets/Scripts/UI/PauseMenuController.cs`, auto-bootstrapped `AfterSceneLoad`, Canvas sort order `95`) supporting `Escape` / Gamepad Start in gameplay scenes with **Continue**, **Setting** (including **Key Bindings** sub-panel), and **Exit to Main Menu** (full run teardown via `ScreenFader`, `UIState.ForceClearAll()`, `InputLock.ForceClear()`, `GameSession.NewRun()`, destroying persistent run objects, and loading `MainMenu`).
     - Wired `MainMenuController.OnSettingsPressed()` (`Assets/Scripts/UI/MainMenuController.cs`) to open the shared Settings panel (`PauseMenuController.OpenMainMenuSettings`).
     - Updated `UIState` (`IsPauseMenuOpen`, `LastModalClosedFrame` so closing Backpack or expanded Map with `Escape` does not immediately trigger PauseMenu on the same frame) and `HealthHUDController.UpdateModalVisibility()` (`!UIState.IsAnyModalOpen`), plus extended `GameSessionConfig` (`Assets/Resources/GameSessionConfig.asset`) with UI styling sprites & TMP fonts (`Panel_9Slice`, `Divider`, `Tab_Normal`, `Tab_Selected`, `Cinzel-SemiBold SDF`, `Cardo-Regular SDF`).
  - **Part 1 Completed:** Created `Assets/Editor/PixelArtImportSettings.cs` and applied Point filter, Uncompressed, No Mipmaps, MaxSize 4096 across all 138 game PNGs under `Assets/Animation/` (1 excluded PNG: `Assets/Welcome/2d-template.png`).
  - **Part 2A & 2B Implemented:**
    - `BossPixelCamera.cs`: Added `SetSubmerged(bool)` switching `Boss Pixel Composite` sorting order (`2` under `Cave Pond` during Intro splash -> `5` above pond/ground/ledges/player once airborne).
    - `BossArena.cs` & `BossArena.unity`: Expanded airborne hover/reach bounds (`swimBounds (-17.5, 1.2, 42.5, 8.3)`, `headReach (-18.5, 0.8, 44, 9.7)`), wired `pixelCamera` and `pondWaterCollider`, passed camera/room/pond bounds to `Boss.Begin`, added scaled `DashBurst` camera shake.
    - `BossChain.cs`: Added `BodyLength`, `straight` interpolation (`0..1` straightening segment links and rotations along `-headTilt`), and `SnapStraight`.
    - `BossAttackTrigger.cs` & `BossLaser.cs`: Generalized `BossAttackTrigger.Hitbox` to `Collider2D` so `CapsuleCollider2D` works for whole-body Dash hitbox.
    - `BossDashFX.cs` & `BossDashFX.mat`: Created separate FX controller (`Telegraph` 8f @ 80ms loop, `Burst` 6f @ 60ms once, `TrailLoop` 8f @ 50ms tiled loop sorted `-1` behind boss parts, `TrailFade` 3f @ 60ms once), configured `Boss-Dash-FX` pivots (`(0.25, 0.5)` / `(1.0, 0.5)`) and `TrailLoop` (`Repeat` + `FullRect`).
    - `Boss.cs` & `Boss.prefab`: Converted to airborne flight (`introFlyOffset`, `hoverAltitude`, `submergedDip = 0`), gravity-falling limp death with pond impact shake, `State.Dash` (Prepare -> Lock -> Charge -> Leave Map -> Reposition -> Return) with Phase 2 (`<= 50% HP`: +1 pass, shorter telegraph), 1 damage max per pass, whole-body capsule trigger, hit flash without stagger/knockback, and debug gizmos.
  - **Part 2C Verified (Play Mode):** Verified intro sorting transition (`2 -> 5`), airborne hovering in `BossArena`, Dash Telegraph/Burst/TrailLoop/TrailFade, straight body + left/right/diagonal flip & rotation, Phase 2 (`4` passes), 1-damage-per-pass cap, hit flash without interruption during dash, off-screen exit & return, and high-altitude gravity death fall into pond (`WaterImpact` + `BossDefeated` flag + cleanup) with zero runtime/compile errors.
- **Strict Constraints / "Don'ts":**
  - **All pixel-art PNGs must be Point filter, no compression, no mipmaps** (plus `maxTextureSize >= 4096` and preserving PPU/slicing/pivots/9-slice/Wrap Mode/Mesh Type; `TrailLoop` keeps `WrapMode.Repeat` and `SpriteMeshType.FullRect`).
  - Do NOT redraw, re-slice, resize, or edit original art PNGs (except fixing un-sliced/auto-sliced `Boss-Dash-FX` sheets according to `Boss-Dash-FX.json` if confirmed).
  - Do NOT alter unrelated gameplay rules, world sprite PPU, or add unrequested features (no run disk save, no item use/equip).
  - All UI animations/timings must use unscaled time (`Time.unscaledDeltaTime` / `WaitForSecondsRealtime`) and `1280x720` top-left reference layout (`CanvasScaler`, `Match = 0.5`).
  - `HealthHUD` must remain event-driven (pooled, no per-frame work/allocations).
  - Do NOT leave temporary test screenshots or verification scripts inside `Assets/`.
- **Boss & Arena Audit (Current State):**
  - Existing Boss files: `Boss.cs`, `BossChain.cs`, `BossHead.cs`, `BossArena.cs`, `BossLaser.cs`, `BossPixelCamera.cs`, `BossAttackTrigger.cs`, `BossHurtbox.cs`, `BossArenaAuthoring.cs`, `Assets/Prefabs/Enemies/Boss.prefab`, `Assets/Scenes/BossArena.unity`.
  - Current `Boss.cs` / `BossArena.cs` implements an aquatic pond-tethered boss (`swimBounds` centered near `Cave Pond`, `Boss Pixel Composite` at `sortingOrder = 2` behind `Cave Pond` `3` and terrain `4`, states `Hidden, Intro, Swim, Bite, Laser, Tail, Death`, `sinkDistance` on death, no Dash state or Phase 2 yet).
  - `Assets/Animation/Boss-naga/Boss-dash-PNG/` has 4 PNGs (`telegraph`, `burst`, `trailloop`, `trailfade`) + `Boss-Dash-FX.json`, currently auto-sliced into small irregular fragments with `(0,0)` pivots instead of `256x160` frames.
  - `Boss.prefab` currently has `biteFrames = 0` and `spitFrames = 0` (and `BossHead.controller` has empty `Bite`/`Spit` motions), though `Boss-Head-Anims-bite.png` and `spit.png` have 320×300 slices ready for `BossArenaAuthoring.RefreshBossAnimationBindings()`.
  - All 139 PNGs under `Assets/` currently have `maxTextureSize = 2048` in `.meta` files.

## What I Intend to Do

1. **Clarify Ambiguities First:** Confirm open questions with the user regarding `Boss-Dash-FX` slicing & `BossHead` bindings, `Boss Pixel Composite` sorting order vs terrain/player, airborne hover bounds, off-screen camera vs room bounds for Dash, splash effect behavior, and Phase 2 HP threshold.
2. **Part 1 — Pixel-Art Import Settings:** Create `Assets/Editor/PixelArtImportSettings.cs` (menu item `Tools/Pixel Art/Apply Import Settings To All Textures` + `AssetPostprocessor`) and apply `FilterMode.Point`, `TextureImporterCompression.Uncompressed`, `mipmapEnabled = false`, `maxTextureSize = 4096` (preserving PPU, Sprite Mode, slicing, pivots, borders, Mesh Type, Wrap Mode) across all game PNGs via Unity Editor, excluding non-pixel-art/system folders.
3. **Part 2 — Flying Boss + Dash Attack:**
   - Convert the boss from pond-bound swimming to airborne hovering/chasing in `BossArena` (using pond only for Intro emergence, switching sorting order after intro splash, trigger-only hitboxes, gravity-driven limp fall on death).
   - Slice/configure `Boss-Dash-FX` sprites (`Telegraph`, `Burst`, `TrailLoop` with `Repeat` + `FullRect`, `TrailFade`) and create FX objects/animations + `BossDashFX` (or equivalent FX controller) and Dash state machine (`Prepare` -> `Lock` -> `Dash` -> `Leave Map` -> `Reposition` -> `Return`) with straight-body chain interpolation, whole-body dash trigger collider, 1 damage max per pass, Phase 2 tuning, and Debug gizmos.
   - Verify in Unity Editor / Play Mode and capture all changed files & checklist results.

## How to Do It

- Inspect existing scripts (`Boss.cs`, `BossChain.cs`, `BossArena.cs`, `BossPixelCamera.cs`) and modify them cleanly in place without breaking existing Bite/Laser/Tail attacks or `GameSession` flags/loot.
- Use Unity MCP (`csharp-exec`, `rql-query`, `rql-mutate`, `screenshot-game-view`) to run Editor texture re-imports, update `Boss.prefab` & `BossArena.unity`, and test Play Mode behavior.
- Update `penjelasan/For-AI.md` after each major milestone (Part 1 import settings, Part 2 flying conversion, Part 2 dash attack).

## What Needs to Be Done Next

- [x] (Previous session) UI, Inventory, HealthHUD, RespawnScreen, Checkpoint, and global PNG audit completed.
- [ ] Confirm Part 0 / Part 2 clarifying questions with user before modifying Boss/FX assets.
- [x] **Part 1:** Implemented `Assets/Editor/PixelArtImportSettings.cs` (`Tools/Pixel Art/Apply Import Settings To All Textures` + `AssetPostprocessor`), applied Point / Uncompressed / No Mipmaps / MaxSize 4096 across all 138 game PNGs (skipping `Assets/Welcome/2d-template.png`, `Packages`, `TextMesh Pro`, `Plugins`, `Editor Default Resources`, and font atlases).
- [x] **Part 2A:** Update Boss to fly in air (`Boss.cs`, `BossChain.cs`, `BossArena.cs`, `BossPixelCamera.cs`, `Boss.prefab`, `BossArena.unity`): airborne hover bounds, sorting order after intro splash, trigger-only collisions, falling limp death.
- [x] **Part 2B:** Slice & configure `Boss-Dash-FX` assets (`Telegraph`, `Burst`, `TrailLoop`, `TrailFade`), create FX objects/prefab wiring, implement Dash attack state + straight-body chain pose + whole-body hitbox + Phase 2 + gizmos.
- [x] **Part 2C:** Play Mode verification of all checklist items and final update to `penjelasan/For-AI.md`.
- [x] **Checkpoint visuals:** Wired the inactive/active spring sprites to the checkpoint prefab and tied the active state to the saved checkpoint scene and position.

- [x] **Metroidvania Map & Escape Pause/Settings:** Created 5 new interconnected scenes (`SunkenCrossroads`, `TidalShaft`, `FloodedDepths`, `SkySanctum`, `UpperGrotto`), wired `RoomSpawnPoint` / `AbilityUnlockPickup` / `MetroidvaniaMapHUD`, added `GameSettings`, `GameKeybinds`, and `PauseMenuController` (`Escape` -> Continue / Setting -> Key Bindings / Exit to Main Menu) and wired `MainMenuController.OnSettingsPressed`, and updated `GameSessionConfig` & `EditorBuildSettings`.
- [ ] **Unity Editor Playtest Verification:** Open project in Unity Editor and verify compilation + Play Mode walkthrough of the 8-room Metroidvania loop, `Escape` Pause Menu (`Continue`, `Setting`, `Exit to Main Menu`), and `MainMenu` Settings modal.

### Optional Future Work (User-Controlled)
- Wire water droplet splash FX to `Boss.WaterImpact` once the user finishes the droplet art.
- Fix `Boss-Head-Anims-bite.png` (currently 9 slices vs 10 expected) and `Boss-Head-Anims-spit.png` (currently 11 slices vs 12 expected) if Bite/Spit clips are needed, then run `Tools/Fish The Abyss/Refresh Boss Animation Bindings`.
- Wire real `Animator` controllers (triggers `Lose`, `Refill`, `Appear`, looping `Idle` state) to `HealthDropView` when art arrives.
<<<<<<< HEAD
- Implement `BackpackUIController.OnSlotSubmit` (`// TODO`) if item usage/equipping is added later.
- Replace `CheckpointTestObject` placeholder art with final checkpoint visuals and place in other scenes as needed.
=======
- Implement `MainMenuController.OnSettingsPressed` and `BackpackUIController.OnSlotSubmit` (`// TODO`).
>>>>>>> 6a4b00df8c68a3faeb003bbad24ee5a2a9c6c396
