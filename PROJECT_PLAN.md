# SonsVR Project Plan

This is the canonical guide for the project. Read it before changing code,
building a DLL, deploying a DLL, or asking for another in-game test.

Last updated: 2026-08-09

## Operating Rule

Only one milestone may be active at a time.

New discoveries that do not block the active milestone go into the Parking Lot.
They do not become active work merely because they are interesting.

Before doing work:

1. State the active milestone.
2. Identify the evidence already available.
3. Decide whether the next action is inspection, implementation, build, deploy,
   or test.
4. Do not mix those phases without saying so.

## Active Milestone: Renderer Architecture Evaluation and Decision

Goal: determine which VR rendering architecture SonsVR should be built around before spending more time repairing renderer-specific symptoms.

Current SonsVR uses an inherited manual dual-eye/OpenVR path in which the authored desktop camera remains active while separate left/right Unity Cameras render to dedicated RenderTextures and are submitted manually to OpenVR. Current research has verified that this architecture requires explicit SonsVR ownership or synchronization across authored-camera transforms, HDRP camera data, Custom Pass targeting, camera transitions, blackout/fade behavior, and VR-specific UI presentation.

Recent evidence strengthens the architectural question:

- Current SonsVR's independent VR eye cameras require explicit `HDAdditionalCameraData` synchronization from the authored source camera.
- Ocean `SimpleUnderwaterController` presentation requires explicit manipulation of shared `CustomPassVolume` camera targeting so both VR eyes participate.
- A concrete stale-target/restoration defect was found in that underwater path: branch-local pass eligibility could survive an authored-camera handoff.
- The correction is staged only in Debug build `6A8B9C24`; runtime/HMD behavior is untested and the installed DLL remains unchanged.
- These findings do not prove the current renderer should be replaced. They are evidence that the project must distinguish isolated implementation bugs from systemic duplication caused by maintaining independent manually rendered eye cameras.

The immediate task is a bounded renderer architecture review comparing:

1. the current SonsVR manual dual-eye/OpenVR renderer;
2. UnityVRMod;
3. UUVR;
4. a Unity XR/OpenXR-style rendering path in which Unity/XR, rather than SonsVR, owns stereo view generation and compositor submission;
5. another architecture only if it contributes a directly relevant implementation pattern.

The review must determine whether to:

- retain the current renderer;
- retain it but refactor/centralize duplicated synchronization;
- replace only the rendering core while preserving other SonsVR systems;
- prototype a bounded Unity XR/OpenXR-style path alongside the current renderer;
- migrate toward another architecture;
- or run two small prototypes because evidence is insufficient.

Decision criteria:

- authored-camera inheritance;
- HDRP compatibility;
- `HDAdditionalCameraData`;
- Custom Passes and Volumes;
- runtime camera components;
- cinematic/source-camera transitions;
- blackout/fade behavior;
- UI compatibility;
- performance and duplicate rendering cost;
- single-pass stereo potential;
- OpenXR/OpenVR viability;
- IL2CPP feasibility;
- migration complexity;
- maintainability and game-update resilience.

The Forest VR research is first-party architectural reference evidence for player-space, recentering, UI routing, input bridging, and inventory/hand ownership. It does **not** establish that The Forest uses the same manual dual-eye renderer as current SonsVR. Do not claim renderer equivalence without direct source evidence.

Do not resume symptom-specific renderer fixes, UI repair, opening-camera repair, performance optimization, or broad refactoring until this architecture review produces a supported direction, except for one narrowly scoped experiment that is explicitly required to answer the architecture question.

The staged ocean Custom Pass correction remains an untested experimental branch point. Do not deploy it automatically. The architecture review must explicitly decide whether to test it first, retain it untested, revert it before a prototype, or keep it regardless of renderer direction.

## Paused Milestone: Stable Camera and UI Foundation

Goal: complete one controlled opening-to-gameplay validation run without losing
the intended camera, control, or essential UI.

This milestone must be completed before motion-controlled hands or VRIK work.

Current work is the controlled opening camera only. The loading transition
passed on `3F739456` and must remain unchanged. From the first helicopter shot
through the crash and pre-gameplay opening, the authored desktop camera owns
the complete VR viewpoint every frame; independent HMD rotation must not
accumulate across animation or branch-camera changes. Pause-menu, inventory,
and controller-ray work remain shelved.

### Current staged build

- Path:
  `SonsVR_Mod/bin/Debug/net6.0/SonsVR_Mod.dll`
- SHA-256:
  `6A8B9C241380416D8570CCD8314E702B717255ADAE3E5EBBEA0652A70F25D281`
- Configuration: Debug
- Deployment state: the newly staged build is not installed. The installed DLL
  remains `7C8BDC6BE488C8E19F90B7F3E7E54E031506C7DE4F0C4417E818C680005B9BFD`;
  no test outcome for that installed build was recorded during this task. The
  earlier `6DB4EE38` ocean run passed the emergency-pouch orientation but failed
  underwater presentation, opening HUD isolation, and the knockout-to-boot
  blackout. Build `1A8C5727` passed cinematic-to-gameplay leveling.
- Deployment ownership: only the user copies DLLs into the Steam/game
  directory. Codex must never write to the installed mod path.
- Staged controlled-opening correction: retain the existing first-person VR
  composition—authored avatar-camera movement plus relative HMD rotation.
  Establish the neutral HMD reference when verified helicopter content first
  becomes visible, rather than several hidden loading seconds earlier, and
  preserve that reference across authored branch-camera switches. This keeps
  natural rotational head-look without allowing a camera switch to redefine
  the center or introduce a persistent left/down or reversed basis. Do not use
  disabled/non-interactive gameplay as a proxy for cinematic ownership. No
  loading presentation or pause-menu behavior was changed.
- Staged drift-boundary refinement: when the shared helicopter hands into the
  laptop/forearm crash sequence, when that shared sequence hands into the
  selected tree/winter/ocean continuation, and when the continuation hands
  into the universal boot sequence, preserve the passing reference for the
  first newly rendered frame and then re-establish neutral. Together with the
  existing visible-helicopter handoff, these are the four requested reset
  points. This avoids a blind camera-adoption reset while bounding accumulated
  tracking offset at authored shot boundaries. Natural rotational head-look
  remains.
- Staged native-effect correction: when a desktop source camera is adopted,
  copy its `HDAdditionalCameraData` to both manually rendered VR eye cameras.
  This supplies the HDRP volume/custom-pass policy required by the branch-owned
  fade-to-black and ocean `SimpleUnderwater` presentation without changing any
  source, body, head, or eye transform.
- Staged pre-boot reset correction: preserve the passing authored reference
  when `MainCameraFP` is adopted early, but do not queue a reset there. Runtime
  evidence proves that adoption occurs roughly 29 seconds before the actual
  cutscene boundary and introduced the visible pre-boot regression. The
  existing interactive-gameplay handoff remains responsible for final leveling.
- Staged emergency-pouch correction: recognize `MainCameraFP` after the native
  cutscene flag drops but before interactive gameplay begins as the universal
  post-boot scripted opening—not free gameplay. Follow its authored position;
  derive yaw from the stable player-avatar origin, follow authored pitch only
  to an 80-degree comfort limit, and keep roll level. Full crash-cinematic and
  normal interactive-gameplay rotation paths remain unchanged.
- Staged opening-HUD correction: do not force the serialized zero-scale shared
  `ScreenSpaceCanvas` to scale one or convert the complete gameplay HUD during
  the opening. Move only `GlobalSubtitlesPlayer` to a dedicated head-locked VR
  canvas until the first interactive-gameplay handoff, then restore its native
  hierarchy and begin the existing gameplay HUD path. AssetRipper identifies
  `ToggleableHUD`, `PauseMenu`, `CutscenePrompts`, multiplayer panels, and the
  subtitle player as separate direct children of the shared canvas; this keeps
  subtitles without presenting the green lower-left HUD plane.
- Staged authored-blackout correction: read the active native
  `FadeToBlack` controllers' generated `_currentLinear`, `_currentSampled`,
  `_target`, and Volume weight. Latch compositor black once the authored fade
  reaches full knockout, preserve it across branch object/camera destruction,
  and release only when the native fade-from-black has actually begun for the
  boot scene. This is event/state driven and does not use a timer or camera
  reset.
- Staged branch-blackout refinement: do not accept a saturated
  `FadeToBlack` while an active tree, ocean, or snow crash-branch camera is
  selected. After that branch hands off, wait for its native fade-from-black
  before arming the existing terminal-knockout latch. This preserves blackout
  at the reconverged boot transition while keeping the branch crash visible.
- Staged ocean-underwater correction: while the opening is active, remove the
  current authored camera's `SimpleUnderwaterController` custom-pass volumes'
  single target-camera restriction so HDRP executes their mask/custom passes
  for both manual VR eye cameras as well as the desktop camera. Restore every
  original target camera and `useTargetCamera` value when camera ownership
  changes, at title, or at interactive-gameplay ownership so an ocean pass
  cannot leak into the following authored shot.
- Staged loading-transition correction: decouple blackout submission from eye
  rendering. OpenVR receives a dedicated black texture while the eye cameras
  continue rendering invisibly; a small bounded probe releases black only
  after consecutive eye frames contain real scene contrast rather than the
  uniform gray loading output. Preserve the existing mirrored Sons loading
  presentation only while the VR player still owns `SonsTitleScene`; cut it
  off immediately when `MainCameraCustcene` in `BlankScene` is adopted, even
  though Unity's active scene and capture panel persist. Then use dedicated
  black until scene content passes the probe. Because the capture becomes
  translucent before camera adoption, also sample it directly and pass it
  through only while the frame remains predominantly dark and opaque. No
  timer or camera-orientation change is included. Keep mirroring the live
  desktop loader, but render its VR panel through an explicitly opaque HDRP-
  compatible material so framebuffer alpha cannot reveal the unfinished gray
  world. While blackout is active, place a large opaque black head-locked quad
  immediately behind the smaller live loader panel so unfinished world output
  cannot appear around its edges. Dedicated black remains the fallback
  whenever the panel is absent.
- Staged correction: limit full authored camera rotation to an active native
  cutscene or a `MainCameraCustcene`; title/menu cameras retain the prior
  roll-stripped alignment.
- Diagnostic-only addition: expose the active intro-laptop page index, page
  count, close-trigger object, active state, and hierarchy path to the bridge.
  This does not change camera or UI behavior.
- Staged laptop interaction correction: bind the authored
  `CutsceneTrigger` observer to `VRHead`, test its collider with a forgiving
  HMD sight ray, preserve the existing grip-to-E path, and invoke the
  trigger's own event only on grip release if native E did not consume it.
  Expose `_introLaptopSightTargeted` and log native-versus-fallback handling.
- Staged page-4 crash correction: remove the unsupported IL2CPP
  `Physics.SphereCastAll` call that aborted every subsequent VR camera update;
  use the target's proven `Collider.Raycast` surface plus bounded geometric
  forgiveness without changing any cinematic transform behavior.
- Verified gameplay-handoff correction: level the VR body when camera
  ownership changes from cinematic/non-interactive to interactive gameplay.
  Live validation showed exactly zero pitch and roll after the transition.
- Failed pause-menu experiment on `DA643D67`: extending the title framebuffer
  capture into paused gameplay activated its VR panel, but Unity's
  `ScreenSpaceOverlay` pause UI was absent from the captured texture and the
  desktop menu presentation also disappeared.
- Staged pause-menu correction: restore framebuffer capture to title-only,
  use `Sons.Gui.PauseMenu.IsActive` as the authoritative native pause state,
  convert only the owning pause canvas to world space while open, place it
  level in front of the HMD, and restore its original render mode, transform,
  scaler, layers, and raycaster state when closed. The separate right-stick
  comfort menu is unchanged.
- AssetRipper-backed pause correction: preserve the resolved 1920x1080
  dimensions explicitly when converting the zero-sized serialized
  `ScreenSpaceCanvas` RectTransform to world space, then restore its original
  anchors, pivot, position, and size when the pause menu closes.
- Staged pause ownership correction: while the native pause menu is active,
  stop the normal gameplay HUD pass from overwriting its level eye-height pose
  and force the converted Canvas layout to rebuild.
- Staged opening-to-gameplay UI correction: rebuild the shared
  `ScreenSpaceCanvas` once at the interactive gameplay ownership handoff so
  stale opening layout geometry does not remain in the lower-left VR eye.
- Controller-ray correction: retain `/pose/raw` for hand tracking, resolve the
  right controller render model's native `tip` component through OpenVR inside
  the DLL, and route both title and in-game pointers through that shared aim
  pose. No action-manifest or game-file replacement is required.
- Pause visibility correction: reparent only the native `PauseMenu` to a
  dedicated runtime world-space Canvas, leaving the shared `ScreenSpaceCanvas`
  untouched and restoring the native parent on close.

### Included fixes awaiting verification

- Preserve an authored cinematic camera's changing aim instead of writing the
  HMD rotation back into the game camera.
- Preserve the authored cinematic camera's full rotation, including the crash
  tumble, while retaining independent HMD look.
- Use the authored cinematic camera position without the normal gameplay
  comfort offset.
- Present an explicit black VR frame while no valid camera-owning scene exists,
  and remove the null scene-name exception from camera discovery.
- Use `CutsceneManager.IsCutscenePlaying()` and first-person-controller state to
  keep `MainCameraFP` cinematic until the boot/attacker sequence actually ends.
- Disable smooth/snap turning and game-camera rotation writes while a cutscene
  owns the view.
- Expose and log cutscene/gameplay camera-ownership transitions for the bridge.
- Fix the VR comfort menu crash when `Shader.Find("Unlit/Color")` is unavailable
  under HDRP.
- Log selected camera ID, hierarchy path, position, rotation, and depth.
- Retain the native-hand inspection references used by the read-only bridge.
- Point at inventory `LayoutItem` objects with a forgiving right-controller
  sphere ray while preserving the game's native hover/highlight callbacks.
- Keep the native inventory cursor, cursor snapping, and virtual mouse systems
  enabled.
- Show a thin controller pointer while the inventory mat is active.

### Acceptance checklist

Run these in order. Record pass/fail and a short observation. Do not repair a
later item while an earlier blocking item is still unclassified.

| Checkpoint | Required result | Status |
| --- | --- | --- |
| Title menu | Correct orientation, readable, controller interaction works | Pass on `4C16BB48`: corrected alignment and New Game selection worked |
| Loading transition | Headset remains black until the authored scene is visible | Pass on `3F739456`: live animated Sons loader remained fully visible with black surroundings, then transitioned directly into the helicopter with no gray leak |
| Helicopter seat | Viewpoint remains correctly centered while preserving natural rotational head-look | Pass on `A5A4DFB5`: viewpoint was substantially better and stayed aligned through the shared helicopter sequence |
| Laptop prompt | Final close/power state is visible and advances the sequence | Pass on `18CD5277`: sight acquired the authored trigger and the sequence advanced without freezing camera updates |
| Helicopter crash | Animated viewpoint remains correctly based through the full crash while preserving natural rotational head-look | Tree branch repeated pass on installed `62248333`: during the 19:31 live run the user reported good POV throughout and the bridge followed the authored tree camera. Ocean POV was otherwise good on `62248333`, but the initial shared-helicopter alignment remained somewhat off and its underwater presentation is absent. Winter remains unverified on `62248333` |
| Attacker/kick shot | Attacker is visible in the headset before the kick | Pass: complete boot/attacker action rendered correctly in FPV |
| Kelvin inspection | View begins facing Kelvin at the authored close distance | Pending |
| Gameplay spawn | Head height and forward direction are plausible | Pass on `1A8C5727`: ownership handoff fired and the live rig measured exactly 0 degrees pitch and 0 degrees roll; user confirmed gameplay looked better |
| HUD | Minimap, vitals, and prompts are readable and sensibly placed | Pending |
| World interaction sight | Nearby targets remain selectable without exact head-gaze alignment | Fail: too strict |
| VR comfort menu | Opens, renders, pointer works, and closes | Pending |
| Game pause/options | Renders in VR, accepts navigation, and can unpause | Pending |
| Inventory mat | Mat is visible at the correct depth and position | Pass: visually correct |
| Mat interaction | Controller ray can highlight and activate items | Fail: gaze does not highlight |
| Inventory exit | Closing inventory restores locomotion and view | Pending |

Post-boot pickup observation on installed `62248333`:

- After the universal boot sequence, standing up and picking up the backpack
  remain correct.
- During the following scripted emergency-pouch pickup, the view rolls through
  an upside-down orientation at the lowest downward point, then returns to
  normal as the character stands.
- This is consistent with the non-authored comfort rotation becoming singular
  when camera forward approaches/crosses vertical and choosing the opposite
  roll solution. Treat it separately from the four cinematic reference resets;
  verify with source/VR rotations before changing the passing opening build.
- The 19:31 tree run reproduced the emergency-pouch flip after interactive
  gameplay had been established on `MainCameraFP`. The bridge did not observe a
  camera-ID, cutscene, or loading-blackout transition during the pickup, and
  the VR rig remained level outside the brief visual event. This narrows the
  next capture to the source-camera forward vector and the temporary
  `interactiveGameplay` state while the pickup animation crosses its lowest
  point.

Knockout-fade evidence on installed `62248333`:

- The 19:31 tree run kept a good viewpoint but reproduced the brief world
  flicker during the interval that should remain black before the boot scene.
- `MainCameraFP` was selected at 19:36:55.169 while native cutscene ownership
  was still active. The authored-reference reset completed at 19:36:55.350;
  native cutscene ownership did not end until 19:37:25.516, and interactive
  gameplay did not begin until 19:37:46.483.
- The loading blackout was inactive throughout this flicker. This rules out a
  loading-blackout release as the cause in the tree run and isolates the defect
  to the native knockout/fade presentation not reaching the VR eye cameras.
- AssetRipper confirms tree, ocean, and snow prefabs each contain an active
  layer-18 `FirstPersonFadeToBlack` controller. It drives a branch-local HDRP
  `FadeToBlackVolume` (priority 4, initial weight 0) at speed `0.2`.
- Live inspection confirms each persistent VR eye has only `Transform` and
  plain `Camera` components. Source inspection confirms the mod creates those
  cameras without HDRP additional-camera data and never copies HDRP volume or
  post-processing state from the authored source camera. The missing HDRP
  camera integration is therefore the leading cause of the absent native fade.
  It is also a strong candidate for the ocean underwater effect, but resolve
  the ocean-specific effect object/profile before treating that as confirmed.

Reset-regression evidence on installed `FE5ABD8E`:

- A second tree run again passed the branch POV but reproduced the forbidden
  scene flash immediately before the boot sequence. The user reports that this
  flash did not exist before the multi-boundary camera-reset change and must be
  treated as directly related to that regression range.
- The build successfully mirrored HDRP camera data onto both eyes at every
  source-camera adoption, but the flash remained. This weakens the hypothesis
  that missing HDRP fade propagation alone causes the flash.
- At 19:53:39.222 the mod adopted `MainCameraFP` while native cutscene
  ownership was still true. The generic authored-camera transition path queued
  the supposed branch-ending reset at 19:53:39.242 and executed it at
  19:53:39.538. Native cutscene ownership did not end until 19:54:08.525,
  nearly 29 seconds later; interactive gameplay began at 19:54:29.516.
- Therefore the current fourth reset is not bound to the actual authored
  branch-ending/boot event. It is a premature `MainCameraFP` camera-adoption
  reset inside the still-authored ending. Remove that generic handoff reset and
  bind any replacement to the real boot visibility/timeline boundary. Preserve
  the passing tree camera composition and do not characterize the compulsory
  emergency-pouch pickup as non-cinematic merely because the native cutscene
  flag has already dropped.

### Opening camera defect contract

Expected behavior: authored first-person opening cinematics place the HMD at
the character's intended eye position and orientation. Seated or otherwise
constrained cinematics own gross body rotation; gameplay turn input must not
rotate the character independently during those states.

Observed behavior:

- During the transition into the helicopter scene, the desktop presents the
  intended black loading screen while the headset renders the unfinished world
  and shader-loading state.
- At the first helicopter/laptop start, the headset initially faces out the
  window while the seated character body is visible to the left.
- Right-stick turning remains active while the character is seatbelted and can
  be used to compensate manually.
- The initial viewpoint is too far forward for the laptop to be comfortably
  readable.
- Roughly one-third to one-half into the seated segment, a transition causes
  the view and laptop to become better aligned.
- During the in-flight crash, the helicopter and disembodied character body
  tumble while the VR view remains largely world-stable.
- The opening can branch into different crash outcomes, including a
  tree/falling sequence, before converging on the `PRESS` badge and kick
  cinematic.
- The shared opening starts at the window and emphasizes the lightning-lit
  mountain, then forces a brief look downward at a life raft before the laptop
  interaction in at least some runs. The raft was initially suspected to
  identify the water branch, but it appeared again before the subsequent crash
  outcome was known. Treat it as shared-or-branch-specific choreography until
  the resulting crash is correlated across runs.
- During the observed water run, the VR view felt almost 90 degrees wrong from
  the beginning of this pre-laptop choreography, whereas non-water helicopter
  laptop runs have aligned correctly. This means the water defect likely
  begins in a branch-specific pre-laptop camera or camera basis; it is not
  confined to the later ocean-impact camera.
- During the post-impact boot sequence, subtitles render correctly in VR but
  the authored first-person action does not. Live capture showed the mod had
  already switched to `MainCameraFP` in `SonsMain` and attached `LocalPlayer`,
  indicating premature gameplay-camera ownership rather than a general VR UI
  or subtitle-rendering failure.
- The `PRESS`/kick sequence is authored as first person but has not remained
  reliably attached to the intended game camera in VR.

Current hypotheses and verified evidence:

1. **Verified:** while the opening load is between valid scenes,
   `FindActiveGameplayScene()` can return a camera with a null scene name.
   `VRSystem.LateUpdate()` passes that null value to `string.Contains`, throws
   `ArgumentNullException` repeatedly, and leaves the VR rig following the
   previous `Main Camera`.
2. **Verified:** both VR eye cameras remain enabled with an all-layers culling
   mask and `Skybox` clear flags during that failure. They therefore render the
   unfinished world instead of the desktop's separate black loading overlay.

3. The opening uses multiple camera instances or Timeline states that share the
   `MainCameraCustcene` name, requiring per-transition anchoring.
4. The selected `MainCameraCustcene` may not always be the authored eye camera;
   the rig currently uses whichever camera the selector returns and copies its
   world position directly.
5. Cinematic rotation currently strips roll, explaining why the helicopter
   tumbles while the headset view remains level.
6. Gameplay turn input is not gated by cinematic/seated ownership and can add
   a persistent yaw offset before later transitions.
7. The fixed 180-degree HMD yaw correction and per-transition body alignment
   may be initialized against different authored camera orientations during the
   opening sequence.

Title regression captured on build
`1C6C9E4C436041BE4EA044C530DF21735CD61DC554DD2B1B2CF162D341B0B46A`:

- The bridge identified the visible state as `SonsTitleScene`, using
  `Main Camera`, with no active cutscene or interactive gameplay ownership.
- The rig body had inherited the title camera's full pitched/rolled rotation.
- Full source rotation must be limited to actual opening/game cinematics. The
  title scene must retain its previous roll-stripped comfort alignment.

Validation evidence from build
`4C16BB4875AFE319F80E7EE0F8DC6AE5EDEFB92AFA6A6DBF5CE5BD8B33C51CCD`:

- Title alignment and controller selection passed after full authored rotation
  was limited to actual cutscene ownership and `MainCameraCustcene`.
- Loading blackout engaged while no source camera existed, but released during
  `BlankScene` before the authored image was ready, producing a white interval.
- The helicopter used `MainCameraCustcene` instance `-110990`, then switched to
  instance `-331516` for the crash. Full authored rotation was preserved and
  the headset followed the tumble correctly.
- The intro laptop accepted scrolling and advanced to the crash, proving its
  controller remained active. The final close/power highlight was not visible;
  do not change the proven cinematic camera path to repair this UI defect.
- The post-crash sequence switched to `MainCameraFP` in `SonsMain` while native
  cutscene state remained true. The boot/attacker scene rendered correctly in
  first person.
- Native cutscene state then became false while gameplay remained disabled;
  interactive gameplay was enabled only when the first-person controller
  became active roughly 24 seconds later.

Tree-crash branch evidence from the diagnostic run:

- The RNG branch selected `MainCameraCustcene` instance `-330118` at
  `HelicopterTreeCrashCutscene(Clone)/positionOffset/introTreeCrash_ANIM_main_helicopter/Chopper/rotateOffset/chopper_CST1/moveOffset/playerCutScene/playerTactiRenderRig/Root/Hips/Spine/Spine1/Spine2/Neck/Neck1/Head/playerCameraNode/MainCameraCustcene`.
- Its initial world rotation was
  `(-0.18686, -0.25411, -0.90749, 0.27743)`. In the headset the view was nearly
  90 degrees wrong across two axes.
- The subsequent switch to `MainCameraFP` restored a correct boot/kick view.
- Do not alter the global cinematic camera path, which passes for the snow
  crash and boot/kick. Inspect the tree prefab's camera-node local orientation
  and apply only a tree-branch-specific correction if the asset evidence
  confirms an incompatible basis.

Laptop page-4 failure captured on staged build `5F041553`:

- At 22:04:00 the authored close trigger became active and the observer bound
  to `VRHead` successfully.
- The next call to `Physics.SphereCastAll` threw `NotSupportedException:
  Method unstripping failed` from `VRPlayer.UpdateIntroLaptopInteraction()`.
  The same exception repeated every frame, aborting `VRPlayer.LateUpdate()`
  before its camera-follow code ran.
- The helicopter continued along its authored animation while the VR rig
  remained at the last completed camera pose, making the user appear suspended
  in space. The live bridge's stale camera state was a consequence, not the
  initiating fault.
- Replace only the unsupported laptop cast with the proven
  `Collider.Raycast` API plus a bounded geometric forgiveness test. Preserve
  the passing seated alignment, crash tumble, and boot/kick camera logic.

Successful opening validation on installed build `18CD5277`:

- The user reported the first perfect complete opening.
- The laptop advanced through screens 0-3, bound its observer to `VRHead`, and
  logged `VR sight target=True` when the authored close target was acquired.
- The rig handed off from the helicopter camera `-110998` to snow-crash camera
  `-333674`, then to `MainCameraFP` `-48324` for the boot/gameplay path.
- Camera ownership remained non-interactive until the first-person controller
  enabled, then changed to `interactiveGameplay=True` at 22:19:00.
- The run logged zero `Method unstripping failed` or IL2CPP-to-managed
  trampoline exceptions.

Ocean-crash branch evidence on installed build `18CD5277`:

- The RNG branch selected `MainCameraCustcene` instance `-330490` at
  `HelicopterOceanCrashCutscene(Clone)/sceneReposition/introLakeCrash_ANIM_helicopter/Chopper/rotateOffset/chopper_CST1/moveOffset/playerCutScene/playerTactiRenderRig/Root/Hips/Spine/Spine1/Spine2/Neck/Neck1/Head/playerCameraNode/MainCameraCustcene`.
- The VR rig inherited roughly 40 degrees of pitch and 91 degrees of roll in
  the ocean cinematic. The desktop showed the authored underwater
  presentation, but the VR eye cameras did not.
- The current game dump confirms this branch owns `ShowDoorTrigger()` and
  `BeginKickDoorSequence()`. The required kick-door target was not visible or
  targetable in VR, and the sequence eventually advanced through its timeout
  path. Reaching gameplay therefore does not prove the interaction passed.
- One earlier timeout path bypassed the later boot/attacker scene and handed
  directly to gameplay. A later water run that was manually skipped out of the
  ocean segment did enter the normal boot/attacker scene with correct VR
  alignment. Therefore the boot scene remains shared by the observed crash
  outcomes; the prior bypass was progression-path behavior, not evidence that
  the water branch lacks the boot scene.
- After `MainCameraFP` became interactive, the live rig still carried roughly
  -31 degrees pitch, -21 degrees yaw, and +4 degrees roll, matching the user's
  persistent left/down view. `snapTurnOffset` was zero.
- Verified cause: `SetSceneAndCamera()` levels the body only when
  `MainCameraFP` is already interactive at camera-selection time. In this run
  the camera appeared while the first-person controller was disabled; the
  later false-to-true gameplay ownership transition did not level the body.
- Fix the false-to-true interactive gameplay transition itself. Do not change
  the snow-crash or boot/kick cinematic camera path, which already passes.

Water-branch pre-laptop evidence from the `DA643D67` run:

- The installed DLL was confirmed as `DA643D67`, so this run did not contain
  the staged native pause-canvas implementation.
- Before the laptop, the authored sequence deliberately looked down at a life
  raft. A second observed raft run also produced the water crash, making the
  raft-to-water correlation 2-for-2. This supports—but does not yet prove—that
  the raft is a water-branch cue.
- The VR view was already almost 90 degrees misaligned during this initial
  look-around/raft sequence. The later live capture found
  `MainCameraCustcene` instance `-330748`, native cutscene ownership active,
  snap-turn offset `0`, and the VR body at approximately
  `(304.2, 283.7, 9.1)` Euler rotation.
- The first misaligned pre-laptop camera was not captured during the original
  water run. The subsequent raft sequence used `MainCameraCustcene` instance
  `-110544` under `OpeningCutscene/playerCameraNode`, with native cinematic
  ownership and snap-turn offset `0`.
- At the reported 180-degree failure, the selected camera had changed to
  `MainCameraCustcene` instance `-330596`, rooted under
  `HelicopterOceanCrashCutscene(Clone)`, while cinematic ownership remained
  active and snap-turn offset remained `0`. The source camera local Euler
  angles were approximately `(33.0, 57.1, 0.0)`, while the VR body was
  approximately `(39.7, 137.2, 29.7)` and the HMD local yaw was approximately
  `165.1` degrees.
- The leading hypothesis is now **supported**: the visible 180-degree error is
  introduced or exposed at the handoff from the shared `OpeningCutscene`
  camera `-110544` to the ocean branch camera `-330596`, not by snap/smooth
  turning. A branch-local basis correction should target this handoff only.
- The orientation failure is not yaw-only. The same capture measured roughly
  `+40` degrees pitch and `+30` degrees roll on the VR body, matching the
  user's report that the headset was wrong across multiple axes.
- The desktop ocean presentation includes an underwater filter/overlay that is
  absent from both VR eyes. The authored source camera and VR eyes share
  `Skybox` clearing, background color, depth/motion-vector textures, and zero
  command buffers, so a missing legacy camera command buffer is ruled out.
  The source camera uses culling mask `-262145`, HDR/MSAA disabled, and no
  target texture; each VR eye uses mask `-1`, HDR/MSAA enabled, and its own
  render texture. The persistent VR eye objects expose only `Transform` and
  `Camera` components. The remaining likely mechanisms are a branch-owned
  screen-space overlay, HDRP/custom-pass or volume state attached outside the
  plain `Camera`, or a desktop-only compositing path. Inspect the ocean prefab
  and its active overlay/volume objects before copying camera flags blindly.
- Manually skipping the end of this ocean segment returned to the shared
  boot/attacker sequence, where the headset view was correctly aligned. This
  brackets both current ocean defects—multi-axis camera basis and missing
  underwater presentation—to `HelicopterOceanCrashCutscene` and its underwater
  presentation rather than `MainCameraFP` or the later boot camera.
- Cheapest discriminating capture: on the next raft-cue run, record every
  selected camera identity/path and source/VR transform from the initial window
  view through the raft look and laptop return. Compare those values against
  one aligned non-water run at the same three checkpoints.

Priority within this paused milestone (resume only after renderer architecture decision):

1. Align the game's interaction sight with the HMD view without modifying
   authored cinematic camera transforms. This blocks the intro-laptop close
   target, world pickups, and other essential interactions.
2. Identify and correct branch-specific opening camera bases. Treat the water
   branch as beginning before the laptop/raft cue, and keep water, tree,
   hillside/snow, and boot/kick corrections isolated from each other.

### Opening camera inspection sequence

Inspect one checkpoint at a time. Do not skip ahead until the bridge capture is
complete for the current state.

The opening branches before the laptop and has these phases, followed by normal
gameplay:

1. **Shared helicopter establishment:** initial window view with the
   lightning-lit mountain as the main authored focal point.
2. **Pre-laptop choreography:** capture the selected camera before, during, and
   immediately after the authored raft/look movement without touching the turn
   stick. Record the eventual crash outcome before classifying this movement as
   shared or branch-specific.
3. **Laptop:** passenger-profile pages and final close/power interaction.
   Capture whether the branch retains the same camera instance and local basis
   when it returns to the laptop.
4. **Crash execution:** RNG-dependent water, tree, hillside/snow, hanging, or
   falling sequence. Capture each branch as a separate camera contract.
5. **Boot/attacker:** the shared final pre-game first-person sequence, including
   the `PRESS` badge dialogue and kick/boot action. Record any timeout or skip
   path that bypasses it as a progression-path exception.
6. **Main gameplay:** `MainCameraFP` ownership is expected only after the
   authored branch has fully completed.

Do not describe the boot sequence as part of main gameplay merely because the
mod has already selected `MainCameraFP`; that premature selection is itself a
defect under investigation.

At every checkpoint capture:

- loaded scene names and active PlayableDirector/Timeline objects;
- selected camera instance ID, hierarchy path, enabled state, depth, and full
  world/local transform;
- all other enabled cameras and their hierarchy paths;
- VR origin, body, head, and eye-camera world/local transforms;
- raw HMD tracking pose and accumulated snap/smooth-turn offset;
- first-person controller enabled state and current input ownership;
- relevant character seat, constraint, animation, or cutscene components.
- the active world-interaction/look controller, its ray origin and direction,
  selected target, range, layer mask, and any aim-assist cone or radius.

Camera alignment and interaction targeting must be evaluated from the same
capture. Do not widen the interaction cone until the ray is proven to originate
from and point along the corrected VR view.

### Current UI observations

- Sight/gaze interaction is too strict and needs a more forgiving target cone or
  pointer.
- HUD elements do not share a coherent placement model. The held-rock icon and
  the nearby-rock pickup prompt do not appear at matching positions.
- The inventory mat renders correctly in VR.
- Looking at mat items does not highlight them.
- Inventory interaction should follow The Forest's controller-ray point-and-click
  model instead of relying on head gaze.
- Source inspection found legacy code that disabled
  `InventoryCursorController`, `LayoutItemCursorSnapping`, and
  `VirtualMouseInput`. Those systems are now preserved.
- Current-game metadata confirms mat objects expose `LayoutItem.OnMouseEnter`,
  `OnMouseOver`, and `OnMouseExit`; the staged build drives those callbacks
  from the right-controller ray.
- The VR-only comfort menu and the game's native pause/options menu are
  separate systems. Right-stick click toggles `[VR UI] In-Game Menu`; it is
  expected to remain inactive when the game's pause menu is opened.
- On the Quest controllers, `B` opens/closes the game's native pause/options
  menu and `Y` opens the crafting inventory mat. Do not instruct the user to
  press `Y` for pause-menu validation.
- During a live native pause-menu test, the game paused and displayed its menu
  on the desktop while the headset still did not show it. The mod had cached
  `PlayerStandin/PlayerUI/ScreenSpaceCanvas`, but it has no native pause-state
  or pause-menu-root binding. The existing `InputGamepadMenuHelper` bridge is
  explicitly title-scene-only.
- Native pause-canvas build `8B4C51C8` still failed visually. Live evidence
  confirms state detection and conversion both ran: `PauseMenu._isActive=true`,
  `IsMirroredUiActive=true`, and `ScreenSpaceCanvas` was active in
  `WorldSpace` at the expected HMD-relative position and 1920x1080-derived
  scale. The actual visuals remained absent in VR.
- `PauseMenu._activateForMenu` identifies the authored roots
  `TitleSceneLoader`, `PauseMenuPostProcessingVolume`, `MenuAudio`, `Panel`,
  and `PauseMenuInputState`; options additionally use `OptionsPanel` and
  `OptionsBacking`. This narrowed the serialized inspection to the activated
  `Panel` and its owning Canvas.
- The completed AssetRipper export places the native hierarchy in
  `SonsMain.unity` as
  `PlayerStandin/PlayerUI/ScreenSpaceCanvas/PauseMenu`. The pause menu has no
  nested Canvas or CanvasGroup; its activated `Panel` is a direct child under
  `PauseMenu`. The owning `ScreenSpaceCanvas` is serialized with zero scale and
  a zero-sized RectTransform because screen-space mode supplies its dimensions
  implicitly. Converting it without assigning an explicit world-space size can
  collapse the visual plane on the next layout pass even while the Canvas and
  pause state remain active.

### Next session: high-priority input correction

- Replace gesture-based jumping with right-controller `A` mapped to the game's
  normal jump action (`Space`).
- Disable the two-controller upward jump gesture.
- Remove the current gameplay `A` to `R` mapping.
- Preserve `A` as UI submit only while a menu or interactive VR panel owns
  input.
- Verify that gameplay jump, reload/rotate actions, and menu submit do not fire
  simultaneously.

### Evidence to capture

Prefer automatic evidence over asking for repeated manual descriptions.

- UnityExplorer bridge state at camera transitions.
- Selected camera log lines from the MelonLoader log.
- Exact timestamp of a brief failure.
- Desktop screenshot and headset screenshot only when they differ materially.
- DLL SHA-256 used for the run.

If a scene has already passed, say so. Use logs and captured bridge state; do
not speak as if it is still live.

### Next opening validation run

Test only the camera foundation in this order; do not open inventory or pause
menus during this run:

1. Loading transition: headset remains black instead of exposing unfinished
   geometry.
2. Shared helicopter establishment: initial window/mountain view is correctly
   aligned and right-stick turning does nothing.
3. Pre-laptop branch cue: identify raft versus non-raft and capture the selected
   camera before, during, and after the authored look movement.
4. Laptop: distance and direction are plausible and the branch-specific camera
   identity/basis is recorded.
5. Helicopter tumble: headset follows the authored crash rotation continuously.
6. Crash outcome: view remains attached through the identified RNG branch.
7. Boot/attacker: badge, attacker, and kick action render in first person where
   the branch includes that sequence; subtitles remain visible.
8. Main gameplay handoff: camera ownership log changes to
   `interactiveGameplay=True`, and normal turning becomes available only then.

## Downstream Milestone: Functional Game UI

Start only after the camera foundation has passed or remaining camera failures
are isolated and non-blocking.

### Required outcomes

- Pause/options menu appears in the headset.
- Controller navigation and submit/cancel work.
- Mouse interaction on the desktop is not required.
- Inventory mat items can be selected and activated.
- Inventory can always be closed.
- HUD canvases are positioned independently rather than all being forced onto
  one head-locked plane.

## Following Milestone: Real Floating Hands

Goal: controller-tracked, game-quality floating hands comparable to The Forest.

### Verified facts

- The current game still contains the `VRPlayerControl` type and old VR fields.
- `ToggleVrControllers(bool)` and `SetHandTracking(bool)` are native no-op
  stubs in the current game build.
- The live LocalPlayer has no `VRPlayerControl` instance and no surviving
  left/right controller GameObjects.
- `WhiteArms/LeftHandTrim` and `WhiteArms/RightHandTrim` are live skinned
  renderers bound to the game's animated arm skeleton.
- The `WhiteArms` rig is visible during normal item animations, including
  holding a small rock.
- `OldSkin/LeftArmMesh1` and `RightArmTattooMesh1` were inactive during the
  observed gameplay state.
- Raw controller poses come from `NativeVRInput.GetPose("PoseLeft")` and
  `NativeVRInput.GetPose("PoseRight")` in
  `TrackingUniverseRawAndUncalibrated`.
- Controller poses must be transformed relative to the raw HMD pose using the
  same tracking-to-world conversion as the existing VR pointer.

### Non-negotiable constraints

- No primitive block hands.
- Do not force `LocalPlayer/PlayerAnimator/Geo` active.
- Do not override the game's arm animator.
- Do not add VRIK merely to make a first floating-hand implementation.
- Do not show controller hands over inventory, cinematics, full-body
  interactions, or native item-hand animations.
- Preserve the game's real hands whenever the game is intentionally animating
  them.

### Implementation sequence

1. Identify or extract a genuine standalone left/right hand mesh and materials.
2. Create visual-only controller hand objects with no gameplay colliders or
   native animation scripts.
3. Transform raw controller poses through the HMD tracking-to-world mapping.
4. Add configurable position and rotation offsets per hand.
5. Hide each floating hand when the corresponding native animated hand is
   active.
6. Hide both hands when the first-person controller is disabled, inventory is
   active, a cinematic camera is selected, or the pause UI owns input.
7. Verify empty-hand gameplay before testing held items.

## Later Milestone: Full Arms / VRIK

This is explicitly deferred.

- The game ships `Il2CppRootMotion.FinalIK`.
- `VRIK`, `IKSolverVR`, `VRIKCalibrator`, and related APIs are available.
- Full arms require animation-layer ownership, shoulder/root calibration, and
  reliable gameplay-state arbitration.
- Floating hands must be stable before this milestone starts.

## Build and Deployment Protocol

### Build

Staging and deployment are separate phases. Codex may edit and rebuild the
staged DLL while the game is running or while an installed build is being
tested. A staged build cannot affect the running game. Only the user copies a
staged DLL into the installed game directory.

The normal handoff build is Debug:

```powershell
dotnet build SonsVR_Mod\SonsVR_Mod.csproj `
  -c Debug `
  --no-restore `
  -p:SonsOfTheForestDir='E:\Steam\steamapps\common\Sons Of The Forest' `
  -p:DeployToGame=false
```

Expected handoff path:

`SonsVR_Mod/bin/Debug/net6.0/SonsVR_Mod.dll`

### Before deployment

1. End the current test and confirm the game is closed.
2. Hash the staged DLL.
3. Hash the currently installed DLL.
4. State exactly which file will be replaced.
5. Do not deploy merely because a build succeeded.

### After deployment

1. Hash the installed DLL and confirm it matches the staged DLL.
2. Record that hash under the active milestone.
3. Test only the agreed checklist.
4. Further work may be built to staging during the test, but must not be
   presented as installed or silently substituted for the build under test.

## Inspection Resources

### Live bridge

- Base URL: `http://127.0.0.1:8765`
- Status: `http://127.0.0.1:8765/api/v1/status`
- OpenAPI: `http://127.0.0.1:8765/openapi.json`
- Read-only; it cannot mutate game state.

### Current game dump

- Root: `D:\SonsVR-Research\CurrentDump`
- Dummy DLLs: `D:\SonsVR-Research\CurrentDump\DummyDll`
- ISIL:
  `D:\SonsVR-Research\CurrentDump\ISIL\IsilDump`
- Current VRPlayerControl ISIL:
  `D:\SonsVR-Research\CurrentDump\ISIL\IsilDump\Sons\TheForest\VR\VRPlayerControl.txt`

### Current AssetRipper export

- Root:
  `D:\SonsVR-Research\AssetRipperExport\ExportedProject`
- Export completed successfully with 59,417 of 59,417 assets.
- Native pause hierarchy:
  `Assets\Sons\Scenes\SonsMain.unity`
- Opening branch prefabs:
  `Assets\GameObject\HelicopterOceanCrashCutscene.prefab`,
  `HelicopterTreeCrashCutscene.prefab`, and
  `HelicopterSnowCrashCutscene.prefab`

### Historical dump

- Repository:
  `https://github.com/NeuralBinary/Sons-of-The-Forest-Dump`
- Treat it as architectural evidence, not proof of current method behavior.

### Runtime logs

- `E:\Steam\steamapps\common\Sons Of The Forest\MelonLoader\Logs`

## Parking Lot

Items remain here until the active milestone is complete.

- VRIK/full-body avatar.
- Motion-controlled melee refinement.
- Bow and two-handed weapon handling.
- Physical crouching.
- Room-scale body collision.
- Per-item hand poses and finger animation.
- Visual polish for controller rays.
- Additional comfort settings.
- UnityExplorer bridge array-index support.
- Project-specific reusable SonsVR Codex skill.
- Packaging, installer, release notes, and public distribution.

## Decision Log

### 2026-08-09

- Audited the local Qwen/Open WebUI research infrastructure. The pre-existing
  `D:\SonsVR-Research\Agent\Tools\ResearchServer` was only partially
  implemented: it exposed three filesystem HTTP endpoints, was not running,
  and had no Open WebUI tool-server connection or container mount. Open WebUI's
  local tool and function tables were empty; `kb_exec` remained enabled as a
  separate built-in workflow.
- Installed ResearchServer `1.0.0` as a bearer-authenticated, read-only service
  on host port `8766`, registered the per-user `SonsVR Research Server` logon
  task, and connected it to Open WebUI as `server:sonsvr-research`. Bound that
  server as a default feature of the existing `SonsVR Research Assistant`
  (`qwen3.6:27b`) without changing or removing `kb_exec` or the existing Unity
  MCP connection.
- The controlled research surface now provides bounded filesystem
  list/search/read/stat/SHA-256, structured read-only PowerShell, single-type
  ILSpyCmd inspection, read-only SQLite queries, read-only Git inspection, and
  log search/tail/window operations. It uses `research-paths.json`; the real
  game root is not generally allowed and only its `MelonLoader\Logs` subtree
  is exposed. Server implementation/config paths are explicitly denied.
- End-to-end Open WebUI verification passed: Qwen generated a native
  `research_fs_list` call for `D:\SonsVR-OpenXR-Descriptor-Test`, Open WebUI's
  tool-server executor returned 14 real top-level entries, and Qwen reported
  observed names including `Plugins`, `SonsOfTheForest_Data`,
  `GameAssembly.dll`, and the descriptor logs without using `kb_exec`.
  Positive checks also passed for PowerShell, ILSpyCmd, SQLite, Git, hashing,
  and all three log operations; attempts to list the installed game root and
  issue a SQLite write were rejected. The temporary API credential used for
  automated verification was removed and API keys were returned to disabled.
- No SonsVR source, staged DLL, installed game file, or production renderer was
  changed or deployed during this infrastructure work.

- Active milestone changed from `Stable Camera and UI Foundation` to
  `Renderer Architecture Evaluation and Decision`. The camera/UI work remains
  preserved below as a paused milestone and regression boundary rather than
  being discarded.
- The immediate strategic question is whether the inherited manual
  dual-eye/OpenVR renderer should be retained, refactored, partially replaced,
  prototyped against a Unity XR/OpenXR-style path, or migrated. Current
  renderer-specific defects are evidence for that decision rather than the
  default next implementation queue.
- The Forest VR research is retained as architectural reference for
  player-space/recenter, UI routing, input bridging, and held-item ownership;
  renderer equivalence with current SonsVR is explicitly unproven.
- The staged ocean Custom Pass correction in Debug build `6A8B9C24` remains
  untested and must not be deployed automatically while the renderer direction
  is under review.

- Staged Debug build `6A8B9C24` with `DeployToGame=false`. The installed DLL
  remained `7C8BDC6B`; no deployment operation occurred.
- Narrow VR-eye presentation parity inspection found that HDRP additional
  camera data is copied symmetrically to both eyes only when `UsedCamera`
  changes. That timing is a plausible stale-state gap, but current source does
  not prove the ocean effect mutates that component. The concrete underwater
  path instead changes shared `CustomPassVolume` targeting: it opened every
  active controller's targeted pass to all cameras and restored it only at
  title or interactive gameplay. Scope the change to passes whose original
  target is the current authored camera, restore them on every camera handoff,
  and rescan immediately for the newly selected camera. This preserves both-eye
  underwater execution while preventing a branch-local pass from remaining
  eligible after the ocean-camera handoff.

### 2026-08-07

- Staged `7C8BDC6B` narrows the authored compositor-black activation boundary.
  A saturated `FadeToBlack` while the selected camera remains under a tree,
  ocean, or snow crash branch is ignored. Once that branch hands off and its
  native fade-from-black begins, the existing terminal-knockout latch is armed
  for the later reconverged boot transition. The MainCameraFP no-reset path,
  post-boot scripted-opening orientation path, loading blackout, and release
  behavior remain unchanged. This build is staged only and has not been
  deployed.

### 2026-08-04

- Added a reproducible AssetRipper SQLite full-text catalog builder and query helper under `Tools/`. A compact research copy now lives at `D:\SonsVR-Research\AssetRipperResearchSlim`: it preserves scenes, prefabs, materials, controllers, shaders, metadata, and text/configuration assets (1.84 GiB), with its searchable catalog at `asset-catalog.sqlite`. The original export's texture and audio-bank payloads were removed after the slim copy was verified, reclaiming 21.13 GiB. The original export retains animation files for authored opening/timeline investigation; those large payloads are intentionally not duplicated in the compact copy.

### 2026-08-03

- Build `3F739456` passed the New Game loading transition. The user confirmed
  the live animated Sons loader remained fully visible, the loading-only black
  surround covered the rest of the headset view, and the transition entered
  the helicopter without exposing gray or unfinished world rendering. Preserve
  this compositor-black, live opaque panel, and loading-backdrop path unchanged
  during later opening-camera work.
- Build `BA9158A6` kept the Sons loader fully opaque and active throughout,
  confirming the live material correction. The user still saw gray around the
  loader rectangle. The remaining leak is spatial rather than alpha-related:
  the panel does not cover the headset FOV. Add a loading-only opaque black
  backdrop behind the panel; do not change its live capture.
- The user clarified that the desktop loader continues animating while only
  its VR copy becomes translucent. A frozen frame would not satisfy the
  requirement. The likely defect is capture alpha being blended by the VR
  panel's shader fallback. Keep the capture live, prefer `HDRP/Unlit`, bind all
  known HDRP/built-in texture properties, and force opaque surface, blend,
  render-tag, queue, color-alpha, alpha-test, and depth-write settings.
- Build `6B979144` passed the safety requirement: the user saw the Sons loader,
  then solid black, then helicopter, with no gray. Live probe evidence showed
  the fade state at mean luminance 108-129 with only 3-9% dark pixels. The user
  prefers the desktop loader throughout. Cache the prior opaque capture and
  freeze that presentation through the black gap while retaining dedicated
  black as the fail-safe.
- Build `78F4924A` produced zero visible change. Its log shows blackout began
  about 40 seconds before opening-camera adoption, proving the title capture
  becomes translucent during that pre-adoption interval. Scene ownership
  cannot delimit the fade. Use the already-bounded eye probe throughout
  blackout and stop pass-through when the captured frame ceases to be
  predominantly dark/opaque.
- Build `D45F2201` restored the Sons loading presentation but passed it through
  too long: the capture panel remained active because Unity's active scene was
  still `SonsTitleScene`, then faded mostly transparent over the unfinished
  gray world. End pass-through when VRPlayer ownership changes from
  `SonsTitleScene` to the `BlankScene` opening camera, regardless of the active
  scene or panel object's lingering active state.
- Build `A428795D` eliminated the gray interval and released directly into the
  helicopter after two verified content frames. It was only a partial pass
  because dedicated black also hid the mirrored Sons loading presentation.
  Preserve that existing title-capture panel while visible, then use dedicated
  black only for the gap between that panel and verified scene content.
- Build `6759DB6D` was rejected live. At the user's gray signal the opening
  camera was already moving quickly and the blackout state had released; the
  helicopter appeared roughly ten seconds later. Camera motion is therefore
  not readiness. Blackout must be independent of eye rendering so hidden eye
  content can be measured directly while OpenVR continues receiving black.
- Build `CD6D9EF8` was rejected with no visible improvement. Its log proves
  the two-eye readiness gate completed, while live inspection proves the
  adopted camera was an active `MainCameraCustcene` in `BlankScene` whose
  clear mode remained `Skybox` with a blue-gray background. The same camera
  later moved hundreds of metres once the helicopter became visible. Opening
  release must therefore wait for authored camera motion, not merely a valid
  rendered frame.
- Live run at 16:12:39 enabled the VR loading blackout, discovered the opening
  `MainCameraCustcene` at 16:13:20, and disabled blackout before the adopted
  camera had completed a VR eye frame. The user saw bright gray before the
  helicopter image. Release is now gated on a completed black submit followed
  by a successful two-eye submit from the adopted camera; fixed delays and all
  orientation branches remain untouched.
- The tree-only local-Y camera-basis experiment was rejected: the user
  reported that it flipped the rope-cutting/tree scene completely backward.
- The staged pause-only correction `FE96E1F9` replaces the failed shared-canvas
  conversion with a dedicated runtime Canvas; camera work is intentionally not
  part of this test.
- Live run at 15:46:13 selected the tree branch camera `MainCameraCustcene`
  instance `-333176` under `HelicopterTreeCrashCutscene(Clone)`, and the user
  reported the VR view was off. This reproduces the previously isolated
  tree-branch camera-basis defect; it is not evidence that the ocean branch is
  being forced.
- The same run logged a `NullReferenceException` at 15:44:30 in
  `VRPlayer.UpdateCameraOwnershipState()` while the opening camera was being
  established. The exception occurred before the subsequent opening-camera
  handoff and is a separate candidate for stale-view behavior during loading.

- The completed current-build AssetRipper export disproved the nested-pause-
  canvas hypothesis. The activated pause `Panel` is under the same root Canvas,
  while that root's serialized RectTransform has no explicit dimensions.
  Preserve the resolved screen size during world-space conversion rather than
  moving a different menu object or touching the camera path.

### 2026-08-02

- Live opening inspection confirmed that the headset loading leak is caused by
  a null scene-name exception in `VRSystem.LateUpdate`, followed by the VR rig
  continuing to render the previous world camera with all layers and skybox
  clearing. The loading fix must combine null-safe camera selection with an
  explicit VR blackout state; it must not depend on unfinished world geometry
  being hidden by chance.
- AssetRipper confirmed `LookAtArmTrigger` is an authored layer-28 GameObject
  with a sphere collider, `CutsceneTrigger`, and world-space prompt Canvas.
  Its event calls `OpeningCutscene.StartCrashSequence`; the current game
  exposes `CutsceneTrigger.SetObserverTransform(Transform)` and
  `EventTriggered()`. The sequence's timeout must not be treated as evidence
  that the E interaction succeeded.

### 2026-07-31

- Stopped using primitive hand geometry.
- Rejected forced activation of the normal first-person arm hierarchy.
- Confirmed the old native VR controller activation methods are stubs.
- Confirmed the live prefab has no native `VRPlayerControl` instance.
- Identified the live `WhiteArms` animated hand rig.
- Confirmed inventory disables the first-person controller before the inventory
  camera becomes active; hand suppression must react immediately.
- Reconstructed the opening camera sequence from logs:
  two `MainCameraCustcene` selections followed by `MainCameraFP`.
- Removed the destructive non-gameplay camera rotation write.
- Fixed the HDRP pointer-material null crash.
- Replaced inventory head-gaze assumptions with a forgiving controller sphere
  ray that retains native `LayoutItem` behavior.
- Removed the inventory-controller shutdown path.
- Standardized the staged handoff location on the Debug output folder.
- Classified gesture-based jumping as incorrect for normal motion-controller
  gameplay; next implementation maps right-controller `A` to jump and removes
  the upward two-hand gesture.
