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
- Frame counts (tag ranges are inclusive): Bite = 10, Spit = 12, Death = 12. The current Bite/Spit imports contain contiguous 9/11 frames; `BossArenaAuthoring.RefreshBossAnimationBindings` binds those available frames rather than leaving the clips empty. Bite hitbox ON at 0-based index 5 (UI frame 6), OFF at index 7. Death fade is done in Unity via `_FadeAmount` (`fadeHead` toggle), not baked into the art.
- Attack selection: the first attack after the intro retains the existing weighted choice. Thereafter, NEAR (distance to head `< max(Bite range, Tail range) + 1`) selects Bite/Tail/Dash only. FAR starts above that melee range plus `2`; after `0.6 s` continuously FAR, Breath (the `BossHead.Spit` / `Spit` clip, using `BossLaser`) is selected when ready. Breath cooldown starts when it ends (`9 s` Phase 1, `7 s` at `<= 50%` HP); if still FAR after `0.5 s` recovery, the next attack is one forced Dash that bypasses normal Dash cooldown. Returning NEAR cancels that forced Dash. While Breath is cooling down, normal Dash cooldown/repositioning applies. `debugAttackLog` is serialized false by default.
- Breath uses the head/mouth world position, locks aim at the end of its telegraph, and uses the existing terrain raycast to clip the 64-unit maximum beam; the beam renderer remains at sorting order `5`. Play Mode verified a ground target `20.01` units from the head (mouth range `21.00`) was hit for the existing `2` damage, and moving off the locked line dodged it. Walls continue to block the beam.

### 4.9 Hit stop
- `Assets/Scripts/HitStop.cs` is bootstrapped before scene load and persists across scenes. Requests pause scaled gameplay time for real-time durations, extend an active stop only to the longest request, and ignore requests for `0.15 s` after a stop. The previously active `Time.timeScale` is restored; pause/modal/InputLock requests are ignored, and disable, scene change, and player death end an active stop.
- Hit stop is limited to accepted, nonlethal hits from the EnemyBrute counter (`0.09 s`) and Boss Bite (`0.08 s`), Tail Slam (`0.10 s`), Laser/Breath (`0.10 s` once per hit), and Dash (`0.06 s` once per pass). Boss values live on `BossAttackTrigger` instances; the Brute counter value is serialized on `EnemyBrute`. Normal Brute attacks, other enemies, environment damage, and MC attacks do not request hit stop.
- Play Mode measurements: Brute counter `0.09 s`; Bite `0.085 s`; Tail `0.101 s`; Laser `0.100 s`; Dash `0.064 s`. Each restored the prior `timeScale` (`0.6` in the timing probes). Backpack opened during a stop and then closed at the restored scale; fatal damage ended an active stop; actual Respawn returned alive at `timeScale = 1`; and a scene transition during a stop also restored `timeScale = 1`.
- UI/fade timing intentionally uses unscaled time. Gameplay animators use Normal update mode and gameplay movement uses scaled time. No gameplay animation/script was found that continues moving during the stop.
- The current MC health/dash code has no i-frame or dash-invulnerability rejection path to exercise. Hit stop is gated on health actually decreasing and the MC remaining alive; no MC movement, dash-cancel, or no-hit-stun behavior was changed.

### 4.10 MC attack (visual checks still open)
- `Assets/Animation/MC/attack.anim` keeps its asset identity and uses five existing slices in row-major order (`_0` through `_4`): key times `0.000`, `0.080`, `0.130`, `0.200`, `0.260`, with `_4` held to `0.370` seconds. Frame durations are 80/50/70/60/110 ms. Looping is off. The old `AttackHitFrame` event at `0.050` seconds was removed; `AttackHitStart` and `AttackHitEnd` are at `0.080` and `0.260` seconds.
- `MC/attackarea` is the existing lowercase child and keeps its one trigger `BoxCollider2D`. It is disabled by default. At 100 PPU, size is `(2.50, 1.18)` and offset is `(1.79, -0.19)` Unity units; the previous values were size `(2.28, 0.83)` and offset `(0, -0.28)`.
- `PlayerAttack` opens/closes the collider window, checks overlap in `FixedUpdate` while active, and reuses the existing damage path and values. It clears per-swing `HashSet<Collider2D>` / target tracking at start to prevent repeat damage. `CharMovement` ends the window on attack exit, interruption, modal/input lock, death, fishing, scene transition, respawn, and disable. Nonlethal player damage no longer ends the attack window.
- Dash pressed before `0.080 s` is buffered until `AttackHitStart`; the one-slot buffer expires at `0.180 s`. A valid dash pressed from `0.080` through the end of the `0.370 s` attack cancels immediately via `CancelAttackIntoDash()`, which closes the hit window and reuses `StartDash()` without clearing already-hit targets. Normal dash conditions still apply. The existing Dash trigger/state takes priority with zero blend; no attack clip or events are changed.
- Player damage keeps health values/events and `HitFlash`, does not play the hurt state, and does not interrupt movement, attack, or dash. Existing scene knockback values (`2.5` horizontal, `0.25` lift) are scaled to 25% for the player; normal movement input overwrites horizontal velocity. `hurtDuration` remains `0.583 s`, but code inspection found no player invulnerability check: this duration previously drove hurt animation/recovery, not immunity. Scene `blinkDuringInvulnerability` is off. The previous `HitFlash` null `MaterialPropertyBlock` error did not recur after lazy initialization.
- Starting fishing during an attack is allowed so the existing `InterruptAttack()` path can close the window.
- **NOT verified:** visual meaning/order of all five sprites, body/pivot alignment at clip boundaries, and Scene View gizmo/box alignment. See the open task in Section 5.

### 4.11 MC dash animation
- The latest owner-updated `Assets/Animation/MC/MC-Dash-Sheet.png` is `960x320`, sliced row-major into exactly four `480x160` sprites named `MC-Dash_0` through `MC-Dash_3`. Import settings: PPU `100`, Point filter, Uncompressed, no mipmaps, Clamp wrap, Full Rect mesh, max size `4096`.
- All four sprites use the same custom pivot `(207/480, 82/160) = (0.43125, 0.5125)` (pixel pivot `(207, 82)`). Measurement: the character's lowest opaque foot pixel is on top-Y `156`, with its bottom edge 3 px from the frame bottom and foot center x `207`; idle frame 0's lowest opaque row is top-Y `158`, bottom edge 1 px from the bottom, foot center x `80`, and pivot `(80,80)`. At 100 PPU, both foot anchors resolve to local `(0, -0.79)` units. In frame 3, lower wind-streak pixels are separate from the feet and were excluded.
- `Assets/Animation/MC/MC_Dash.anim` uses only `SpriteRenderer.m_Sprite` keys at `0.000`, `0.040`, `0.090`, `0.140`, and a holding key for frame 3 at `0.180` seconds, `Loop Time OFF`, 60 fps, no events and no transform/collider curves. The serialized stop time is `0.180 s`; Unity's `AnimationClip.length` getter reports `0.19666667 s`, while the existing dash timer still hands back to locomotion at `0.180 s`.
- `Assets/Animation/MC/MC.controller` contains `Dash` state and the `Dash` Trigger parameter. `StartDash()`/`CancelAttackIntoDash()` set the trigger and `Dashing=true`; `CharMovement` clears `Dashing` and updates locomotion condition parameters exactly when `dashTimer` reaches zero. `Any State -> Dash` has zero duration/no exit time; Dash returns to idle/run/jump/fall with no blend using condition parameters. No `DashSpeed` parameter is needed because `dashDuration` matches the serialized `0.18 s` clip stop time; state handoff follows `dashTimer`, not Unity's longer `AnimationClip.length` getter.
- Real movement values remain unchanged: `dashDuration = 0.18 s`, `dashCooldown = 0.45 s`.

### 4.12 Ending sequence
- `EndingTrigger` on `Assets/Scenes/BossArena.unity` waits for both the lethal Boss water-impact callback and `BossDefeated`, then starts a 3 s unscaled delay. If the death finishes outside pond bounds and emits no lethal `WaterImpact`, the existing defeat callback becomes the delay origin instead. It sets `EndingPlayed` once per run; `GameSession.NewRun()` clears it through `flags.Clear()`.
- The trigger locks input, closes Backpack/Pause/map modals, hides HealthHUD/map, fades to black for 1.5 s, and loads `Ending` while the persistent `ScreenFader` remains opaque. `PauseMenuController`, `BackpackUIController`, `MetroidvaniaMapHUD`, and `RespawnScreenController` are not bootstrapped or kept active in `Ending`.
- `Assets/Scenes/Ending.unity` has one Screen Space Overlay Canvas, a pure black background, a 1280x720 `CanvasScaler` with Match 0.5, and no EventSystem/player/HUD. `EndingSequenceController` parses `Assets/Data/Credits.txt` into TMP objects under a masked, ScrollRect-free content RectTransform; credits fade in over 1 s and scroll at 60/240 px per reference second. It uses Cinzel/Cardo, the existing cyan glow material, and unscaled timing. No project audio assets were present; active audio sources are still faded over 2 s if present.
- Final sequence defaults: wait 2 s; first line fades in 2 s and holds 3 s; second line fades in 3 s; hold both 4 s; fade both out 2.5 s; remain black 1.5 s; `MainMenu` handles its existing fade-in. Menu teardown calls `UIState.ForceClearAll()`, `InputLock.ForceClear()`, `GameSession.NewRun()`, and destroys persistent run presentation objects.
- Play Mode probe: spawned the Boss through `BossArena.TryCatchBoss`, applied a scripted lethal `TakeHookHit`, and verified `Ending` loaded with `EndingPlayed`, 18 TMP credit lines including `[NAME]`, no player/EventSystem/Pause/Backpack/map/Respawn, and input locked. The full sequence also completed to `MainMenu`; a subsequent Start loaded `SampleScene` with empty flags/inventory and no unlocked abilities. These were scripted probes, not a physical-keyboard combat play-through.
- **Not visually verified:** rendered layout at both 1280x720 and 1920x1080, and live Space/K speed-up interaction. The existing general Unity Editor playtest remains open in Section 5.

---

## 5. Open tasks

Legend: `[ ]` open, `[~]` IN PROGRESS (add agent + date), `[x]` done.

- [ ] **Unity Editor playtest:** open the project, verify compilation, and walk through the 8-room loop, the `Escape` pause menu (Continue, Setting, Exit to Main Menu) and the `MainMenu` Settings modal.
- [x] **Boss ending sequence** — Copilot, 2026-12-15: implementation, scripted Play Mode transition, full sequence return to `MainMenu`, and fresh-run reset verified; visual 1280x720/1920x1080 and physical input checks remain part of the general Editor playtest.
- [ ] Fix the source/import slice counts for `Boss-Head-Anims-bite.png` (9 imported, 10 expected) and `Boss-Head-Anims-spit.png` (11 imported, 12 expected) when the owner permits art/import work. Runtime bindings currently use the available 9/11 contiguous frames, so `Boss.prefab` has nonzero Bite/Spit clips; no source art was edited for the hit-stop/breath task.
- [ ] Wire water droplet splash FX to `Boss.WaterImpact` once the owner finishes the droplet art.
- [ ] Wire real `Animator` controllers (triggers `Lose`, `Refill`, `Appear`, looping `Idle`) to `HealthDropView` when the art arrives.
- [ ] Implement `BackpackUIController.OnSlotSubmit` (`// TODO`) only if item use/equip is added later.
- [ ] Place the checkpoint prefab in other scenes as needed (final art is already wired).
- [x] **Enemy/boss hit stop and airborne boss breath selection** — Copilot, 2026-12-15: implementation and requested Play Mode checks passed; see the Change Log.
- [~] **MC attack art** — Copilot, 2026-12-12: implementation and all six interruption cases pass Play Mode checks. **NOT tested:** visual meaning/order of every sprite, body/pivot alignment at clip start/end, and Scene View gizmo/box alignment. A clean zero-runtime-error run is also unverified; `HitFlash.SetAmount` raised `ArgumentNullException` when its `MaterialPropertyBlock` argument was null during Play Mode probes. Keep this item open until these checks pass.
- [x] **MC dash animation** — Copilot, 2026-12-15: imported the 4-frame sheet, created `MC_Dash`, wired the `Dash` Animator trigger/state, and passed Dash/right/left/cancel/cooldown/exit/feet-alignment Play Mode smoke checks. Captures: `Screenshots/MC-Dash-SideBySide.jpg`.
- [x] **MC dash animation refresh** — Copilot, 2026-12-15: connected the owner's latest 960x320 sheet as four 480x160 sprites, recalculated the shared feet-aligned pivot, and rebound all five `MC_Dash` sprite keys. Unity import settings, slice count, and key references were checked; Play Mode was not run as requested.
- [x] **MC dash-cancel and no-hit-stun** — Copilot, 2026-12-15: implementation and Play Mode probes are complete. The owner confirmed all requested checks pass on 2026-12-15; see the Change Log.

## 6. Known issues / notes

- All PNGs previously had `maxTextureSize = 2048`. Part 1 raised them to 4096. Re-check after adding new textures.
- `Boss-Dash-FX` PNGs were once auto-sliced into small fragments. The correct layout is `256x160` frames per `Boss-Dash-FX.json`. Re-check if the sheets are re-imported.
- `Movement dan World.md` still shows the old controls table. Section 3 of this file is correct.
- Art delivered by the owner or by AI is often not tested in the real Aseprite/Unity pipeline. If an import looks wrong, report it to the owner instead of editing the source art.

---

## 7. Change log (newest first)

### 2026-12-15 — Copilot — Refresh MC dash animation (latest sheet)
- Task: reconnect the MC dash animation after the owner updated the sprite sheet again; do not run Play Mode.
- Changed: `Assets/Animation/MC/MC-Dash-Sheet.png.meta`, `Assets/Animation/MC/MC_Dash.anim`, and this file. Used the supplied PNG without editing its pixels; left movement and gameplay scripts unchanged.
- Import: sheet `960x320`, four row-major `480x160` sprites `MC-Dash_0` to `MC-Dash_3`. Verified Sprite/Multiple, Point, no mipmaps, Uncompressed, Clamp, Full Rect, PPU `100`, max size `4096`.
- Pivot: all frames use `(207/480, 82/160) = (0.43125, 0.5125)`, pixel `(207,82)`. Feet row `156` ends 3 px from the bottom; the idle foot row `158` ends 1 px from the bottom with pivot `(80,80)`. Both yield local foot y `-0.79` at 100 PPU; foot center x is aligned at the common root point.
- Animation: rebound five sprite keys at `0`, `0.04`, `0.09`, `0.14`, `0.18 s` to `MC-Dash_0`, `_1`, `_2`, `_3`, `_3`; retained 60 fps, non-looping, no events or transform curves, and serialized stop time `0.18 s`. Unity's `AnimationClip.length` getter still reports `0.19666667 s`; runtime handoff remains governed by the unchanged dash timer. No Play Mode test was run, per owner request.
- Left open: none for this asset reconnection. In-scene gameplay checks remain the owner's manual test.

### 2026-12-15 — Copilot — Refresh MC dash animation
- Task: import the owner's latest MC dash sheet into the existing dash animation without changing movement or gameplay values.
- Changed: `Assets/Animation/MC/MC-Dash-Sheet.png.meta`, `Assets/Animation/MC/MC_Dash.anim`, and this file. Used the updated PNG as supplied; did not edit art, `MC.controller`, or gameplay scripts.
- Import: sheet is `640x320`, with four row-major `320x160` sprites named `MC-Dash_0` to `MC-Dash_3`. Settings verified as Sprite/Multiple, Point, no mipmaps, Uncompressed, Clamp, Full Rect, PPU 100, max size 4096.
- Pivot: all frames use `(0.565625, 0.50625)` / pixel `(181, 81)`, measured from common dash-foot center and bottom row. Idle frame 0's foot anchor is pixel `(80, 1)` from bottom with pivot `(80, 80)`; dash feet are `(181, 2)` with pivot `(181, 81)`, giving both the same local foot point `(0, -0.79)` at 100 PPU.
- Animation: five sprite keys resolve to the new frames at `0`, `0.04`, `0.09`, `0.14`, and `0.18 s`; 60 fps, no loop/events/transform curves. The serialized stop time remains `0.18 s`. Unity's `AnimationClip.length` getter reports `0.19666667 s`; runtime state handoff remains driven by the existing `0.18 s` dash timer. Animator-controller sampling resolved the sprites in order. Movement duration `0.18 s`, cooldown `0.45 s`, controller, colliders, and attack-cancel logic were not changed.
- Left open: no new in-scene movement/cancel/facing Play Mode pass was run for this art-only refresh; those gameplay checks were previously verified.

### 2026-12-15 — Copilot — MC dash animation wiring
- Task: wire the delivered 4-frame MC dash sheet to the existing dash movement without changing gameplay numbers or hit/attack behavior.
- Changed: `Assets/Animation/MC/MC-Dash-Sheet.png.meta`, `Assets/Animation/MC/MC_Dash.anim`, `Assets/Animation/MC/MC.controller`, `Assets/Scripts/Main character/CharMovement.cs`, `Screenshots/MC-Dash-SideBySide.jpg`, and this file. No PNG art or animation timing/source sprite pixels were edited.
- Behaviour: `MC-Dash-Sheet.png` now has exactly 4 sprites at 299x163. `MC_Dash` uses 40/50/50/40 ms frame keys and holds frame 3 for the 0.180 s clip. `CharMovement.StartDash()` now sets the `Dash` trigger and `Dashing=true`; `Dash` ends through the existing `dashTimer`/locomotion path and resets `Dashing=false`. Real movement remains `0.18 s` duration and `0.45 s` cooldown; no `DashSpeed` parameter was needed.
- Verified: exactly 4 sprites; X pivot `220.3/299 = 0.7367893`; Y pivot `1-(153/163)=0.06134969`, measured from top-Y opaque feet row `153` in Dash frame 0 and idle frame 0 lowest opaque top-Y row `158` with idle pivot Y `0.5`; feet bounds matched in idle/frame0/frame2 isolated captures. Play Mode smoke passed Dash from StartDash, right/left, attack cancellation, cooldown state, hitbox collider unchanged, and exact exit back to locomotion. The console was cleared and no active compile/runtime errors remained.
- Left open: the separate MC attack-art visual meaning/pivot checks remain in Section 5.
- Notes for the next AI: the controller has return-condition bool parameters `Dashing`, `Grounded`, `Moving`, `Jumping`, and `Falling` plus the requested `Dash` trigger. The Dash state has no exit-time and handback is driven by `CharMovement.dashTimer`.

### 2026-12-15 — Copilot — Boss ending sequence
- Task: add a one-shot post-boss ending with credits, final text, input/UI blocking, and a fresh MainMenu run.
- Changed: `Assets/Scripts/UI/EndingTrigger.cs`, `Assets/Scripts/UI/EndingSequenceController.cs`, `Assets/Scripts/Boss/BossArena.cs`, `Assets/Scripts/UI/GameSession.cs`, `Assets/Scripts/UI/PauseMenuController.cs`, `Assets/Scripts/UI/BackpackUIController.cs`, `Assets/Scripts/UI/MetroidvaniaMapHUD.cs`, `Assets/Scripts/UI/HealthHUDController.cs`, `Assets/Scripts/UI/RespawnScreenController.cs`, `Assets/Scenes/BossArena.unity`, `Assets/Scenes/Ending.unity`, `Assets/Data/Credits.txt`, `ProjectSettings/EditorBuildSettings.asset`, and this file. No original art was changed.
- Behaviour: lethal pond impact starts a 3 s unscaled delay (with a defeat-time fallback if no pond impact occurs), then a 1.5 s fader transition loads `Ending`. Credits and final text use unscaled timing; the sequence tears down the run and returns to `MainMenu`.
- Verified: scripted Unity Play Mode probe spawned the real Boss through `BossArena.TryCatchBoss`, applied a lethal hit through `Boss.TakeHookHit`, and confirmed `Ending` loaded with credits and gameplay/UI input blocked. The credits/final-text sequence completed to `MainMenu`; a subsequent Start loaded `SampleScene` with empty flags/inventory and no abilities. Compile types loaded after import; no ending-specific errors occurred in the successful runs.
- Left open: visible resolution checks at 1280x720 and 1920x1080 and physical Space/K interaction; see the general Unity Editor playtest in Section 5.
- Notes for the next AI: `GameSession.NewRun()` clears `EndingPlayed` through its existing `flags.Clear()`. The lethal-water-impact and defeat callbacks are both required when an impact occurs; a no-impact death starts the same delay from the defeat callback. No audio assets were found.

### 2026-12-15 — Copilot — Enemy/boss hit stop and airborne breath
- Task: add hit stop only to Brute counter and Boss Bite, Tail Slam, Laser/Breath, and Dash hits; restore the airborne Boss Breath and FAR/NEAR attack selection.
- Changed: `Assets/Scripts/HitStop.cs`, `Assets/Scripts/EnemyBrute.cs`, `Assets/Scripts/BruteAttackHitbox.cs`, `Assets/Scripts/Boss/Boss.cs`, `Assets/Scripts/Boss/BossAttackTrigger.cs`, `Assets/Scripts/Boss/BossLaser.cs`, `Assets/Scripts/UI/UIState.cs`, `Assets/Editor/BossArenaAuthoring.cs`, `Assets/Prefabs/Enemies/Enemy_Brute.prefab`, `Assets/Prefabs/Enemies/Boss.prefab`, `Assets/Animation/Boss/BossHead.controller`, generated Bite/Spit animation clips, and this file. No source art or MC attack/dash-cancel files were changed for this task; damage values remain unchanged.
- Root cause: Bite and Spit sprite imports had 9 and 11 contiguous frames while `BossArenaAuthoring.Frames` required exactly 10 and 12. It returned empty arrays, serialized zero Bite/Spit frames, and the old attack selector required the full Spit frame count, making Breath ineligible. The authoring binding now accepts the available one-short sequences, and selection checks for nonzero frames.
- Behaviour: FAR is measured from the boss head with the requested `+2` entry / `+1` return hysteresis around the larger melee reach. Continuous FAR for `0.6 s` selects Breath when its 9 s Phase 1 / 7 s Phase 2 cooldown is ready; after Breath ends and `0.5 s` recovery, it forces one Dash if still FAR, otherwise normal NEAR selection resumes. FAR cooldown fallback respects normal Dash cooldown. Initial post-intro attack selection is unchanged. `debugAttackLog` defaults off.
- Verified in Play Mode: 60 s FAR probe fired five Phase 1 Breaths, each followed by Dash, with no consecutive Breaths and intervals about `10.91 s`; Phase 2 logs showed the 7 s cooldown path. A 12 s NEAR probe produced melee/Dash and no Breath. Returning NEAR after Breath cancelled the queued forced Dash and selected Bite. A fresh in-arena ground target `20.01` units from the head was hit by the locked Breath beam for `2`; moving off the line after lock dodged it. Hit-stop measurements were Brute `0.09`, Bite `0.085`, Tail `0.101`, Laser `0.100`, Dash `0.064` seconds. Normal Brute attacks did not stop time. Extension/non-stacking, post-stop ignore window, modal/InputLock rejection, pause restoration, Backpack overlap, lethal Boss-hit suppression, actual death/Respawn, and scene transition restored the prior scale. No C# compile errors or gameplay exceptions occurred in initialized BossArena/Respawn flows. A separate invalid test-only Boss prefab instance was forced into Bite without `Boss.Begin`, producing `BossChain.Pose` NullReference logs; the final lethal-hit probe used an initialized Boss and produced none. Other Console errors were Unity AI integration network failures, with existing SRP Batcher warnings.
- Remaining related note: the source Bite/Spit import count mismatch remains open in Section 5; the runtime binding workaround uses the existing frames without editing art. The MC i-frame/dash-invulnerability rejection path is absent, so those ignored-hit cases are not present to exercise; damage-change/alive gating is implemented. No formal Unity test methods or temporary files in `Assets/` were added.

### 2026-12-15 — Copilot — MC dash cancel and no hit-stun
- Task: add a buffered/immediate dash cancel for the MC attack and remove damage hit-stun without changing attack timing, hitbox, damage, death, or enemy behavior.
- Changed: `Assets/Scripts/Main character/CharMovement.cs`, `Assets/Scripts/Main character/PlayerAttack.cs`, `Assets/Scripts/CharacterHealth.cs`, `Assets/Scripts/HitFlash.cs`, and this file. No art or animation assets changed.
- Behaviour: Dash pressed before `0.080 s` buffers to the animation event; presses from `0.080` to `0.370 s` cancel immediately when normal dash conditions allow. Both use `StartDash()`; cancellation closes `attackarea` through the existing `AttackHitEnd()` path and retains already-hit targets. Player nonlethal damage keeps movement, attack, and dash active, skips the hurt animation/lock, and applies 25% of existing knockback. Lethal damage still closes the attack window and enters the existing locked respawn flow. HitFlash lazily initializes its property block if damage arrives before `Awake`.
- Verified: Play Mode probes passed for `0.040 s` buffering and execution at `0.080 s`, immediate cancel at `0.150 s` and `0.300 s`, locked ability/cooldown rejection, left-facing and no-ground-contact dash paths, hit-before-cancel with no further dash damage, one hit per swing and reattack, hitbox persistence during damage, same-frame movement/jump/swim/dash response, fishing start, InputLock/modal shutdown, scene-transition reset, `OnDisable`, death lock, and the actual Respawn screen reload followed by a successful attack. The owner confirmed all requested checks, including the remaining manual checks, pass on 2026-12-15. No gameplay compile/runtime errors appeared; the Console's Error entries were workspace-path warnings from the Unity integration. No formal Unity test methods were present.
- Left open: None for this task. No player-level i-frame gate was found in the prior code; `hurtDuration = 0.583 s` was used for hurt recovery/animation, not immunity. No invulnerability behavior was added or changed.
- Notes for the next AI: `MC.controller` has no Dash state or dash parameter; normal dash currently uses locomotion animation states. The separate MC attack-art visual checks in Section 5 remain open.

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