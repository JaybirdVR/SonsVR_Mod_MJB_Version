# SonsVR Qwen Research Ledger — 2026-08-08

## Purpose
Durable record of today's Qwen research on The Forest VR so findings are not dependent on one chat context window.

## Stable research configuration
- qwen3.6:27b
- num_ctx 32768
- think (Ollama): Off
- Function Calling: Native
- Web Search: Off for local-source passes
- Knowledge Base: The Forest VR Research
- Prefer bounded kb_exec calls
- Broad single-turn research proved unreliable; smaller bounded passes are preferred.

## Infrastructure findings
- One earlier Open WebUI failure was a real Docker OOM kill.
- Later long runs stopped without Docker OOM/restart/cancel.
- Single kb_exec calls work reliably.
- Turning think Off removed the long post-tool reasoning delay.
- Long native tool chains remain a reliability risk.

## Established The Forest VR architecture

### VRPlayerAdapter
Verified from decompiled source:
- ConvertToVR() deactivates MainCamera.
- Activates VRCameraRig.
- Reparents MainCamera children to a VR camera-offset transform.
- Enables VR-specific player state/hands and sets a PlayMaker vrBool.

### VRPlayerControl
Verified:
- Contains room-scale/player-space alignment and recenter logic.
- Contains centerVrSpaceAroundHead, centerVrSpaceAroundHeadAndMovePlayer, and updateCameraCentre.
- Controls VRIconCam visibility.
- Controls menu-related hand visibility/layer behavior.

### Input/hands already established
- VRCustomRewiredController maps OpenVR controller data into the game's Rewired layer.
- VRHandCurlInputAnimator uses SteamVR skeletal/hand data.
- InteractionSystem.Player is tied to Valve/SteamVR interaction concepts.
- Exact controller and hand pipelines still need dedicated passes.

# PASS A — Camera / HUD

## VRHudControl
Verified:
- Fields: HudCam and VRHudCam.
- Start() switches them exclusively using ForestVR.Enabled.
- VR: HudCam disabled, VRHudCam enabled.
- Flat: HudCam enabled, VRHudCam disabled.

## VRIconCam
Verified from VRPlayerControl.UpdateIconCameraVisibility():
- Enabled when Grabber.IsFocused OR current PlayerView is not World.
- Disabled in normal World view when the grabber is not focused.

## Main camera vs VR rig
Verified from VRPlayerAdapter.ConvertToVR():
- MainCamera deactivated.
- VRCameraRig activated.

## Missing routing source
Types exist but implementation was not yet in KB:
- VRCameraUISwitcher
- VRCameraTextureSwitcher

Important correction:
Qwen's claim that routing is definitively camera-based and not canvas-space reconfiguration is too strong.
Camera switching is verified. Canvas/texture/layer/target changes are still unknown until the switcher implementations are inspected.

# PASS B — Inventory / Menu Interaction

## PlayerViews
Verified states include:
PlaneCrash, Loading, WakingUp, World, Inventory, ClosingInventory, Book, Pause, Death, Loot, Sleep, EndCrash, PlayerList, EndDeactivate.

## VR inventory orientation
Verified:
- PlayerInventory.ToggleInventory() calls MatchInventoryRotation.UpdateVRHeadRotation() in VR.

Unknown:
- Exact positioning/orientation math until MatchInventoryRotation is decompiled.

## Laser pointer activation
Verified from VRPlayerControl.updateWeaponVis():
- laserPointerGo active for inventoryOpen, createGhostMode, or pauseMenuMode.
- animator laserHeld follows the same state.

## VR hands during menus
Verified:
- During pause-menu mode, VRPlayerHands is moved to the HUD layer.

## VirtualCursor
Verified only that VirtualCursor and snap-related types exist.
Not yet verified that the VR laser drives them.

## VRLaserPointerMouseScreenPos
Verified only that the class exists.
Exact raycast/screen-coordinate/event-system behavior remains unknown.

## MouseEventsProxy
Verified only that TheForest.Items.Inventory.MouseEventsProxy exists.
Its scope and VR integration remain unknown.

# Current SonsVR relevance
The Forest provides first-party evidence for a deliberate VR UI stack involving:
1. VR scene-camera rig.
2. Separate VR HUD camera.
3. Additional VRIconCam for non-world/focused states.
4. Menu-specific VR hand/layer changes.
5. VR-specific inventory orientation.
6. Likely pointer/cursor/event bridging, still requiring source verification.

This is directly relevant to SonsVR's symptom where desktop UI/menu content exists but is absent from the HMD.

# Highest-priority missing source
Decompile/add these next:
1. VRCameraUISwitcher
2. VRCameraTextureSwitcher
3. VRLaserPointerMouseScreenPos
4. TheForest.Player.MatchInventoryRotation
5. TheForest.Items.Inventory.MouseEventsProxy
6. TheForest.UI.VirtualCursor
7. VRIconSetup
8. VRGameObjectSwitcher
9. VRComponentSwitcher

Useful if directly referenced:
- TheForest.UI.VrCameraPos
- TheForest.UI.VrLookAtCamera
- VirtualCursor snap-node classes

# Do not re-research
Do not repeat unless new source changes the interpretation:
- HudCam/VRHudCam basic switch
- MainCamera/VRCameraRig basic switch
- VRIconCam activation condition
- laser-pointer activation states
- PlayerViews enum
- mere existence of the missing UI classes

# Next workflow
1. Add missing source to The Forest VR Research KB.
2. Run one bounded UI-routing follow-up on the newly added implementations.
3. Record those findings here.
4. Then move to controller mapping.
5. Then hands/held items.
6. Then cutscene/recenter.
7. Finally synthesize only the patterns relevant to SonsVR architecture.

The Forest is a reference implementation, not the project goal.


# UI FOLLOW-UP — Newly Decompiled Routing/Pointers

## VRCameraUISwitcher
Verified:
- `Update()` assigns `VRCam.targetTexture = TheatreMode` when `ForestVR.Enabled && VRCam != null`.
- It modifies `Camera.targetTexture`; no evidence in this class of Canvas render-mode/worldCamera changes or GameObject activation.

## VRCameraTextureSwitcher
Verified:
- `Update()` branches on `LocalPlayer.Inventory.CurrentView == PlayerInventory.PlayerViews.Inventory`.
- Inventory open: assigns `VRCam.targetTexture = TheatreMode` if currently null.
- Inventory closed: clears `VRCam.targetTexture` if it equals `TheatreMode`.
- This is an inventory-state-dependent render-texture route.

## VRLaserPointerMouseScreenPos
Verified:
- `LateUpdate()` reads `LaserPointer.LastRenderTextureHitViewportPos`.
- Converts that viewport coordinate through `_cam.ViewportToScreenPoint(...)`.
- Writes the result to `TheForest.Utils.Input.VRMouseScreenPos`.
- This file does not directly write Unity `Input.mousePosition`, nor directly invoke Unity EventSystem or NGUI/UICamera.

## MouseEventsProxy
Verified:
- Namespace: `TheForest.Items.Inventory`.
- Exposes `_mouseEnterEvent` and `_mouseExitEvent` UnityEvents.
- `OnMouseEnterCollider()` / `OnMouseExitCollider()` invoke those events.

Caution:
- Qwen inferred that this is specifically a VR-laser replacement for desktop mouse callbacks. That relationship is plausible but not proven by this class alone.

## MatchInventoryRotation
Verified:
- `UpdateVRHeadRotation()` captures `LocalPlayer.vrPlayerControl.VRCamera.localEulerAngles`.
- `Apply()` sets this object's `transform.eulerAngles` to component-wise head rotation * `Scale` + `Offset`.
- No position modification occurs in the inspected method.

## VirtualCursor
Verified:
- Controls `Scene.HudGui.MouseSprite`.
- Converts stored screen-pixel position through `Camera.main.ScreenToWorldPoint` or `Scene.HudGui.GuiCamC.ScreenToWorldPoint`.
- Handles cursor visual/type state.

Caution:
- Qwen inferred VirtualCursor is a separate desktop-oriented path rather than part of the VR laser pipeline. This is supported by the inspected implementation but should remain an architectural interpretation unless direct call/reference evidence is collected.

## VRGameObjectSwitcher / VRComponentSwitcher
Verified:
- These toggle configured default vs VR GameObjects/components based on `ForestVR.Enabled`.
- They provide generic activation/enabling infrastructure used by VR-specific scene setup.

## VRIconSetup
Verified:
- Handles VR icon transform/scale/orientation behavior for VR-visible icon presentation.
- Exact broader role should not be overstated beyond the inspected source.

# Updated UI Architecture Finding

The Forest VR has a verified render-texture UI path:
1. VR-specific GameObjects/components are enabled.
2. A VR camera may be assigned a `RenderTexture` (`TheatreMode`) by `VRCameraUISwitcher` or `VRCameraTextureSwitcher`.
3. VR laser hit viewport coordinates are converted by a camera into screen coordinates and stored in `Input.VRMouseScreenPos`.
4. Inventory orientation has an explicit HMD-relative rotation hook.
5. Some inventory mouse-enter/exit interactions are abstracted through UnityEvents.

Important remaining unknown:
- The consumer/display surface for the `TheatreMode` RenderTexture has not yet been identified.
- The code populating `LaserPointer.LastRenderTextureHitViewportPos` has not yet been inspected.
- The exact consumer of `Input.VRMouseScreenPos` has not yet been traced.

# UI Research Status

The broad UI-routing question is sufficiently mapped to stop this branch for now.

Do NOT spend more time on The Forest UI unless SonsVR inspection later specifically requires:
- TheatreMode consumer/display surface,
- laser hit producer,
- VRMouseScreenPos consumer.

Next planned research subsystem:
- controller mapping

# CONTROLLER MAPPING FOLLOW-UP — VRCustomRewiredController

## Research status
Controller mapping is sufficiently understood to close this branch for now.

## VRCustomRewiredController
Verified from decompiled source:
- Namespace: `TheForest.VR`.
- Extends `MonoBehaviour`.
- Acquires an existing `Rewired.CustomController` with `TheForest.Utils.Input.player.controllers.GetController<CustomController>(0)`.
- Subscribes to `ReInput.InputSourceUpdateEvent`; functional controller sampling occurs in that callback rather than the class's ordinary `Update()` method.
- Discovers separate left/right joystick devices by matching Unity joystick names against `OpenVR Controller - Left` and `OpenVR Controller - Right`.
- Reads controller state through Unity's legacy `UnityEngine.Input` API using `GetAxisRaw`, `GetButton`, and `GetJoystickNames`.
- Builds eight axis mappings and thirteen button/button-like mappings.
- Writes values into fixed element IDs on one existing Rewired `CustomController` using `SetAxisValueById` and `SetButtonValueById`.
- Left and right physical-controller inputs are discovered separately but converge into the same Rewired `CustomController`.
- Grip is represented both as an analog axis and, for two mappings, as a digital button using an axis threshold `> 0f`.
- No smoothing, deadzone correction, normalization, hysteresis, or edge-detection logic was present in the inspected bridge.

## Verified architectural pattern
The Forest VR uses a thin compatibility bridge rather than requiring downstream gameplay code to consume VR-device APIs directly:

`left/right OpenVR-named Unity joystick devices`
→ `UnityEngine.Input`
→ `VRCustomRewiredController`
→ `Rewired.CustomController` fixed element IDs
→ downstream Rewired action system

The inspected source establishes that VR input enters the game's ordinary Rewired player/controller layer through an existing `CustomController`.

## Important qualifications
Do NOT overstate these points without additional source:

1. Upstream OpenVR mechanism
- Verified: Unity reports joystick names matching `OpenVR Controller - Left/Right`, and this class reads them through `UnityEngine.Input`.
- NOT verified from this class alone: the exact SteamVR/OpenVR mechanism that creates or exposes those legacy joystick devices.

2. Replacement vs supplemental controller role
- Verified: this class writes VR state into `CustomController(0)`.
- NOT verified: whether that controller replaces other input sources, supplements keyboard/gamepad controllers, or how Rewired arbitration/controller assignment is configured.

3. Sampling wording
- Verified: left and right values are sampled sequentially within the same `ReInput.InputSourceUpdateEvent` callback.
- Avoid calling that strictly "atomic" unless later evidence establishes stronger timing guarantees.

## Mapping facts worth retaining
Axes include:
- left thumbstick X/Y;
- right thumbstick X/Y;
- left/right trigger analog values;
- left/right grip analog values.

Button/button-like inputs include:
- trigger/grip click mappings;
- left/right touchpad/button mappings;
- additional numbered legacy joystick buttons;
- digital grip mappings derived from grip axes.

Exact downstream gameplay-action semantics for the fixed numeric Rewired element IDs were not established and are not needed for the current architectural question.

## Remaining unknowns — intentionally not pursued now
- What creates/registers `CustomController(0)`.
- Exact Rewired Action → element bindings.
- Exact physical semantics of several numbered legacy joystick buttons.
- Controller reconnection/reset trigger path.
- Whether VR controller input replaces or supplements other controller sources.

These are not currently necessary to understand the reusable architecture pattern.

## SonsVR relevance
The important first-party pattern is preservation of the game's existing input abstraction: VR hardware state is adapted into the game's established Rewired layer rather than forcing gameplay systems to become VR-aware individually.

This may be relevant when evaluating SonsVR input architecture, but The Forest remains a reference implementation rather than proof of what SonsVR should copy.

# CONTROLLER RESEARCH STATUS

Stop controller research here unless later SonsVR evidence specifically requires:
- Rewired controller registration/assignment behavior;
- exact downstream action bindings;
- reconnection behavior;
- exact semantics of an unmapped legacy joystick button.

Next planned subsystem:
- hands / held-item architecture.

Research target should be the ownership/attachment seam:

`tracked hand/controller`
→ `VR hand transform`
→ `interaction hand`
→ `held-item attachment/transform`
→ `existing game inventory/item state`

Do not begin by broadly reading all of `VRPlayerControl`. Finger-curl/skeletal animation is secondary unless directly required to establish held-item ownership or attachment behavior.


# HANDS / HELD-ITEM FOLLOW-UP — Ownership / Attachment Architecture

## Sources examined by Qwen
- `TheForest_VR_InteractionSystem_Player.cs`
- `VRPlayerControl.cs`
- `VRPlayerAdapter.cs`
- `TheForest_Items_Inventory_PlayerInventory.cs`
- `TheForest_Utils_VRHandCurlInputAnimator.cs` (secondary)
- `TheForest_Utils_VRHandInputData.cs` (secondary)

## VR hand/tracking structure
Verified:
- `VRPlayerControl` has separate left/right `Valve.VR.InteractionSystem.Hand` references.
- It also has separate `SteamVR_Behaviour_Pose` references for left/right tracking.
- `ApplyMirroredHands()` obtains SteamVR pose actions named `Rig/HandR` and `Rig/HandL`.
- Hand mirroring changes `handType`, `inputSource`, and pose-action assignment between left/right hands.
- `TheForest.VR.InteractionSystem.Player` adds only a cached typed singleton on top of Valve's InteractionSystem player; no custom attachment logic was found there.

Interpretation:
- The tracked-hand layer is SteamVR/InteractionSystem-based, with pose components providing tracked hand/controller transforms and `Hand` components providing interaction behavior.

Caution:
- Do not state that the inspected source alone proves the full upstream physical-controller → SteamVR action pipeline. The source verifies the SteamVR pose/action components used by the game, not the lower-level device acquisition path.

## Inventory / held-item ownership boundary
Verified from `PlayerInventory`:
- The normal inventory/equipment system remains responsible for equip/unequip state.
- Equip activates the item's existing `_held` GameObject and assigns the relevant equipment slot.
- Unequip/stash follows the ordinary inventory lifecycle; no separate VR equip-state machine was identified in the inspected path.

Verified from `VRPlayerControl`:
- VR code manages visibility/interaction behavior around held-item state.
- `updateWeaponVis()` gates held-item visibility across inventory/create/pause-related states.
- Right-hand hover behavior is adjusted depending on whether an item is equipped.
- `UpdateHandAttachments()` contains explicit special-case attachment/reparenting behavior for the shell.
- Lighter handling has explicit left-hand VR-specific behavior.
- Handedness/mirroring is handled centrally through `ApplyMirroredHands()` rather than by moving ordinary inventory items between arbitrary hand slots.

## Important qualification — generic right-hand attachment linkage remains unproven
Qwen's report stated that the game's general `rightHandHeld` attachment transform is itself inside a SteamVR-driven hierarchy, allowing all ordinary held items to follow the tracked controller automatically.

That is a plausible architectural interpretation, but the inspected source did NOT directly establish the transform/hierarchy linkage between:
- `RightHand.transform` / `RightHandPose`
and
- `LocalPlayer.ScriptSetup.rightHandHeld`.

Therefore the durable verified result is narrower:

1. Inventory owns the ordinary held item object/state.
2. `rightHandHeld` is used as a canonical game-held attachment point in the inspected code.
3. VR code contains centralized visibility, handedness, interaction-radius, and special-case attachment behavior.
4. The exact generic transform connection from the tracked VR hand to `rightHandHeld` remains unknown.

Do not describe the generic transform-proxy linkage as fully verified until prefab hierarchy or direct assignment/reparenting evidence establishes it.

## Centralized vs item-specific architecture
Supported interpretation:
- The architecture is hybrid.
- Core hand state/visibility/handedness behavior is centralized in `VRPlayerControl`.
- The ordinary inventory system retains item lifecycle ownership.
- Explicit item-specific VR exceptions exist (verified examples: shell and lighter).
- No evidence from this pass supports a claim that every weapon/item has its own VR attachment implementation.
- Conversely, do not claim that per-item VR adaptation is absent globally; individual weapon scripts were intentionally not inspected.

## Skeletal / finger animation
`VRHandCurlInputAnimator` and `VRHandInputData` are not required to explain held-item ownership/attachment.
They belong to the hand-animation/finger-data path and should not be researched further unless a later SonsVR question specifically requires skeletal-hand behavior.

## SonsVR relevance
Useful first-party patterns:
- preserve the game's existing inventory/equipment state machine where possible;
- isolate VR-specific hand positioning/interaction behavior from inventory state ownership;
- centralize generic VR hand behavior rather than making every gameplay item VR-aware;
- allow narrowly scoped item-specific exceptions when required;
- keep logical hand assignment/handedness separate from item lifecycle state.

The potentially valuable "single authoritative attachment transform per hand" pattern remains worth testing against SonsVR, but The Forest source inspected so far does not yet prove the complete generic tracked-hand → `rightHandHeld` transform linkage.

# HANDS / HELD-ITEM RESEARCH STATUS

The broad ownership/attachment question is sufficiently mapped to stop this branch.

Do NOT continue into:
- individual weapon scripts;
- finger curl/skeletal animation;
- the complete Valve InteractionSystem;
- arbitrary item exceptions;
unless later SonsVR evidence makes one of those specifically necessary.

Intentional remaining unknowns:
- exact generic `RightHandPose` / `RightHand.transform` → `rightHandHeld` hierarchy or adapter linkage;
- general-purpose arbitrary left-hand held-item path;
- undiscovered per-weapon VR exceptions.

Next planned subsystem:
- cutscene / recenter / player-space architecture.


# CUTSCENE / RECENTER / PLAYER-SPACE FOLLOW-UP — THE FOREST VR

## Research status
The rerun successfully retrieved and inspected the actual source bodies for:
- `VRPlayerControl.cs`
- `VRPlayerAdapter.cs`

It also followed bounded directly relevant context into:
- `TriggerCutScene.cs`
- `VRCutSceneSetup.cs`
- `TheForest_Items_Inventory_PlayerInventory.cs`

The broad player-space/recenter question is sufficiently mapped. Stop this Forest branch after recording the qualifications below.

## Verified transform ownership / recenter architecture

Verified from `VRPlayerControl`:
- `VRCameraRig` is directly translated by the recenter methods.
- `centerVrSpaceAroundHead()` computes the world-space difference between `VRCamera.position` and a target origin, then subtracts that difference from `VRCameraRig.position`.
- The normal target is `VRCameraOrigin`.
- During `PlayerViews.PlaneCrash`, the target switches to `Scene.TriggerCutScene.playerSeatPosVR` or `ClientSeatPosVR`.
- During PlaneCrash recentering, `VRCameraRig` is also yaw-aligned to the selected seat transform while pitch/roll are discarded.
- `centerVrSpaceAroundHeadAndMovePlayer()` performs a horizontal recenter when the offset reaches its threshold and also moves `LocalPlayer.Rigidbody.position` by the corresponding offset.
- `updateCameraCentre()` is an automatic drift-check/recenter path and explicitly returns while `useGhostMode` or `LocalPlayer.AnimControl.introCutScene` is true.
- Locomotion-related recentering is additionally gated by `canUpdateMovement()`.
- `VROffsetTransform` receives inverse yaw during player-facing changes in the inspected locomotion path, separating player/body facing changes from VR-facing offset.

Supported architectural interpretation:
- The authored player/body root and the movable VR rig are separate transform owners.
- The dominant recenter strategy is to move the VR reference frame to compensate for tracked-head displacement relative to an expected game-space origin rather than directly rewriting the tracked head transform.
- Special view states can substitute a different reference origin and, in the PlaneCrash case, add yaw alignment.

## ConvertToVR
Verified from `VRPlayerAdapter.ConvertToVR()`:
- `MainCamera` is deactivated when converting to VR.
- `VRCameraRig` is activated.
- selected components/children associated with the desktop camera/player presentation are disabled, destroyed, or reparented for VR use.
- MainCamera children are reparented to `cameraChildOffsetTranform`.
- `mouthPiece` is reparented to `VREyeCamera`.
- `JointsOffsetTransform` is parented to `VROffsetTransform`.
- VR-specific player hands/state are enabled and the default arms are disabled.

Supported interpretation:
- VR conversion deliberately replaces the authored desktop camera's active presentation role with a separate VR rig while preserving/reusing selected authored child content through reparenting.

## Important qualifications

### 1. Do not invent the VR rig hierarchy
The inspected code does NOT prove the parent-child relationships among:
- `VRCameraRig`
- `VRCamera`
- `VRCameraOrigin`
- `VROffsetTransform`

Qwen repeatedly described them as a "standard SteamVR hierarchy." That is plausible, but not verified by these source files.

Durable wording:
`VRCameraRig` is the transform directly moved by recenter logic; `VRCamera` and `VRCameraOrigin` are compared in world space. Their exact serialized hierarchy remains unverified.

### 2. Tracked-head upstream ownership remains qualified
The inspected source strongly treats `VRCamera` as the current VR head/camera position, but this pass did not establish the complete upstream SteamVR tracking assignment for that transform.

Do not state the full physical-HMD → SteamVR → VRCamera hierarchy as verified from this pass alone.

### 3. introCutScene behavior must not be overstated
Verified:
`updateCameraCentre()` returns when `LocalPlayer.AnimControl.introCutScene` is true.

Not verified:
- that the VR rig therefore remains globally fixed for the entire cinematic;
- that all other systems stop moving the rig;
- that this necessarily produces "free head-look on a fixed viewpoint";
- which exact cutscenes set/clear `introCutScene`.

The guard proves only that this particular automatic camera-centering path is disabled.

### 4. Do not globally claim authored camera motion is never composed into VR
Verified:
- `MainCamera` is deactivated by `ConvertToVR()`.
- the inspected recenter methods operate from origin transforms and VR rig compensation rather than copying `MainCamera` each frame.

Not verified:
- that no other cutscene/camera system ever transfers authored motion into the VR rig;
- that authored cinematic motion is globally ignored or replaced.

Therefore Qwen's statement that The Forest "does NOT copy the authored camera transform during cutscenes" is broader than the inspected evidence supports.

### 5. PlaneCrash transition end was not traced
Verified:
- when CurrentView is `PlaneCrash`, recentering uses the special seat origin and yaw behavior.
- when it is not `PlaneCrash`, those methods fall back to the normal origin/behavior.

Not verified:
- the exact code/time at which PlaneCrash changes back to World;
- the complete waking/post-crash transition sequence;
- whether `introCutScene` is simultaneously active at any part of PlaneCrash.

Do not describe a specific post-crash restoration sequence as observed unless that transition is directly inspected later.

## Durable Forest architecture finding

The Forest VR maintains a distinct movable VR reference frame alongside the game's authored player/body state. Its recenter logic compares the current VR camera/head position to an expected game-space origin and translates `VRCameraRig` to cancel the difference. During normal operation this primarily adjusts VR space; a locomotion-start path can also move the authored player Rigidbody by the corresponding horizontal offset. The PlaneCrash view substitutes seat-specific origins and adds yaw alignment. `ConvertToVR()` deactivates the desktop MainCamera, activates the VR rig, and reparents selected authored camera/player content into VR-specific transforms.

The exact serialized VR-rig hierarchy, complete HMD-tracking upstream path, and full cinematic camera-motion transfer mechanism remain intentionally unproven.

## SonsVR relevance
High-value patterns to compare against current SonsVR:
1. Explicit separation between authored player/body ownership and movable VR reference-space ownership.
2. Recenter by compensating the VR reference frame against an expected game-space origin.
3. State-specific reference origins for scripted sequences instead of one universal gameplay origin.
4. Explicit gates that suspend selected recenter behavior during special authored states.
5. VR conversion that reuses selected authored content while replacing the desktop camera's active presentation role.

These are reference patterns, not evidence that SonsVR should copy The Forest implementation.

# CUTSCENE / RECENTER RESEARCH STATUS

STOP this Forest branch.

Do NOT continue into:
- every cutscene;
- waking sequence details;
- networking details;
- complete SteamVR rig hierarchy;
- locomotion;
unless current SonsVR comparison reveals a specific unresolved dependency.

Next task:
- bounded CURRENT SONSVR architecture cross-reference across camera/reference space, cinematic transitions, UI, input, and held-item ownership.
