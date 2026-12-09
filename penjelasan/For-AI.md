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
     - Created `Assets/Scenes/MainMenu.unity`, wired `Assets/Scenes/SampleScene.unity` (`HealthHUD`, `RespawnScreen`, `BackpackUI`, `ScreenFader`, `EventSystem`, `CheckpointTestObject`), updated `EditorBuildSettings` (`0: MainMenu`, `1: SampleScene`, `2: NextArea`, `3: BossArena`).
     - Converted the 20 sliced/trimmed UI PNGs in `Assets/Animation/UI-Extra/` (`Empty_Vessels.png`, `Back_to_Menu.png`, `Title_Sparkles.png`, `Tab_Selected.png`, `Tab_Icon_Gear.png`, plus 15 trimmed UI sprites) to `SpriteMode = Single` (`MeshType = FullRect`) and re-bound their Sprite references across `MainMenu`, `HealthHUD`, `HealthDrop`, `BackpackUI`, `RespawnScreen`, and the 6 `ItemData` assets.
     - Verified `MainMenu`, `Start -> SampleScene`, `HealthHUD`, `BackpackUI`, `Checkpoint`, `RespawnScreen` (`Respawn` & `Back to Menu`), loot drop logic, and boss flag persistence in Play Mode with fresh Game View captures and zero script/runtime errors.
- **Strict Constraints / "Don'ts":**
  - Do NOT redraw, re-slice, resize, or edit original art PNGs.
  - Do NOT alter unrelated gameplay rules, world sprite PPU, or add unrequested features (no settings screen, no audio hooks, no disk save, no item use/equip).
  - All UI animations/timings must use unscaled time (`Time.unscaledDeltaTime` / `WaitForSecondsRealtime`) and `1280x720` top-left reference layout (`CanvasScaler`, `Match = 0.5`).
  - `HealthHUD` must remain event-driven (pooled, no per-frame work/allocations).
  - Do NOT leave temporary test screenshots or verification scripts inside `Assets/`.

## What I Intend to Do

1. Complete Play Mode verification for `BackpackUI` and `RespawnScreen` (including loot drop hooks, boss/brute flags, checkpoint activation, `Respawn` reload, and `Back to Menu` cleanup) with visual screenshot checks.
2. Clean up temporary `Screenshots/` files, verify zero Unity Console errors, and confirm all scenes/prefabs are saved cleanly.
3. Update this `penjelasan/For-AI.md` file with final verified status and present the complete deliverables list + test checklist to the user.

## How to Do It

- Use Unity MCP (`csharp-exec`, `rql-query`, `rql-mutate`) and `unity-mcp-cli` (`screenshot-game-view`) to drive Play Mode tests with `Application.runInBackground = true` during test execution.
- Inspect captured screenshots of `BackpackUI` and `RespawnScreen` against `Assets/Animation/UI-Extra/Reference/ref_backpack.png` and `ref_respawn.png`.
- Fix any visual or behavioral discrepancy immediately in place and re-verify before exiting Play Mode.

## What Needs to Be Done Next

- [x] Verify `BackpackUI` in Play Mode (open/close with fade, `timeScale = 0`, `InputLock`, HUD fade out, 4 tabs, 5x4 grid, selection cursor, detail column, empty slot hiding, `F9` debug items).
- [x] Convert the 20 sliced/trimmed UI PNGs in `Assets/Animation/UI-Extra/` to `SpriteMode = Single` (`MeshType = FullRect`) and re-bind Sprite references across all prefabs, scenes, and `ItemData` assets.
- [x] Re-verify `MainMenu`, `HealthHUD`, `BackpackUI`, and `RespawnScreen` visually and functionally (`Respawn` reload to checkpoint, defeated boss flag persistence, `Back to Menu` cleanup) in Play Mode.
- [x] Delete temporary `Screenshots/` folder, confirm zero Console script/runtime errors, and complete handoff.

### Optional Future Work (User-Controlled)
- Wire real `Animator` controllers (triggers `Lose`, `Refill`, `Appear`, looping `Idle` state) to `HealthDropView` when art arrives.
- Implement `MainMenuController.OnSettingsPressed` and `BackpackUIController.OnSlotSubmit` (`// TODO`).
- Replace `CheckpointTestObject` placeholder art with final checkpoint visuals and place in other scenes as needed.
