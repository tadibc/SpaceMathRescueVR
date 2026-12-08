using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Puts FrameRateFix in the level: applies it when the game scene loads and again once VR has started
    /// (starting the XR display can reset the frame-rate settings). FrameRateFix also runs by itself at app start.
    /// </summary>
    public class SMRFrameRate : MonoBehaviour
    {
        public bool reapplyWhenVrStarts = true;
        bool _appliedForVr;

        void Awake()
        {
            FrameRateFix.Apply();
        }

        void Update()
        {
            if (!reapplyWhenVrStarts || _appliedForVr || !UnityEngine.XR.XRSettings.isDeviceActive) return;
            _appliedForVr = true;
            FrameRateFix.Apply();
        }
    }
}
