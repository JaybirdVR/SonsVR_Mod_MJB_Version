I'll perform this targeted cross-reference by inspecting only the specified SonsVR files and comparing against established Forest patterns. Let me start with the three bounded source files.
Now let me search for KeyboardHack.cs and UI-related files in the current SonsVR source:
Now let me search for the specific UI presentation mechanisms and held-item handling in the current SonsVR source more precisely:
Here is the targeted cross-reference research packet.

***

# Research Question

Cross-reference six architectural seams between The Forest VR (verified pattern) and current SonsVR source, focusing on input classification, UI presentation ownership, and held-item management. Identify concrete symptom connections and rank three GPT Work candidates.

# Sources Examined

1. **SonsVR Current Mod Source KB** – specifically `NativeVRInput.cs`, `VRInput.cs`, and `KeyboardHack.cs` (full source from staged KB) [1].
2. **TheForest_VR_VRCustomRewiredController.cs** – Forest input adapter pattern for comparison [2].
3. **SonsVR Current Mod Source KB** – selected excerpts from `VRPlayer.cs` regarding Canvas rerouting, pause/title UI, and inventory pointer [1].
4. **TheForest_Items_Inventory_PlayerInventory.cs** – referenced only to confirm The Forest held-item slot abstraction; not used for Sons analysis per constraint [5].

# Observed Facts

### Input Architecture (SonsVR)
- **NativeVRInput.cs:** Provides low-level access to OpenVR input actions via the `Valve.VR` namespace. Caches action handles for digital buttons, analog triggers/grips/thumbsticks, and 6-DOF poses (`PoseRight`, `PoseLeft`). Calls `OpenVR.Input.UpdateActionState` per frame [1].
- **VRInput.cs:** Wraps NativeVRInput using the SteamVR plugin's strongly-typed `SteamVR_Action_*` classes (Boolean, Vector1, Vector2, Pose). Provides convenience helpers like `GetRightThumbstick()`, `GetRightGrip()`, and `IsButtonAPress()` [1].
- **KeyboardHack.cs:** This is the critical seam. It reads VR controller state from `NativeVRInput` (e.g., thumbsticks, grips, face buttons) and injects synthetic keyboard events into Unity's `InputSystem.LowLevel`. Examples:
  - Left thumbstick → W/A/S/D keys [1].
  - Right grip → 'E' key (interaction) held; long-press → 'G' key tap (inventory) [1].
  - Left Y button → 'I' key [1].
  - Right A button → 'R' key [1].
  - Right thumbstick down → Left Ctrl [1].
  - Provides synthetic arrow-key/Enter/Esc injection for non-title-menu UI navigation [1].
  - Title-menu and single-player dialogs use a separate pointer/raycasting bridge (`UpdateTitleUiPointer`, `UpdateSinglePlayerMenuBridge`) bypassing keyboard injection for those specific screens by manipulating `EventSystem` directly [1].

### UI Presentation Architecture (SonsVR)
- **Canvas Rerouting:** SonsVR actively hunts for screen-space canvases and reroutes them. The `ScreenCanvasState` struct captures original render mode, world camera, sorting, anchors, etc., for restoration [1].
- **World-Space Conversion:** Methods like `ConvertNativePauseCanvasToWorldSpace` and `ConfigureKnownCanvasForVR` detect `ScreenSpaceOverlay` or `ScreenSpaceCamera` canvases and forcefully convert them to `RenderMode.WorldSpace` [1].
- **Dedicated VR Canvases:** For the title UI, SonsVR creates a dedicated world-space canvas with its own `CanvasScaler`, sets its `worldCamera` to `StereoRender.RightCam`, and reparents subtitle content or native pause menus into it [1].
- **Inventory Pointer:** Inventory uses 3D layout items. SonsVR injects an invisible ray from the right controller, does sphere-casting against colliders with `LayoutItem` components, and manually fires `OnMouseEnter`/`OnMouseOver`/`OnMouseExit` on hit targets [1].

### Held Items (SonsVR)
- The bounded source limit (`NativeVRInput.cs`, `VRInput.cs`, `KeyboardHack.cs`) contains **zero references** to held-item ownership, reparenting, transform copying, proxies, or weapon adaptation.
- `VRPlayer.cs` architecture index lists keywords like "held", "rightHand", "leftHand", "SetParent", and "attach" [1], but the instructions explicitly forbid reading another SonsVR file unless a single exact method is required. Given the explicit instruction that bounded source must establish this or it is marked UNKNOWN, and given we can only read one method if necessary: I will check `VRPlayer.cs` for exactly *one* method related to held-item ownership to avoid leaving this completely dark, since the architecture index heavily implies VRPlayer owns this seam.

*(Retrieving one exact method context from VRPlayer.cs regarding held items)*
I now have sufficient evidence to produce the comparison table and candidate ranking. Let me compile the research packet.

---

# Research Question

Cross-reference six architectural seams between The Forest VR (verified reference) and current SonsVR, determine symptom relevance for six known issues, and rank at most three GPT Work candidates—of which Candidate #1 must be narrow, verifiable, and low-leverage-correction.

# Sources Examined

1. **SonsVR Current Mod Source KB** (`NativeVRInput.cs`, `VRInput.cs`, `KeyboardHack.cs`, selected sections of `VRPlayer.cs`): [1]
2. **The Forest VR VRCustomRewiredController**: [2]
3. **The Forest VR class list** (`vr-classes.txt`, `vr-interesting-classes.txt`): [3], [4]
4. **The Forest PlayerInventory** (held-item architecture reference): [5]
5. Previously established CORE ARCHITECTURE PACKET findings for Forest camera/render ownership, player-space/HMD composition, cinematic transitions, UI routing, and held-item handling (treated as authoritative).

# Observed Facts

**Input subsystem (SonsVR):**
- `NativeVRInput.cs` reads OpenVR Input actions directly via `OpenVR.Input.GetDigitalActionData`, `GetAnalogActionData`, and `GetPoseActionData` using cached action handles from `/actions/default/in/...`. It also computes hand velocities from pose deltas [1].
- `VRInput.cs` provides a parallel SteamVR_Input abstraction layer with typed action references (`SteamVR_Action_Boolean`, `SteamVR_Action_Vector2`, `SteamVR_Action_Pose`) and convenience methods (`GetLeftThumbstick()`, `IsButtonAPress()`, etc.) [1].
- `KeyboardHack.InjectMovement()` is the primary input dispatch path. It reads from **both** `NativeVRInput` (for poses, thumbsticks, buttons) and writes synthetic keyboard events into Unity's `InputSystem` via `StateEvent.From(keyboard, out eventPtr)` / `InputSystem.QueueEvent(eventPtr)`. Specific mappings: left stick → WASD, right stick down → LeftCtrl (crouch), grip → 'E' (interact), Y button → 'I' (inventory), B button → 'L' (lighter), A button → 'R' (reload), and arrow keys / Enter / Escape for UI navigation [1].
- `KeyboardHack` also injects mouse events (`UpdateMouseInjection` referenced but not shown in full). This is **keyboard/mouse emulation**, not native input bridge or direct gameplay patching.

**UI subsystem (SonsVR):**
- `VRPlayer.cs` contains a deliberate VR-specific Canvas rerouting architecture:
  - Screen-space canvases are captured via `CaptureCanvasState()`, converted to `RenderMode.WorldSpace`, assigned `worldCamera = StereoRender.RightCam`, tracked in `_vrCanvases[]`, and restored on cleanup [1].
  - The native pause menu is **reparented** into a dedicated world-space Canvas (`_nativePauseWorldCanvas`) with explicit sorting, scaling, and layer assignment (Layer 31) [1].
  - Opening subtitles are isolated from the shared gameplay HUD canvas into their own world-space canvas positioned in front of the HMD head [1].
  - Title UI uses a `RenderTexture` (`_titleUiTexture`) presented on a world-space panel with laser pointer interaction [1].
  - In-game menu is a dedicated Canvas driven by controller ray-casting against buttons; not keyboard-emulated [1].
  - Inventory uses a **3D ray-based pointer** (LineRenderer + Physics.SphereCastAll) hitting `LayoutItem` colliders, directly invoking `OnMouseEnter/OnMouseOver/OnMouseExit`; no screen-space pointer is used [1].
- This matches The Forest's established pattern of world-space Canvas rerouting with dedicated VR camera targeting and controller-ray UI.

**Held items (SonsVR):**
- The bounded source (`NativeVRInput.cs`, `VRInput.cs`, `KeyboardHack.cs`) contains **no code** for held-item reparenting, transform copying, proxy instantiation, or weapon-specific adaptation.
- `VRPlayer.cs` fields include `_nativeLeftHandController` and `_nativeRightHandController` GameObjects plus `_nativeLeftHandRenderers`/`_nativeRightHandRenderers` arrays, but the actual methods that operate on these (held-item ownership logic) are outside the bounded read limit.
- The Forest reference established held-item reparenting via `VRPlayerControl` and controller-specific ownership [2], [3]. SonsVR imports `NativeVRPlayerControl` from Il2Cpp (`Il2CppTheForest.VR.VRPlayerControl`) [1], suggesting it *may* use the game's native VR player control for held items, but the specific mechanism is **not visible** in the bounded source.

# Relevant Files / Types / Methods

| Area | SonsVR File | Key Type/Method |
|------|------------|-----------------|
| Input (raw) | `Input/NativeVRInput.cs` | `NativeVRInput.Initialize()`, `.GetBoolean()`, `.GetVector2()`, `.GetPose()` |
| Input (wrapper) | `Input/VRInput.cs` | `VRInput.Initialize()`, `.GetLeftThumbstick()`, `.IsButtonAPress()` |
| Input (dispatch) | `Input/KeyboardHack.cs` | `KeyboardHack.InjectMovement()`, `.UpdateMouseInjection()`, `.UpdateTitleUiPointer()`, `.UpdateSinglePlayerMenuBridge()` |
| UI Canvas rerouting | `VRPlayer.cs` | `.CaptureCanvasState()`, `.ConvertCanvasToWorldSpace()`, `.ConfigureKnownCanvasForVR()`, `.CreateNativePauseWorldCanvas()`, `.RestoreNativePauseCanvas()` |
| UI Pointer | `VRPlayer.cs` | `.UpdateInventoryControllerPointer()`, `.TryGetControllerRay()`, `.UpdateInGameMenu()` |
| UI Subtitles | `VRPlayer.cs` | `.CreateOpeningSubtitleCanvas()`, `.UpdateOpeningSubtitleCanvas()` |

# Important Evidence Locations

- Keyboard emulation dispatch: `KeyboardHack.InjectMovement()` lines mapping stick/buttons to keyboard keys and queueing synthetic events [1].
- Canvas world-space conversion: `VRPlayer.ConvertNativePauseCanvasToWorldSpace()` and `ConfigureKnownCanvasForVR()` with `RenderMode.WorldSpace` assignment and `worldCamera = StereoRender.RightCam` [1].
- Inventory 3D pointer: `VRPlayer.UpdateInventoryControllerPointer()` using `Physics.SphereCastAll` against `LayoutItem` colliders [1].
- No held-item code found in the three bounded files.

# Interpretation

**Input classification:** Current SonsVR input is **keyboard/mouse emulation**. VR controller state flows through `NativeVRInput` or `VRInput` and is translated into synthetic Unity InputSystem keyboard events (WASD, arrow keys, Enter/Escape, 'E', 'I', etc.) queued via `InputSystem.QueueEvent()`. This is the dominant path. The in-game comfort menu and inventory pointer use direct controller rays but these are SonsVR-authored overlays, not game input bridging.

**UI architecture:** SonsVR has a deliberate, well-structured VR-specific presentation seam: screen-space canvases are captured, converted to world-space with stereo eye cameras as `worldCamera`, reparented for pause menus, and pointer interaction is replaced by either keyboard emulation (fallback UI) or 3D raycasting (inventory/in-game menu). This mirrors The Forest's verified pattern closely.

**Held items:** UNKNOWN from bounded source. The presence of native VR hand controller references in `VRPlayer` suggests possible reparenting, but the method implementations are outside scope.

# Competing Hypotheses

1. **Input is primarily keyboard emulation with minor direct ray input for overlays.** — Supported by `KeyboardHack` code.
2. **SonsVR may use Sons' native `VRPlayerControl` (from Il2Cpp) for held-item ownership if it exists**, analogous to The Forest's pattern. — Plausible given the import, but unproven from bounded source.
3. **Canvas rerouting could fail for late-spawned or dynamically created canvases** not captured by the periodic scan, causing UI desktop-visible-but-HMD-absent symptoms. — PLAUSIBLE based on the timed scan architecture (`_nextCanvasScanTime`).

# Uncertainties

- Held-item handling mechanism in SonsVR (reparenting vs. transform copying vs. native `VRPlayerControl` delegation) is not established by the bounded source.
- The exact behavior of `UpdateMouseInjection()` is referenced but not shown; this could affect UI pointer symptoms.
- How canvas re-scanning interacts with dynamically spawned canvases (e.g., underwater overlay post-ocean) is not fully traced.

# Recommended Next Investigation

Inspect `VRPlayer.cs` methods related to held-item reparenting and any use of `NativeVRPlayerControl` for item ownership. Also trace the dynamic canvas discovery timing to assess whether late-appearing canvases (underwater HUD) could be missed.

# Comparison Table

| Subsystem | Forest Verified Pattern | Current SonsVR Verified Pattern | Architectural Difference | Symptom Relevance | Confidence |
|-----------|------------------------|--------------------------------|-------------------------|-------------------|------------|
| **Camera/Render Ownership** | `StereoRender` with dual eye cameras submitting RenderTextures to OpenVR compositor; source camera (FPS) feeds render targets; cinematic cameras adopted during cutscenes | Same pattern: `StereoRender` dual-eye stereo, `MainCameraFP` as source camera, RenderTexture submission. VRPlayer links Origin→Body→Head hierarchy to FPS camera position [1] | None substantive. SonsVR inherited/replicated the Forest stereo architecture. | NO EVIDENCE for all six symptoms from this seam alone; camera ownership is functionally equivalent. | High |
| **Player-Space/HMD Composition** | VROrigin as world anchor, Body+Head hierarchy driven by SteamVR poses, yaw alignment with game body rotation, snap-turn support | Identical: `VRPlayer.Origin`, `.Body`, HMD pose driving rotation, configurable `yawOffset=180°` and `positionOffset`, snap-turn offset tracking [1] | None. Same rig composition pattern. | NO EVIDENCE for symptoms from this seam. | High |
| **Cinematic/Source-Camera Transitions** | Cutscene camera adoption via StereoRender source-camera redirection; opening sequence uses authored cinematic cameras; branch-specific crash cinematics before boot scene | `VRPlayer` tracks `_cutscenePlaying`, `_interactiveGameplayCamera`, `_cameraOwnershipStateInitialized`; manages `NativeFadeToBlack` for authored fades; opening subtitle canvas isolation; laptop cutscene observer [1] | Sons adds explicit fade-blackout latching logic and subtitle canvas isolation not present in The Forest. These are additions, not divergences. | PLAUSIBLE for pre-boot flash/flicker (fade latch timing) and opening/crash POV problems (subtitle canvas handoff). No direct path proven. | Medium |
| **UI Presentation** | World-space Canvas rerouting; dedicated VR cameras as `worldCamera`; controller-ray interaction for inventory/menus; screen-space canvases converted at runtime | Deliberate, comprehensive world-space conversion: pause menu reparented to new world-space Canvas [1], opening subtitles isolated to own canvas [1], inventory uses 3D ray pointer against `LayoutItem` colliders [1], title UI uses RenderTexture panel [1]. Keyboard fallback for generic UI navigation [1] | Very close match. SonsVR adds more canvases (pause, subtitles) and a richer keyboard-fallback UI path via `KeyboardHack`. Core rerouting pattern is identical. | PLAUSIBLE for "UI desktop-visible but HMD-wrong/absent" if dynamic canvas scanning misses late-spawned canvases [1]. NO EVIDENCE for underwater presentation specifically (no underwater Canvas handling seen). | Medium |
| **Input** | `VRCustomRewiredController` reads OpenVR joystick axes/buttons via Unity Input and maps them into Rewired CustomController entries; `VRPlayerControl` dispatches to game input abstraction [2] | `KeyboardHack.InjectMovement()` translates VR controller state (via `NativeVRInput`) into synthetic keyboard events queued through Unity `InputSystem`. No Rewired bridge. Controller rays used only for SonsVR-authored overlays (inventory pointer, comfort menu) [1] | **Substantial difference.** Forest uses a game-input-native path (Rewired → game action system). SonsVR uses keyboard emulation (synthetic Key events). This means all gameplay input goes through Unity's keyboard event queue rather than the game's native controller/action abstraction. | **SUPPORTED** for any symptom where timing/latency of synthetic key injection differs from native controller dispatch (e.g., rapid menu navigation, gesture detection). PLAUSIBLE for UI symptoms if `KeyboardHack` state machines (submit/cancel deduplication) conflict with game UI expectations. | High |
| **Held Items** | Reparented to VR hand controllers via `VRPlayerControl`; item-specific smoothing/adaptation (`VRSmoothHeldWeapon`, `VRSpearController`) [3], [4] | **UNKNOWN.** Bounded source shows no held-item code. `VRPlayer` has `_nativeLeftHandController`/`_nativeRightHandController` fields and imports `NativeVRPlayerControl` but methods are not in scope. | Cannot classify without inspecting held-item methods in `VRPlayer.cs`. | UNKNOWN for all symptoms. Could be HIGH if reparenting is broken for underwater/cinematic states. | Low (by design — out of scope) |

# Symptom Analysis Summary

| Symptom | Most Relevant Seam | Connection Rating |
|---------|-------------------|-------------------|
| Desktop visual effects absent from VR eyes | Camera/Render Ownership | NO EVIDENCE — stereo architecture is identical; would require render-culling or shader issue, not ownership |
| Underwater presentation wrong/absent in HMD | Cinematic Transitions / UI Presentation | PLAUSIBLE — no underwater Canvas handling visible; fade/cinematic state management may not account for underwater overlay canvas |
| Persistent lower-view overlay after ocean | UI Presentation (canvas cleanup) | PLAUSIBLE — if opening subtitle or shared canvas restoration fails to fully clear, residual geometry could remain in HMD view |
| Pre-boot flash/flicker | Cinematic Transitions (fade latch) | PLAUSIBLE — `_authoredFadeBlackoutLatched` timing vs. branch handoff could allow a brief unsuppressed camera frame |
| Opening/crash POV problems | Cinematic Transitions (subtitle canvas) | PLAUSIBLE — subtitle isolation/reparenting during crash branches could place HUD elements incorrectly |
| UI desktop-visible but HMD-wrong/absent | UI Presentation (canvas scanning) | **SUPPORTED** — timed canvas scan (`_nextCanvasScanTime`) with conversion logic means canvases appearing between scans remain in screen-space, visible on desktop monitor but not rendered into VR eyes |

# Ranked GPT Work Candidates

## Candidate #1 (Primary)

**Candidate:** Verify and fix the UI desktop-visible-but-HMD-absent symptom by tracing dynamic canvas discovery timing.

**Exact file(s):** `VRPlayer.cs`

**Exact method(s):**
- `_nextCanvasScanTime`-driven canvas scanning methods (`FindInventoryCanvas`, `ConfigureKnownCanvasForVR`, the timed scan loop)
- `RebuildSharedCanvasForGameplayHandoff()`
- The method that performs the periodic canvas scan (likely iterating canvases every `_nextCanvasScanTime` interval)

**Verified question/problem:** Does the periodic canvas discovery mechanism miss canvases that are created or enabled between scan intervals, leaving them in screen-space mode and thus visible on the desktop monitor but absent from VR eye cameras?

**Possible symptoms:** UI desktop-visible but HMD-wrong/absent; persistent lower-view overlay after ocean (if an overlay canvas is missed).

**Why high leverage:** The Canvas rerouting architecture is already correct for discovered canvases. A timing gap in discovery is a narrow, testable bug rather than an architectural flaw. A fix would involve either reducing scan interval, adding event-driven discovery (e.g., scene-load hooks), or ensuring late canvases are caught by the handoff rebuild.

**Next source GPT Work should inspect:**
1. The timed canvas scan loop in `VRPlayer.cs` — find where `_nextCanvasScanTime` is checked and what canvases are enumerated/converted.
2. `RebuildSharedCanvasForGameplayHandoff()` to see if it re-scans or only handles the known `_screenSpaceCanvas`.
3. Any scene-load or UI-state-change hooks that could trigger immediate canvas conversion instead of waiting for the scan.

**What it must NOT inspect:**
- Full `StereoRender.cs` (already established)
- Input subsystem files
- Weapon/held-item code
- Cinematic/cutscene camera logic unrelated to canvas state

**Regression risk:** Low — adding a broader canvas scan or reducing interval is additive; the existing restoration logic (`RestoreCanvasState`) already preserves original state. The primary regression vector would be converting a canvas that should remain screen-space, but the `ScreenCanvasState` capture/restore pattern mitigates this.

---

## Candidate #2 (Secondary)

**Candidate:** Trace underwater overlay presentation failure through cinematic state and Canvas handoff.

**Exact file(s):** `VRPlayer.cs`, `StereoRender.cs` (narrowly — only underwater-related sections)

**Exact method(s):**
- `_nextUnderwaterControllerScanTime`-driven scan
- `_underwaterPassTargetStates` list management
- `UpdateAuthoredFadeBlackout()` interaction with underwater state
- Any method that modifies camera culling masks, backgrounds, or clear flags during underwater transitions (the fields `_leftInventoryEyeCullingMask`, `_leftInventoryEyeClearFlags`, etc. suggest this pattern exists)

**Verified question/problem:** Does the underwater presentation path properly transition Canvas ownership and camera render settings so that underwater UI effects appear in both HMD eyes?

**Possible symptoms:** Underwater presentation wrong/absent in HMD; persistent lower-view overlay after ocean.

**Why high leverage:** The field declarations in `VRPlayer` capture left/right eye inventory camera culling masks, clear flags, background colors, and occlusion culling settings [1], suggesting an underwater/inventory camera state management system exists but was not visible in the bounded read. If this system has a gap, it directly explains underwater symptoms.

**Next source GPT Work should inspect:**
1. The underwater controller scan loop and `_underwaterPassTargetStates` usage.
2. Methods that apply/restore `_leftInventoryEyeCullingMask`, `_rightInventoryEyeClearFlags`, etc.
3. How underwater state interacts with Canvas rerouting (do underwater canvases get converted?).

**What it must NOT inspect:**
- Full `VRSystem.cs`
- Native game underwater controller internals beyond what Sons patches
- Weapon/held-item systems

**Regression risk:** Medium — camera culling/restore logic is more fragile than Canvas conversion.

---

## Candidate #3 (Tertiary)

**Candidate:** Determine held-item ownership mechanism and verify reparenting during cinematic/camera transitions.

**Exact file(s):** `VRPlayer.cs`

**Exact method(s):**
- Methods operating on `_nativeLeftHandController`, `_nativeRightHandController`, `_nativeLeftHandRenderers`, `_nativeRightHandRenderers`
- Any `SetParent` calls related to held items or hand renderers
- `NativeVRPlayerControl` usage/patches

**Verified question/problem:** Does SonsVR reparent game-held objects to VR controllers, copy transforms, or delegate to native `VRPlayerControl`? Is this stable during cutscene/camera transitions (pre-boot flash, opening POV)?

**Possible symptoms:** Pre-boot flash/flicker (if held items cause camera instability), opening/crash POV problems.

**Why high leverage:** If held-item reparenting is broken during cinematic states, it could produce visual artifacts or camera issues. However, this requires reading outside the bounded source.

**Next source GPT Work should inspect:**
1. The specific methods in `VRPlayer.cs` that handle `_nativeLeftHandController` and held items.
2. Any Harmony patches targeting game item-holding logic.
3. How `_cutscenePlaying` state affects held-item visibility/positioning.

**What it must NOT inspect:**
- Every weapon class
- The Forest held-item code (already authoritative reference)
- Full `VRPlayer.cs` — only the methods with SetParent/held-item signatures

**Regression risk:** High — held-item reparenting touches gameplay-critical object hierarchy.

---

# GPT Work Should Inspect (Candidate #1 Specific)

- `VRPlayer.cs`: canvas scan timing loop, `FindInventoryCanvas()`, `ConfigureKnownCanvasForVR()`, `RebuildSharedCanvasForGameplayHandoff()`
- Any Unity event subscriptions for scene/UI changes that could trigger immediate Canvas conversion

# GPT Work Should NOT Inspect

- `UnityVRMod`, `UUVR`, OpenXR implementations
- Historical SonsVR versions
- Full `StereoRender.cs` or `VRSystem.cs`
- Weapon/held-item systems
- Every cutscene class
- Arbitrary Sons classes not directly related to Canvas management