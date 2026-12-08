using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Google.XR.Cardboard;
#endif

namespace SpaceMathRescue
{
    /// <summary>
    /// Cardboard housekeeping (same job as the sample's CardboardStartup, but safe in the Editor):
    /// keeps the screen on, asks for the viewer QR code once, handles the gear / close buttons.
    /// Recentering is done by the package's GlobalTriggerHold (hold the screen ~3 s while looking at nothing),
    /// and once automatically when VR starts, so the game always begins facing the mission board.
    /// </summary>
    public class SMRCardboardStartup : MonoBehaviour
    {
        [Tooltip("Turn the head tracking so that wherever the player looks when VR starts becomes 'straight ahead'.")]
        public bool recenterWhenVrStarts = true;
        [Tooltip("Phones that cannot resolve MSAA depth spam 'Can't copy depth ... MSAA' errors every frame. Switch MSAA off on those phones only.")]
        public bool disableMsaaWhereUnsupported = true;

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        bool _checkedParams, _recentered;
        float _vrTime;
#endif

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.brightness = 1.0f;
            if (disableMsaaWhereUnsupported && !Application.isEditor && !SystemInfo.supportsMultisampleResolveDepth)
            {
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null && urp.msaaSampleCount > 1)
                {
                    urp.msaaSampleCount = 1;
                    Debug.Log("[Space Math Rescue] This phone cannot resolve MSAA depth - MSAA switched off.");
                }
            }
        }

        void Update()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // XR may be started a moment after the scene loads (by the DPI calibration scenes' DisableVR script)
            if (!UnityEngine.XR.XRSettings.isDeviceActive) return;

            if (recenterWhenVrStarts && !_recentered)
            {
                // wait a moment for the head tracker to settle, then make the current direction "forward"
                _vrTime += Time.unscaledDeltaTime;
                if (_vrTime > 0.6f)
                {
                    _recentered = true;
                    Api.Recenter();
                }
            }

            if (!_checkedParams)
            {
                _checkedParams = true;
                if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
            }
            if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
            if (Api.IsCloseButtonPressed) Application.Quit();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
            Api.UpdateScreenParams();
#endif
        }
    }
}
