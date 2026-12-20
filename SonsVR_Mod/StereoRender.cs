using MelonLoader;
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.XR;
using Valve.VR;
using static SonsVRMod.SonsVRMod;
using Il2CppEndnight.Utilities;
using Mathf = UnityEngine.Mathf;

namespace SonsVRMod
{
    /// <summary>
    /// Manages stereo rendering for VR by creating left/right eye cameras,
    /// rendering to separate RenderTextures, and submitting frames to OpenVR Compositor.
    /// This class replaces Unity's built-in VR pipeline with a custom one compatible with modded scenes.
    /// </summary>
    internal class StereoRender : MonoBehaviour
    {
        public StereoRender(IntPtr value) : base(value) { }

        /// <summary>
        /// Singleton instance for global access.
        /// </summary>
        public static StereoRender Instance;

        /// <summary>
        /// Transform representing the HMD (Head-Mounted Display).
        /// This follows the real-world HMD orientation.
        /// </summary>
        public Transform Head;

        /// <summary>
        /// Reference to the original game camera (usually FPS view).
        /// Not directly used in rendering but may be needed for position synchronization.
        /// </summary>
        public Camera HeadCam;

        /// <summary>
        /// Dedicated cameras for left and right eyes.
        /// These render the scene from slightly offset viewpoints to create stereoscopy.
        /// </summary>
        public Camera LeftCam, RightCam;

        /// <summary>
        /// Latest valid HMD pose in OpenVR tracking space. The rig currently
        /// applies HMD rotation but intentionally leaves Head at the game
        /// camera's position, so controller poses must be made relative to
        /// this raw HMD pose before they are placed in the game world.
        /// </summary>
        public Vector3 HmdTrackingPosition { get; private set; }
        public Quaternion HmdTrackingRotation { get; private set; } = Quaternion.identity;
        public bool HasValidHmdTrackingPose { get; private set; }

        /// <summary>
        /// Render targets for left and right eyes.
        /// Submitted to OpenVR compositor for final display in the headset.
        /// </summary>
        public RenderTexture LeftRT, RightRT;

        /// <summary>
        /// Interpupillary distance (IPD) in meters. Default ~64mm.
        /// Controls the horizontal separation between left and right eye views.
        /// </summary>
        public float separation = 0.064f;

        /// <summary>
        /// Near clipping plane distance (in meters).
        /// </summary>
        private float clipStart = 0.015f;

        /// <summary>
        /// Far clipping plane distance (in meters).
        /// </summary>
        private float clipEnd = 24000f;

        /// <summary>
        /// Culling mask used by the original game camera.
        /// Applied to both eye cameras to ensure consistent visibility of game objects.
        /// </summary>
        public static int defaultCullingMask = -1; // -1 = everything

        private bool _loadingBlackoutActive;
        private bool _loadingBlackoutReleasePending;
        public bool IsLoadingBlackoutActive => _loadingBlackoutActive;
        private bool _authoredFadeBlackoutActive;
        private RenderTexture _loadingBlackTexture;
        private RenderTexture _loadingProbeRenderTexture;
        private Texture2D _loadingProbeTexture;
        private int _loadingReadyFrameCount;
        private int _loadingProbeLogCountdown;
        private int _loadingProbeFrameCountdown;
        private bool _loadingProbeSampleValid;
        private bool _loadingProbeSceneReady;
        private int _loadingProbeMeanLuminance;
        private float _loadingProbeDarkPixelRatio;
        private const int LoadingProbeSize = 16;
        private const int LoadingReadyFramesRequired = 2;

        /// <summary>
        /// Current render resolution (width/height) based on SteamVR’s recommended eye texture size.
        /// </summary>
        private int currentWidth, currentHeight;

        /// <summary>
        /// Custom render pass that submits left/right textures to the OpenVR compositor.
        /// </summary>
        public StereoRenderPass stereoRenderPass;

        // Pose arrays for OpenVR: one for rendering, one for game logic (unused here but required by API)
        private readonly TrackedDevicePose_t[] renderPoseArray = new TrackedDevicePose_t[OpenVR.k_unMaxTrackedDeviceCount];
        private readonly TrackedDevicePose_t[] gamePoseArray = new TrackedDevicePose_t[OpenVR.k_unMaxTrackedDeviceCount];

        /// <summary>
        /// Unity callback called when the script instance is being loaded.
        /// Initializes the stereo rendering pipeline.
        /// </summary>
        public void Awake()
        {
            Instance = this;
            Setup();
        }

        /// <summary>
        /// Creates the HMD rig (Head + LeftEye/RightEye), configures cameras,
        /// sets up render textures, and initializes the stereo render pass.
        /// </summary>
        public void Setup()
        {
            MelonLogger.Msg($"[StereoRender] ### SETTING UP STEREO RENDERING PIPELINE ###");

            // Create or find the HMD transform
            Head = transform.Find("VRHead");
            if (!Head)
            {
                Head = new GameObject("VRHead").transform;
            }
            Head.SetParent(transform, false);
            Head.localPosition = Vector3.zero;
            Head.localRotation = Quaternion.identity;

            // Mark this object as tracked by SteamVR (HMD)
            Head.gameObject.GetOrAddComponent<SteamVR_TrackedObject>().index = SteamVR_TrackedObject.EIndex.Hmd;

            // --- LEFT EYE ---
            var leftEye = Head.Find("VRLeftEye");
            if (!leftEye)
            {
                leftEye = new GameObject("VRLeftEye").transform;
            }
            leftEye.SetParent(Head, false);
            leftEye.localPosition = new Vector3(-separation * 0.5f, 0, 0); // Offset left
            leftEye.localRotation = Quaternion.identity;

            LeftCam = leftEye.gameObject.GetOrAddComponent<Camera>();
            LeftCam.cullingMask = defaultCullingMask;
            LeftCam.stereoTargetEye = StereoTargetEyeMask.None; // We handle stereo manually
            LeftCam.clearFlags = CameraClearFlags.Skybox;
            LeftCam.nearClipPlane = clipStart;
            LeftCam.farClipPlane = clipEnd;
            LeftCam.fieldOfView = 109.363f; // Matches typical headset FoV
            LeftCam.depth = 0;
            LeftCam.enabled = true;

            // --- RIGHT EYE ---
            var rightEye = Head.Find("VRRightEye");
            if (!rightEye)
            {
                rightEye = new GameObject("VRRightEye").transform;
            }
            rightEye.SetParent(Head, false);
            rightEye.localPosition = new Vector3(separation * 0.5f, 0, 0); // Offset right
            rightEye.localRotation = Quaternion.identity;

            RightCam = rightEye.gameObject.GetOrAddComponent<Camera>();
            RightCam.cullingMask = defaultCullingMask;
            RightCam.stereoTargetEye = StereoTargetEyeMask.None;
            RightCam.clearFlags = CameraClearFlags.Skybox;
            RightCam.nearClipPlane = clipStart;
            RightCam.farClipPlane = clipEnd;
            RightCam.fieldOfView = 109.363f;
            RightCam.depth = 0;
            RightCam.enabled = true;

            // Apply projection matrices from SteamVR (non-linear, per-eye)
            UpdateProjectionMatrix();

            // Allocate render textures at recommended resolution
            UpdateResolution();
            EnsureLoadingTextures();

            // Initialize the OpenVR submission pass
            stereoRenderPass = new StereoRenderPass(this);
        }

        /// <summary>
        /// Dynamically updates the culling mask of both eye cameras.
        /// Useful for temporarily hiding UI, weapons, or other layers in VR.
        /// </summary>
        /// <param name="mask">New culling mask (bitwise layer mask).</param>
        public void SetCameraMask(int mask)
        {
            LeftCam.cullingMask = mask;
            RightCam.cullingMask = mask;
        }

        /// <summary>
        /// Mirrors HDRP camera policy from the authored desktop camera onto
        /// both manually rendered VR eyes. HDRP volumes and custom post
        /// processes are evaluated from HDAdditionalCameraData rather than the
        /// plain Camera component, so omitting this data drops effects such as
        /// the opening fade-to-black and ocean underwater presentation.
        /// </summary>
        public void SyncHdrpCameraData(Camera sourceCamera)
        {
            if (sourceCamera == null || LeftCam == null || RightCam == null)
                return;

            HDAdditionalCameraData sourceData =
                sourceCamera.GetComponent<HDAdditionalCameraData>();
            if (sourceData == null)
                return;

            HDAdditionalCameraData leftData =
                LeftCam.gameObject.GetOrAddComponent<HDAdditionalCameraData>();
            HDAdditionalCameraData rightData =
                RightCam.gameObject.GetOrAddComponent<HDAdditionalCameraData>();

            sourceData.CopyTo(leftData);
            sourceData.CopyTo(rightData);
            leftData.enabled = sourceData.enabled;
            rightData.enabled = sourceData.enabled;

            MelonLogger.Msg(
                $"[StereoRender] Mirrored HDRP camera data from " +
                $"'{sourceCamera.name}' to both VR eyes.");
        }

        /// <summary>
        /// Submits an explicit black frame while the game is between valid
        /// camera-owning scenes. This prevents the eye cameras from exposing
        /// unfinished world geometry while the desktop loading overlay is up.
        /// </summary>
        public void SetLoadingBlackout(bool active)
        {
            if (LeftRT == null || RightRT == null)
                return;

            if (active)
            {
                _loadingBlackoutReleasePending = false;
                _loadingReadyFrameCount = 0;
                if (_loadingBlackoutActive)
                    return;

                _loadingProbeSampleValid = false;
                _loadingProbeFrameCountdown = 0;
                EnsureLoadingTextures();
                _loadingBlackoutActive = true;
                MelonLogger.Msg("[StereoRender] VR loading blackout enabled.");
            }
            else
            {
                if (!_loadingBlackoutActive)
                    return;

                _loadingBlackoutReleasePending = false;
                _loadingReadyFrameCount = 0;
                _loadingBlackoutActive = false;
                MelonLogger.Msg("[StereoRender] VR loading blackout disabled.");
            }
        }

        public void SetAuthoredFadeBlackout(bool active)
        {
            if (_authoredFadeBlackoutActive == active)
                return;

            EnsureLoadingTextures();
            _authoredFadeBlackoutActive = active;
        }

        /// <summary>
        /// Begins probing the hidden eye texture while the compositor continues
        /// receiving a separate black texture. Release occurs only after the
        /// eye image contains real scene contrast rather than the uniform
        /// loading output.
        /// </summary>
        public void ReleaseLoadingBlackoutAfterNextRenderedFrame()
        {
            if (!_loadingBlackoutActive ||
                _loadingBlackoutReleasePending)
            {
                return;
            }

            _loadingBlackoutReleasePending = true;
            _loadingReadyFrameCount = 0;
            _loadingProbeLogCountdown = 0;
            _loadingProbeSampleValid = false;
            _loadingProbeFrameCountdown = 0;
            MelonLogger.Msg(
                "[StereoRender] VR loading blackout content probe armed after camera adoption.");
        }

        private void EnsureLoadingTextures()
        {
            if (_loadingBlackTexture == null)
            {
                _loadingBlackTexture = new RenderTexture(4, 4, 0, RenderTextureFormat.ARGB32);
                _loadingBlackTexture.Create();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = _loadingBlackTexture;
                GL.Clear(true, true, Color.black);
                RenderTexture.active = previous;
            }

            if (_loadingProbeRenderTexture == null)
            {
                _loadingProbeRenderTexture = new RenderTexture(
                    LoadingProbeSize,
                    LoadingProbeSize,
                    0,
                    RenderTextureFormat.ARGB32);
                _loadingProbeRenderTexture.filterMode = FilterMode.Bilinear;
                _loadingProbeRenderTexture.Create();
            }

            if (_loadingProbeTexture == null)
            {
                _loadingProbeTexture = new Texture2D(
                    LoadingProbeSize,
                    LoadingProbeSize,
                    TextureFormat.RGBA32,
                    false);
            }
        }

        private void UpdateLoadingEyeProbe()
        {
            if (_loadingProbeFrameCountdown-- > 0)
                return;

            _loadingProbeFrameCountdown = 2;
            EnsureLoadingTextures();
            if (LeftRT == null || _loadingProbeRenderTexture == null || _loadingProbeTexture == null)
                return;

            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(LeftRT, _loadingProbeRenderTexture);
            RenderTexture.active = _loadingProbeRenderTexture;
            _loadingProbeTexture.ReadPixels(
                new Rect(0, 0, LoadingProbeSize, LoadingProbeSize),
                0,
                0,
                false);
            _loadingProbeTexture.Apply(false, false);
            RenderTexture.active = previous;

            var pixels = _loadingProbeTexture.GetPixels32();
            int minLuminance = 255;
            int maxLuminance = 0;
            int totalLuminance = 0;
            int darkPixelCount = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                int luminance =
                    (pixel.r * 54 + pixel.g * 183 + pixel.b * 19) >> 8;
                minLuminance = Mathf.Min(minLuminance, luminance);
                maxLuminance = Mathf.Max(maxLuminance, luminance);
                totalLuminance += luminance;
                if (luminance <= 64)
                    darkPixelCount++;
            }

            int luminanceRange = maxLuminance - minLuminance;
            _loadingProbeMeanLuminance = pixels.Length > 0
                ? totalLuminance / pixels.Length
                : 0;
            _loadingProbeDarkPixelRatio = pixels.Length > 0
                ? (float)darkPixelCount / pixels.Length
                : 1f;
            _loadingProbeSceneReady =
                luminanceRange >= 48 && minLuminance <= 112;
            _loadingProbeSampleValid = true;
            if (_loadingProbeLogCountdown-- <= 0)
            {
                _loadingProbeLogCountdown = 30;
                MelonLogger.Msg(
                    $"[StereoRender] Loading eye probe min={minLuminance}, " +
                    $"max={maxLuminance}, mean={_loadingProbeMeanLuminance}, " +
                    $"range={luminanceRange}, dark={_loadingProbeDarkPixelRatio:F2}, " +
                    $"ready={_loadingProbeSceneReady}.");
            }
        }

        /// <summary>
        /// Fetches per-eye projection matrices directly from OpenVR.
        /// Ensures correct lens distortion and field-of-view matching the physical headset.
        /// </summary>
        public void UpdateProjectionMatrix()
        {
            var leftProj = OpenVR.System.GetProjectionMatrix(EVREye.Eye_Left, clipStart, clipEnd);
            var rightProj = OpenVR.System.GetProjectionMatrix(EVREye.Eye_Right, clipStart, clipEnd);

            LeftCam.projectionMatrix = leftProj.ConvertToMatrix4x4();
            RightCam.projectionMatrix = rightProj.ConvertToMatrix4x4();
        }

        /// <summary>
        /// Recreates left/right RenderTextures at the current recommended SteamVR resolution.
        /// Called at startup and when resolution changes (e.g., dynamic resolution scaling).
        /// </summary>
        public void UpdateResolution()
        {
            // Use SteamVR's recommended eye texture size, with fallbacks
            currentWidth = (SteamVR.instance.sceneWidth > 0) ? (int)SteamVR.instance.sceneWidth : 2208;
            currentHeight = (SteamVR.instance.sceneHeight > 0) ? (int)SteamVR.instance.sceneHeight : 2452;

            // Clean up old textures
            if (LeftRT != null) Destroy(LeftRT);
            if (RightRT != null) Destroy(RightRT);

            // Create new render textures
            LeftRT = new RenderTexture(currentWidth, currentHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 2
            };
            RightRT = new RenderTexture(currentWidth, currentHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 2
            };

            // Assign as render targets
            LeftCam.targetTexture = LeftRT;
            RightCam.targetTexture = RightRT;
        }

        /// <summary>
        /// Called when the component is destroyed.
        /// Cleans up the singleton reference.
        /// </summary>
        public void OnDestroy()
        {
            if (_loadingBlackTexture != null) Destroy(_loadingBlackTexture);
            if (_loadingProbeRenderTexture != null) Destroy(_loadingProbeRenderTexture);
            if (_loadingProbeTexture != null) Destroy(_loadingProbeTexture);
            Instance = null;
        }

        /// <summary>
        /// Checks every physics frame if the recommended render resolution has changed,
        /// and updates textures if needed (e.g., due to dynamic resolution or supersampling changes).
        /// </summary>
        public void FixedUpdate()
        {
            // Allow a small tolerance (-1 pixel) to avoid unnecessary updates
            if (currentWidth < (int)SteamVR.instance.sceneWidth - 1 ||
                currentHeight < (int)SteamVR.instance.sceneHeight - 1)
            {
                UpdateResolution();
            }
        }

        /// <summary>
        /// Updates the HMD orientation from OpenVR and refreshes projection matrices.
        /// Called after all Update() methods, ensuring camera pose is up-to-date before rendering.
        /// </summary>
        public void LateUpdate()
        {
            // Fetch latest device poses from OpenVR compositor
            OpenVR.Compositor.WaitGetPoses(renderPoseArray, gamePoseArray);

            // Apply HMD rotation to the Head transform
            var hmdPose = renderPoseArray[(int)OpenVR.k_unTrackedDeviceIndex_Hmd];
            if (hmdPose.bPoseIsValid)
            {
                HmdMatrix34_t hmdMatrix = hmdPose.mDeviceToAbsoluteTracking;
                HmdTrackingPosition = new Vector3(
                    hmdMatrix.m3,
                    hmdMatrix.m7,
                    -hmdMatrix.m11);
                HmdTrackingRotation = hmdMatrix.GetRotation();
                HasValidHmdTrackingPose = true;

                float yawOffset = VRPlayer.Instance != null
                    ? VRPlayer.Instance.EffectiveYawOffset
                    : 0f;
                Head.localRotation =
                    Quaternion.Euler(0f, yawOffset, 0f) * HmdTrackingRotation;

            }
            else
            {
                HasValidHmdTrackingPose = false;
            }

            // Refresh projection matrices (they can change with IPD or calibration)
            UpdateProjectionMatrix();
        }

        /// <summary>
        /// Custom render pass that submits left and right eye textures to the OpenVR compositor.
        /// This is the final step that makes the rendered frames visible in the VR headset.
        /// </summary>
        public class StereoRenderPass
        {
            private readonly StereoRender stereoRender;
            public bool isRendering;

            public StereoRenderPass(StereoRender stereoRender)
            {
                this.stereoRender = stereoRender;
            }

            /// <summary>
            /// Submits the left and right eye RenderTextures to OpenVR for display.
            /// Note: Texture UV bounds are flipped vertically (vMin=1, vMax=0) because
            /// Unity’s texture coordinate system is top-left origin, while OpenVR expects bottom-left.
            /// </summary>
            public void Execute()
            {
                if (!stereoRender.enabled)
                    return;

                stereoRender.EnsureLoadingTextures();
                if (stereoRender._loadingBlackoutActive)
                    stereoRender.UpdateLoadingEyeProbe();

                bool loadingPresentationVisible =
                    stereoRender._loadingBlackoutActive &&
                    VRPlayer.Instance != null &&
                    VRPlayer.Instance.IsTitleLoadingPresentationVisible;
                bool submitDedicatedBlack =
                    stereoRender._authoredFadeBlackoutActive ||
                    (stereoRender._loadingBlackoutActive &&
                     !loadingPresentationVisible);
                RenderTexture leftSource = submitDedicatedBlack
                    ? stereoRender._loadingBlackTexture
                    : stereoRender.LeftRT;
                RenderTexture rightSource = submitDedicatedBlack
                    ? stereoRender._loadingBlackTexture
                    : stereoRender.RightRT;

                // Preserve the existing mirrored Sons loading presentation.
                // Once that panel turns off, submit dedicated black without
                // changing the hidden eye cameras used by the readiness probe.
                var leftTex = new Texture_t
                {
                    handle = leftSource.GetNativeTexturePtr(),
                    eType = SteamVR.instance.textureType,
                    eColorSpace = EColorSpace.Auto
                };

                var rightTex = new Texture_t
                {
                    handle = rightSource.GetNativeTexturePtr(),
                    eType = SteamVR.instance.textureType,
                    eColorSpace = EColorSpace.Auto
                };

                // Flip V coordinates to match OpenVR's expected texture layout
                var textureBounds = new VRTextureBounds_t
                {
                    uMin = 0,
                    vMin = 1, // Top in Unity = bottom in OpenVR
                    uMax = 1,
                    vMax = 0  // Bottom in Unity = top in OpenVR
                };

                // Submit frames to compositor
                EVRCompositorError errorL = OpenVR.Compositor.Submit(EVREye.Eye_Left, ref leftTex, ref textureBounds, EVRSubmitFlags.Submit_Default);
                EVRCompositorError errorR = OpenVR.Compositor.Submit(EVREye.Eye_Right, ref rightTex, ref textureBounds, EVRSubmitFlags.Submit_Default);

                bool submittedBothEyes =
                    errorL == EVRCompositorError.None &&
                    errorR == EVRCompositorError.None;
                if (submittedBothEyes)
                {
                    VRPlayer.Instance?
                        .NotifyRenderedFrameForAuthoredReferenceReset();
                }
                if (submittedBothEyes && stereoRender._loadingBlackoutActive)
                {
                    if (!loadingPresentationVisible &&
                        stereoRender._loadingBlackoutReleasePending &&
                        stereoRender._loadingProbeSampleValid &&
                        stereoRender._loadingProbeSceneReady)
                    {
                        stereoRender._loadingReadyFrameCount++;
                    }
                    else
                    {
                        stereoRender._loadingReadyFrameCount = 0;
                    }

                    if (stereoRender._loadingReadyFrameCount >=
                        LoadingReadyFramesRequired)
                    {
                        // This Execute submitted black. The next Execute will
                        // submit the already-rendered, content-verified eye frame.
                        stereoRender._loadingBlackoutReleasePending = false;
                        stereoRender._loadingBlackoutActive = false;
                        VRPlayer.Instance?
                            .ResetAuthoredCinematicReferenceAtVisibleHandoff();
                        MelonLogger.Msg(
                            "[StereoRender] VR loading blackout disabled after verified scene content.");
                    }
                }

                // Optional: log errors during development
                // if (errorL != EVRCompositorError.None) MelonLogger.Warning($"Left eye submit error: {errorL}");
                // if (errorR != EVRCompositorError.None) MelonLogger.Warning($"Right eye submit error: {errorR}");
            }
        }
    }
}
