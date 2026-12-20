I'll read the three specified files from the SonsVR Current Mod Source KB.
I need to find the actual files. The KB shows them inside the `sons` directory based on earlier listing. Let me look more carefully at the structure and find the right paths.
Let me continue reading the three required files more carefully to extract the specific details needed.
# Research Packet: SonsVR Core Camera Pass (Verified Source Inspection)

**Sources Examined:** `SonsVR Current Mod Source` KB – specifically the full source text of `VRPlayer.cs`, `StereoRender.cs`, and `VRSystem.cs` [1], plus supporting context from `VRCameraControl.cs` [2] and `vr-interesting-classes.txt` [3].

---

## CAMERA / RENDER

### Render Pipeline Trace (VERIFIED)

1. **Authored Sons camera**: Selected by `VRSystem.FindActiveGameplayScene()` in `LateUpdate()`, polled every 3 frames, prioritizes `MainCameraFP`, falls back to any enabled camera not excluded by name/layer [4]. Result stored as `UsedCamera` on both `VRSystem` and forwarded to `VRPlayer.SetSceneAndCamera()` [5].

2. **SonsVR reference/base transform**: The authored camera's position sets `Origin.position` in `VRPlayer.LateUpdate()` (method `HandleUpdate`) [6]. During gameplay, a configurable `positionOffset` is applied; during cinematics, the exact authored position is used [6].

3. **HMD pose**: `StereoRender.LateUpdate()` calls `OpenVR.Compositor.WaitGetPoses()` to fetch device poses, extracts the HMD matrix from `renderPoseArray[(int)OpenVR.k_unTrackedDeviceIndex_Hmd]`, and applies rotation to `Head.localRotation` as `Quaternion.Euler(0f, yawOffset, 0f) * HmdTrackingRotation` [7]. Position is explicitly **not** consumed for the Head transform—only rotation [7].

4. **Left/right eye cameras**: `StereoRender.Setup()` creates two independent Unity `Camera` components: `LeftCam` and `RightCam`, placed on child GameObjects `VRLeftEye` and `VRRightEye` under `Head` with local x-offset of ±IPD/2 [8]. Both are standard Unity Cameras with `stereoTargetEye = StereoTargetEyeMask.None` (manual stereo handling) [8].

5. **Camera.Render**: Both eye cameras render each frame via Unity's normal camera rendering pipeline, directed to their respective `RenderTexture` targets: `LeftRT` and `RightRT` [9]. The authored desktop camera (`UsedCamera`) has its `targetTexture` explicitly nulled in `SetSceneAndCamera()` so it continues rendering to the screen normally [10].

6. **Render targets**: `StereoRender.LeftRT` and `StereoRender.RightRT` are allocated at SteamVR-recommended resolution with 2× anti-aliasing, format ARGB32, depth 24 [9]. Resolution is refreshed in `FixedUpdate()` when SteamVR reports changes [11].

7. **OpenVR compositor**: `StereoRender.StereoRenderPass.Execute()` submits left and right `RenderTexture` native texture pointers via `OpenVR.Compositor.Submit(EVREye.Eye_Left/Right)` with V-coordinates flipped (Unity top-left origin → OpenVR bottom-left) [12].

### Ownership Matrix (VERIFIED)

| Attribute | Owner |
|---|---|
| **Position** | Authored camera position copied to `Origin.position` each frame [6]. HMD position is stored in `HmdTrackingPosition` but never written to any transform. |
| **Rotation** | During gameplay: the authored camera's rotation is *overwritten* by `StereoRender.Head.rotation` [13]. During cinematics/opening: `Body.rotation` tracks source-camera rotation delta relative to HMD local rotation; the desktop camera retains its authored rotation [6]. |
| **Projection/FOV** | Eye cameras receive OpenVR per-eye non-linear projection matrices via `StereoRender.UpdateProjectionMatrix()` each `LateUpdate()` [14]. Initial FOV is hardcoded 109.363° but overridden by SteamVR matrix every frame [8, 14]. |
| **Authored-camera state copied?** | HDRP camera data (`HDAdditionalCameraData`) is copied from the source camera to both VR eyes via `StereoRender.SyncHdrpCameraData()` on camera change [15]. Culling mask is synchronized. Clear flags and background color are mirrored for inventory mode [16]. Position/rotation values are **not** directly copied to eye cameras; instead, the rig hierarchy places the eyes under the HMD-rotated Head at the authored position. |
| **Authored camera remains active/rendering?** | VERIFIED: Yes. The authored camera (`UsedCamera`) is never disabled or destroyed. Its `targetTexture` is nulled [10], and during gameplay its rotation is overwritten by the VR head pose [13]. It continues rendering to the desktop screen. |
| **VR eyes are independent Unity Cameras?** | VERIFIED: Yes. Two separate `Camera` components, each with independent `targetTexture`, `cullingMask`, `clearFlags`, projection matrices, and render pipelines [8, 9]. |

---

## PLAYER SPACE

### What transform is the VR root/reference? (VERIFIED)
`Origin` – a `Transform` created as GameObject `[VROrigin]`, marked `DontDestroyOnLoad` [17]. Hierarchy: `[VROrigin] → Body (StereoRender host) → Head (VRHead) → VRLeftEye/VRRightEye`.

### What transform receives HMD pose? (VERIFIED)
`Head.localRotation` receives HMD rotation each frame in `StereoRender.LateUpdate()` [7]. No transform receives HMD position.

### Is consumed HMD pose local or world? (VERIFIED)
The raw OpenVR tracking matrix (`mDeviceToAbsoluteTracking`) is absolute/world-space, but it is written directly to `Head.localRotation` after a yaw offset rotation is multiplied in [7]. Because `Head.localPosition = Vector3.zero` and its parent chain rotation is determined by VRPlayer logic (not HMD), the effective consumption of HMD pose is **absolute orientation applied as local rotation** on Head.

### How is authored camera/player transform combined with HMD pose? (VERIFIED)
During gameplay: `Origin.position` = authored camera position + offset; `StereoRender.Head.rotation` overwrites the authored camera's rotation [13]; `LocalPlayer.transform.rotation` is Slerp'd toward horizontal HMD forward direction [18]. During cinematics: `Origin.position` = exact authored camera position; `Body.rotation` is updated by source-camera rotation delta relative to `Head.localRotation`, preserving relative HMD orientation while tracking authored gross movement [6].

### Is authored position or rotation overwritten? (VERIFIED)
- **Position**: Not overwritten. Authored position is copied each frame but not modified in-place by the VR system during cinematics. During gameplay, a comfort offset is added.
- **Rotation**: During interactive gameplay (`IsInteractiveGameplayCamera()`), the authored camera's rotation is overwritten: `UsedCamera.transform.rotation = StereoRender.Head.rotation` [13]. During cinematics, authored rotation is preserved on the desktop camera; VR orientation is managed separately through Body-relative deltas.

### Is there recenter/reference-space logic? (VERIFIED)
Yes. The authored cinematic reference rotation is reset at shot boundaries via `QueueAuthoredReferenceResetAfterRenderedFrame()` / `NotifyRenderedFrameForAuthoredReferenceReset()` / `ResetAuthoredCinematicReferenceAtVisibleHandoff()`. These methods defer `_sourceCameraRotationInitialized = false` until after one rendered frame of the new camera, preventing visible HMD reference jumps during transitions [19]. During gameplay, `AlignBodyToInteractiveGameplayCamera()` levels the Body to player/ground forward direction on handoff [20]. There is no explicit "recenter button" transform move; recentering is achieved by resetting the relative rotation initialization flag, causing the next frame to lock Body rotation to the new source camera orientation.

### Which transform moves? (VERIFIED)
`Origin.position` moves with authored camera position [6]. `Body.rotation` adjusts for cinematic source-camera deltas and gameplay leveling. `StereoRender.transform.Rotate()` is used for snap/turn modes [21]. The game `LocalPlayer.Rigidbody.position` moves via native VRPlayerControl logic (outside these three files, referenced from `VRPlayerControl.cs`) [2].

---

## CINEMATIC / SOURCE CAMERA

### How is the authored source camera selected? (VERIFIED)
`VRSystem.FindActiveGameplayScene()` scans all active/ enabled `Camera` components in loaded scenes every 3 frames via `LateUpdate()` polling. Priority order: UnityExplorer Freecam > InventoryCamera (tracked separately) > MainCameraFP > best scoring WorldCamera by component presence [4]. Excludes VR eyes, minimap, reflection, probe, preview, texture-rendering cameras [4].

### Is one camera cached? (VERIFIED)
Yes. `VRSystem.UsedCamera` caches the current selection and is only updated on scene or camera change [4]. Forwarded to `VRPlayer.SetSceneAndCamera()` which also caches as `UsedCamera` field [10].

### What occurs when the game changes cameras? (VERIFIED)
On detected change, `VRSystem` calls `VRPlayer.SetSceneAndCamera(sceneAndCam)` [5]. This method: syncs HDRP data to VR eyes [15], nulls targetTexture on the old camera [10], finds `LocalPlayer` from camera hierarchy [22], updates camera ownership state flags [23], queues authored reference reset if transitioning between cinematic cameras [19], and calls `AlignBodyToInteractiveGameplayCamera()` if entering gameplay [20]. A loading blackout remains active until the scene content is verified ready by a pixel probe on the left eye texture [12].

### Are source position, rotation, and FOV copied? (VERIFIED)
- **Position**: Copied to `Origin.position` every frame [6].
- **Rotation**: Not directly copied for cinematics; tracked as relative delta. For gameplay, overwritten by HMD head pose [13].
- **FOV**: Source camera FOV is not copied to eye cameras. Eye cameras use SteamVR non-linear projection matrices each frame, effectively ignoring the source FOV [14].

### Is HMD pose still composed during authored cinematics? (VERIFIED)
Yes. `StereoRender.LateUpdate()` unconditionally applies HMD rotation to `Head.localRotation` regardless of camera mode [7]. The difference is in how the VR rig's gross orientation responds: during cinematics, `Body.rotation` tracks source-camera orientation delta relative to Head [6], while during gameplay the Body is leveled and the desktop camera follows HMD.

### Can VR eyes render from a different state than the desktop authored camera? (VERIFIED)
Yes. During gameplay, the desktop camera's rotation is overwritten to match `StereoRender.Head.rotation` [13], but the VR eye cameras sit under the HMD-rotated Head with IPD offsets and OpenVR projection matrices—these are physically different viewpoints. Additionally, VR eyes receive HDRP data mirroring [15] but use entirely independent render textures, clip planes (0.015–24000) [8], and OpenVR-driven projections [14]. During blackout/loading, VR eyes submit a solid black texture while the desktop camera may show different content [12].

---

## CORE ARCHITECTURE PACKET

**Camera/render:** Custom dual-camera stereo pipeline. Authored desktop camera remains active and renders to screen. Two independent VR eye Cameras render to dedicated RenderTextures submitted to OpenVR Compositor via `StereoRenderPass.Execute()`. HDRP volume data is mirrored from source to eyes. Projection matrices come exclusively from OpenVR per-eye calls, not the authored FOV. [7-15]

**Player-space/HMD:** Rig hierarchy: `[VROrigin] → Body → Head (VRHead) → VRLeftEye/VRRightEye`. `Origin` receives authored camera position. `Head.localRotation` receives HMD absolute rotation (with yaw offset). HMD position is stored but never applied to transforms. During gameplay, desktop camera rotation is overwritten by Head pose; during cinematics, Body tracks source-camera orientation delta relative to HMD. [6,7,13,17-21]

**Camera transitions:** `VRSystem` polls every 3 frames in LateUpdate for scene/camera changes via `FindActiveGameplayScene()`. Transitions trigger `SetSceneAndCamera()` which syncs HDRP data, caches the camera, finds LocalPlayer hierarchy, and queues a deferred authored reference reset to avoid HMD orientation jumps. Loading blackout with pixel-probe readiness verification persists until rendered content is verified. [4-6,10-12,19,23]

**Most important verified ownership/bypass point:** `StereoRender.LateUpdate()` applies HMD rotation unconditionally to `Head.localRotation` every frame regardless of cinematic/gameplay state. Position is always driven by authored camera. The critical bifurcation is in `VRPlayer.HandleUpdate()`: during interactive gameplay, the desktop camera's rotation is overwritten by VR head pose (`UsedCamera.transform.rotation = StereoRender.Head.rotation`); during cinematics it is not, and Body tracks relative deltas instead. [6,7,13]

**Most important unresolved question:** The exact behavior of `VRSystem.FindActiveGameplayScene()`'s WorldCamera scoring mechanism and how cameras without standard names are ranked is not fully visible in the inspected three files (the source text for the scoring loop truncates). Additionally, whether `UsedCamera` itself ever calls `Render()` explicitly or relies on Unity's automatic camera rendering pass sequence during the modded frame cycle was not definitively shown in these three files alone. [4]