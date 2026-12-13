# For-AI — Living Handoff Document

> **READ THIS FIRST.** This file is the shared memory of every AI agent (Claude, Unity AI, Codex, Copilot, etc.) that works on *Fish The Abyss*. No AI remembers previous sessions. This file is the only thing that does.

---

## 0. What this file is, and how to use it

**Purpose.** Several AI agents work on this project, one after another or at the same time, and none of them remembers what the others did. `For-AI.md` is the single source of truth for:

1. what the project is and which rules are non-negotiable,
2. what is already finished and verified,
3. what is still open,
4. what each agent changed and why.

**Who owns it.** The human owner (Tara) owns the project. AI agents maintain this file but never delete another agent's information without a reason written in the Change Log.

### 0.1 Before you start working (every session)

1. Read this whole file, then the docs in `penjelasan/` that relate to your task.
2. Check **Section 5 (Open Tasks)** and **Section 6 (Known Issues)**. Do not redo finished work, and do not start something another agent has marked `IN PROGRESS`.
3. If your task conflicts with a rule in Section 2, stop and ask the owner. Do not silently break a rule.
4. If the request is ambiguous and expensive to redo, ask before building. Do not guess design decisions the owner has not made.
5. Mark your task `IN PROGRESS` in Section 5 with your agent name and date, so a parallel agent does not duplicate it.

### 0.2 While you work

- Make the smallest change that solves the task. Do not add features nobody asked for.
- Never edit original art files (PNG, `.aseprite`) unless the task is specifically about importing or slicing them.
- Never leave test screenshots or verification scripts inside `Assets/`.
- If you find a bug that is not part of your task, add it to Section 6 instead of silently fixing or ignoring it.

### 0.3 When you finish (mandatory)

Update this file **before** you tell the owner you are done:

1. Add an entry at the **top** of the Change Log (Section 7), using the template below.
2. Move finished items from Section 5 to Section 4 (Systems Status) or tick them `[x]`.
3. Add new open items and known issues you discovered.
4. If you changed a rule, a control, a file path, a public API or a scene list, update the matching section (not only the Change Log).
5. Keep it factual. Write what you verified, and say how you verified it (Play Mode, compile only, not tested).

**Change Log entry template**

```
### YYYY-MM-DD — <Agent name> — <short title>
- Task: <what the owner asked for>
- Changed: <files / assets / scenes, with paths>
- Behaviour: <what works now, in one or two lines>
- Verified: <Play Mode / compile only / NOT tested>
- Left open: <anything unfinished, with a pointer to Section 5/6>
- Notes for the next AI: <gotchas, decisions, assumptions you made>
```

### 0.4 Writing rules for this file

- Write in English, in short factual bullets. No marketing language and no guesses presented as facts.
- Use exact paths, class names and flag names in `code format`.
- Mark uncertain statements with `(unverified)`.
- Dates are `YYYY-MM-DD`. Frame numbers are 0-based in Unity/JSON and 1-based in the Aseprite UI. Say which one you mean. Aseprite tag ranges are inclusive, so count = end − start + 1.
- If two agents edit this file at once and a git conflict appears (`<<<<<<<`, `=======`, `>>>>>>>`), merge both sides' information and delete the markers. Never commit conflict markers.

---

## 1. Project overview

- **Project:** *Fish The Abyss*, a Unity 2D pixel-art Metroidvania with a fishing mechanic. `MC` is the player character.
- **Art pipeline:** pixel art is drawn in Aseprite by the owner (and AI-assisted drafts), exported as PNG, and imported into Unity.
- **Engine & stack:**
  - Unity `6000.6.7f1`, URP 2D (`com.unity.render-pipelines.universal` `17.6.0`)
  - uGUI + TextMeshPro (`com.unity.ugui` `2.6.0`)
  - New Input System (`com.unity.inputsystem` `1.20.1`, `activeInputHandler: 1`)
- **Design docs in `penjelasan/`:**
  - `AI Enemy1.md`: `Enemy1AI` (`Assets/Scripts/Enemy1AI.cs`) chases horizontally within `detectionRange`, attacks on Animation Event `AttackHitFrame` via `PlayerAttack.PerformAttack`, enters via `BeginBreach()` / `FinishBreach()` when fished up.
  - `Brine Brute.md`: `EnemyBrute` (`Assets/Scripts/EnemyBrute.cs`) spawns from `NextArea > Cave Pond > canFishLeft > EnemySpawnPointLeft` (`BruteFishingSpawn`), 15 HP, guard/counter states, hit flash, knockback.
  - `Movement dan World.md`: `CharMovement` (`Assets/Scripts/Main character/CharMovement.cs`) handles movement, coyote time, jump buffer, wall slide/jump, swimming, fishing (`F` inside `canFishleft` / `canfishright`, facing away from the pond) and `RoomTransition`. **Its control table is outdated.** See Section 3.

## 2. Hard rules (do not break)

- All pixel-art PNGs must be **Point filter, no compression, no mipmaps**, `maxTextureSize >= 4096`. Preserve PPU, slicing, pivots, 9-slice borders, Wrap Mode and Mesh Type. `TrailLoop` keeps `WrapMode.Repeat` and `SpriteMeshType.FullRect`.
- Do **not** redraw, re-slice, resize or edit original art PNGs (exception: fixing un-sliced or auto-sliced `Boss-Dash-FX` sheets according to `Boss-Dash-FX.json`).
- Do **not** alter unrelated gameplay rules or world sprite PPU, and do not add unrequested features (no run disk save, no item use/equip).
- All UI animation and timing uses unscaled time (`Time.unscaledDeltaTime` / `WaitForSecondsRealtime`). UI layout uses a `1280x720` top-left reference (`CanvasScaler`, `Match = 0.5`).
- `HealthHUD` stays event-driven (pooled, no per-frame work or allocations).
- Do not leave temporary screenshots or verification scripts in `Assets/`.
- The owner's art is original. Do not replace it with copies of commercial game art.

## 3. Controls (current, supersedes `Movement dan World.md`)

- Keyboard Attack = `K` (was `Enter`). Jump = `J` (was `Space`).
- `UI/Submit` also includes `Space`. `UI/Backpack` = `Tab` / `I` / Gamepad Select. `UI/TabLeft` = `Q` / LB. `UI/TabRight` = `E` / RB.
- `Escape` / Gamepad Start opens the pause menu. `M` toggles the full map.
- Keys are rebindable at runtime through `GameKeybinds`. Show key labels through it, never hard-code them in prompts.
- Input actions asset: `Assets/Settings/InputSystem_Actions.inputactions`.

---

## 4. Systems status (done and verified unless noted)

### 4.1 Import settings
- `Assets/Editor/PixelArtImportSettings.cs` (menu `Tools/Pixel Art/Apply Import Settings To All Textures` + `AssetPostprocessor`).
- Applied to 138 game PNGs. Excluded: `Assets/Welcome/2d-template.png`, `Packages`, `TextMesh Pro`, `Plugins`, `Editor Default Resources`, font atlases, `Assets/Animation/UI-Extra/Reference/`.
- `Panel_9Slice.png` is `SpriteImportMode.Single`, `MeshType.FullRect`, `Border (40,40,40,40)`.

### 4.2 Fonts & input
- TMP Essentials imported. Font assets: `Assets/UI/Fonts/Cinzel-SemiBold SDF.asset`, `Assets/UI/Fonts/Cardo-Regular SDF.asset`. Materials: `Cinzel_CyanGlow.mat`, `Cinzel_DarkOutline.mat`.

### 4.3 Core session & UI
- `InputLock`, `UIState`, `ItemData`, `Inventory`, `GameSessionConfig`, `GameSession` (auto-bootstrapped via `BeforeSceneLoad`), `ScreenFader` (Canvas sort order 1000, `DontDestroyOnLoad`), `MenuButtonGroup`, `MenuButtonItem`, `UILayoutUtility`, `Checkpoint`.
- Prefabs in `Assets/Prefabs/UI/`: `ScreenFader`, `HealthDrop`, `HealthHUD`, `RespawnScreen`, `BackpackUI`, `CheckpointTestObject`.
- 20 sliced/trimmed UI PNGs in `Assets/Animation/UI-Extra/` are `SpriteMode = Single` (`MeshType = FullRect`) and re-bound across `MainMenu`, `HealthHUD`, `HealthDrop`, `BackpackUI`, `RespawnScreen` and the 6 `ItemData` assets.
- Verified in Play Mode: `MainMenu`, `Start -> SampleScene`, `HealthHUD`, `BackpackUI`, `Checkpoint`, `RespawnScreen` (Respawn & Back to Menu), loot drops, boss flag persistence.

### 4.4 Gameplay hooks
- `CharacterHealth`: `CurrentHealth`, `MaxHealth`, `OnHealthChanged`, `OnMaxHealthChanged`, `OnPlayerDied`, `Heal`, `RestoreFullHealth`, `SetMaxHealth`, `ResetStatusForRespawn`. Player is not destroyed on death. Enemy defeat drops `Worm Bait` + a random fish for `Enemy1AI`.
- `Enemy2Spitter`, `EnemyBrute`: drop 1x `Worm Bait` + 1x random fish (`Cave Carp`, `Glow Fish`, `Red Snapper`).
- `Boss` / `BossArena`: `Boss.IsAnyBossEmerging`, `"BossDefeated"` flag in `GameSession.flags`, drops 1x `Old Key`, no immediate scene reload on player death (`RespawnScreen` handles it).
- `BruteVictoryGate`: `"BruteDefeated"` flag in `GameSession.flags`.
- `CharMovement`: Attack `K`, Jump `J`, exposes `IsFishing`, respects `InputLock.IsLocked` and `IsDead`, `SnapCameraToPlayer()`, `SyncUnlockedAbilities()`, camera offset preserved in `SetFollowCamera()`, local `EnemySpawnPointLeft` fallback under `canFishLeft`.
- `PlayerAttack`: can hit pre-placed scene `Enemy1AI` / `Enemy2Spitter` / `EnemyBrute`.
- `SceneLoadingPortal`: `ScreenFader` transitions, `InputLock` checks, multi-door spawn matching (`destinationSpawnId`), optional gating (`requiresOldKey`, `requiredFlag`, `unlockFlag`, `lockedHint`, `lockedVisual`), `[E]` prompt.
- Items (`Assets/Data/Items/`): `CaveCarp`, `GlowFish`, `RedSnapper`, `WormBait`, `SpinnerLure`, `OldKey`. Config: `Assets/Resources/GameSessionConfig.asset`.

### 4.5 Checkpoint
- `CheckpointTestObject` uses `Checkpoint-Spring-inactive.png`, and switches to `Checkpoint-Spring-active.png` only when its scene and position match the saved MC spawn point. Updating or resetting the checkpoint refreshes visuals. Prefab sprite scale and trigger size are set for the new art.

### 4.6 World & progression
- Scenes (`EditorBuildSettings` order): `0 MainMenu`, `1 SampleScene`, `2 SunkenCrossroads`, `3 TidalShaft`, `4 FloodedDepths`, `5 SkySanctum`, `6 UpperGrotto`, `7 NextArea`, `8 BossArena`.
- `RoomSpawnPoint` (`Assets/Scripts/RoomSpawnPoint.cs`).
- `AbilityUnlockPickup` (`Assets/Scripts/AbilityUnlockPickup.cs`): **Tide Dash** (`FloodedDepths`), **Abyssal Wings / Double Jump** (`SkySanctum`), **Abyssal Key (`OldKey`)** and **Abyssal Vessel (+1 Max HP)** (`UpperGrotto`). Persisted through `GameSession.flags` (`Ability_Dash`, `Ability_DoubleJump`).
- `MetroidvaniaMapHUD` (`Assets/Scripts/UI/MetroidvaniaMapHUD.cs`): corner minimap, full map (`M`, `Escape` closes), area banner, ability/key badges, unlock/checkpoint toasts.

### 4.7 Pause menu & settings
- `GameSettings` (`Assets/Scripts/UI/GameSettings.cs`): `MasterVolume`, `Fullscreen`, `VSync`, `ShowMinimap` via `PlayerPrefs`, applied on `BeforeSceneLoad`.
- `GameKeybinds` (`Assets/Scripts/UI/GameKeybinds.cs`): runtime keyboard rebinding, `PlayerPrefs` persistence, automatic conflict swap, `ESC` cancels listening.
- `PauseMenuController` (`Assets/Scripts/UI/PauseMenuController.cs`, `AfterSceneLoad`, Canvas sort order `95`): Continue, Setting (with Key Bindings sub-panel), Exit to Main Menu (full run teardown: `ScreenFader`, `UIState.ForceClearAll()`, `InputLock.ForceClear()`, `GameSession.NewRun()`, destroy persistent run objects, load `MainMenu`).
- `MainMenuController.OnSettingsPressed()` opens the shared Settings panel (`PauseMenuController.OpenMainMenuSettings`).
- `UIState`: `IsPauseMenuOpen`, `LastModalClosedFrame` (closing Backpack or Map with `Escape` does not immediately open the pause menu). `HealthHUDController.UpdateModalVisibility()` uses `!UIState.IsAnyModalOpen`.
- `GameSessionConfig` holds UI sprites and fonts (`Panel_9Slice`, `Divider`, `Tab_Normal`, `Tab_Selected`, `Cinzel-SemiBold SDF`, `Cardo-Regular SDF`).

### 4.8 Boss (flying boss + dash), verified in Play Mode
- Files: `Boss.cs`, `BossChain.cs`, `BossHead.cs`, `BossArena.cs`, `BossLaser.cs`, `BossPixelCamera.cs`, `BossAttackTrigger.cs`, `BossHurtbox.cs`, `BossArenaAuthoring.cs`, `BossDashFX.cs`, `Assets/Prefabs/Enemies/Boss.prefab`, `Assets/Scenes/BossArena.unity`.
- Boss is airborne after the pond intro. `BossPixelCamera.SetSubmerged(bool)` switches `Boss Pixel Composite` sorting order: `2` (under `Cave Pond`) during the intro splash, `5` once airborne.
- `BossArena`: `swimBounds (-17.5, 1.2, 42.5, 8.3)`, `headReach (-18.5, 0.8, 44, 9.7)`, `pixelCamera` and `pondWaterCollider` wired, scaled `DashBurst` camera shake.
- `Boss`: `introFlyOffset`, `hoverAltitude`, `submergedDip = 0`, gravity-falling limp death with pond impact shake. `State.Dash`: Prepare -> Lock -> Charge -> Leave Map -> Reposition -> Return. Phase 2 at `<= 50%` HP (+1 pass, shorter telegraph). Max 1 damage per pass, whole-body capsule trigger, hit flash without stagger or knockback. Damage values: Bite 1, Tail Slam 1, Laser 2.
- `BossChain`: `BodyLength`, `straight` interpolation, `SnapStraight`.
- `BossAttackTrigger.Hitbox` is a `Collider2D` (so `CapsuleCollider2D` works).
- `BossDashFX` + `BossDashFX.mat`: `Telegraph` 8f @ 80 ms loop, `Burst` 6f @ 60 ms once, `TrailLoop` 8f @ 50 ms tiled loop (sorted `-1`), `TrailFade` 3f @ 60 ms once. Pivots `(0.25, 0.5)` for Telegraph/Burst, `(1.0, 0.5)` for TrailLoop/TrailFade.
- Frame counts (tag ranges are inclusive): Bite = 10, Spit = 12, Death = 12. Bite hitbox ON at 0-based index 5 (UI frame 6), OFF at index 7. Death fade is done in Unity via `_FadeAmount` (`fadeHead` toggle), not baked into the art.

### 4.9 MC attack (visual checks still open)
- `Assets/Animation/MC/attack.anim` keeps its asset identity and uses five existing slices in row-major order (`_0` through `_4`): key times `0.000`, `0.080`, `0.130`, `0.200`, `0.260`, with `_4` held to `0.370` seconds. Frame durations are 80/50/70/60/110 ms. Looping is off. The old `AttackHitFrame` event at `0.050` seconds was removed; `AttackHitStart` and `AttackHitEnd` are at `0.080` and `0.260` seconds.
- `MC/attackarea` is the existing lowercase child and keeps its one trigger `BoxCollider2D`. It is disabled by default. At 100 PPU, size is `(2.50, 1.18)` and offset is `(1.79, -0.19)` Unity units; the previous values were size `(2.28, 0.83)` and offset `(0, -0.28)`.
- `PlayerAttack` opens/closes the collider window, checks overlap in `FixedUpdate` while active, and reuses the existing damage path and values. It clears per-swing `HashSet<Collider2D>` / target tracking at start to prevent repeat damage. `CharMovement` receives both animation events and ends the window on attack exit, interruption, modal/input lock, hurt/death, fishing, and disable; `CharacterHealth` interrupts on damage and respawn. Facing mirrors the existing X offset.
- Starting fishing during an attack is allowed so the existing `InterruptAttack()` path can close the window.
- **NOT verified:** visual meaning/order of all five sprites, body/pivot alignment at clip boundaries, and Scene View gizmo/box alignment. See the open task in Section 5.

---

## 5. Open tasks

Legend: `[ ]` open, `[~]` IN PROGRESS (add agent + date), `[x]` done.

- [ ] **Unity Editor playtest:** open the project, verify compilation, and walk through the 8-room loop, the `Escape` pause menu (Continue, Setting, Exit to Main Menu) and the `MainMenu` Settings modal.
- [ ] Fix `Boss-Head-Anims-bite.png` (imports as 9 slices, expected 10) and `Boss-Head-Anims-spit.png` (imports as 11, expected 12). Then run `Tools/Fish The Abyss/Refresh Boss Animation Bindings`. Slicing source: `Boss-Head-Anims.json`. `Boss.prefab` currently has `biteFrames = 0`, `spitFrames = 0`.
- [ ] Wire water droplet splash FX to `Boss.WaterImpact` once the owner finishes the droplet art.
- [ ] Wire real `Animator` controllers (triggers `Lose`, `Refill`, `Appear`, looping `Idle`) to `HealthDropView` when the art arrives.
- [ ] Implement `BackpackUIController.OnSlotSubmit` (`// TODO`) only if item use/equip is added later.
- [ ] Place the checkpoint prefab in other scenes as needed (final art is already wired).
- [~] **MC attack art** — Copilot, 2026-12-12: implementation and all six interruption cases pass Play Mode checks. **NOT tested:** visual meaning/order of every sprite, body/pivot alignment at clip start/end, and Scene View gizmo/box alignment. A clean zero-runtime-error run is also unverified; `HitFlash.SetAmount` raised `ArgumentNullException` when its `MaterialPropertyBlock` argument was null during Play Mode probes. Keep this item open until these checks pass.

## 6. Known issues / notes

- All PNGs previously had `maxTextureSize = 2048`. Part 1 raised them to 4096. Re-check after adding new textures.
- `Boss-Dash-FX` PNGs were once auto-sliced into small fragments. The correct layout is `256x160` frames per `Boss-Dash-FX.json`. Re-check if the sheets are re-imported.
- `Movement dan World.md` still shows the old controls table. Section 3 of this file is correct.
- Art delivered by the owner or by AI is often not tested in the real Aseprite/Unity pipeline. If an import looks wrong, report it to the owner instead of editing the source art.

---

## 7. Change log (newest first)

### 2026-12-12 — Copilot — MC attack interruption verification
- Task: finish the MC five-frame attack and verify that interruptions cannot leave the player damage area active.
- Changed: `Assets/Animation/MC/attack.anim` (edited in place; same asset/GUID), `Assets/Animation/MC/MC-Attack-Swing-Final.png.meta` (import settings only; source PNG not edited), `Assets/Scripts/Main character/PlayerAttack.cs`, `Assets/Scripts/Main character/CharMovement.cs`, `Assets/Scripts/CharacterHealth.cs`, `Assets/Scenes/SampleScene.unity`, `Assets/Scenes/BossArena.unity`, `Assets/Scenes/FloodedDepths.unity`, `Assets/_Recovery/0.unity`, and this file.
- Behaviour: five frames use 80/50/70/60/110 ms; the `_4` sprite holds to 0.370 s. `AttackHitFrame` at 0.050 s was removed; `AttackHitStart` at 0.080 s enables `MC/attackarea`, and `AttackHitEnd` at 0.260 s disables it. The existing trigger box is disabled by default, size `(2.50, 1.18)`, offset `(1.79, -0.19)` Unity units (old size `(2.28, 0.83)`, offset `(0, -0.28)`). Damage uses the existing overlap path during `FixedUpdate`, with per-swing collider/target HashSets.
- Verified: Play Mode interruption checks PASS for player damage, death + Respawn, Backpack, Escape pause + Continue, fishing started with F in `canFishLeft`, and `SceneLoadingPortal` via its trigger + E. For each, the active collider/window ended, the dummy took no further damage after interruption, and the next swing reopened at the expected point, closed at the end, and damaged the target once. Respawn and scene-load results also showed the collider OFF; the next swing worked. Earlier probes verified timing, once-per-swing damage (including late entry), and both facing directions. No temporary test/probe files remain in `Assets/`.
- Left open: Section 5 remains `[~]`. **NOT tested:** visual meaning/order of all five sprites, clip-boundary body/pivot alignment, and Scene View gizmo/box alignment. A clean zero-runtime-error check is not established; Play Mode probes logged `HitFlash.SetAmount` `ArgumentNullException` (`MaterialPropertyBlock` argument `dest` was null). No C# compile errors were found.
- Notes for the next AI: the existing sliced sprites were mapped by row-major order (`_0` to `_4`, left-to-right then top-to-bottom); their requested visual meaning was not confirmed. Fishing was previously gated by `!isAttacking`; that gate was removed so fishing can call the existing attack-interruption path. The death probe temporarily disabled the MC `HitFlash` component because its property block was null after live script reload; no `HitFlash` source or asset was changed. Do not mark the MC item done until the visual and clean-console checks above are completed.

### 2026-12-12 — Claude — Restructured For-AI.md
- Task: add a how-to-use intro and clean up the file for multi-AI collaboration.
- Changed: `penjelasan/For-AI.md` only. Sections regrouped (rules, controls, status, open tasks, known issues, change log). Resolved a leftover git conflict (kept `BackpackUIController.OnSlotSubmit`, dropped the finished `MainMenuController.OnSettingsPressed` item). Removed stale "What I Intend to Do", "How to Do It" and "Boss & Arena Audit (Current State)" blocks, which described work that is now finished.
- Verified: text only, no code touched.
- Notes for the next AI: the older history below is condensed into Section 4. Add new entries above this one.

### (earlier sessions, condensed)
- UI, inventory, `HealthHUD`, `RespawnScreen`, checkpoint, PNG audit and import settings completed.
- Flying boss, dash attack and `Boss-Dash-FX` wired and verified in Play Mode.
- 8-room Metroidvania map, abilities, minimap, pause menu, settings and key binding added.