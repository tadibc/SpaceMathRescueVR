using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SpaceMathRescue
{
    /// <summary>
    /// Marks the player's VR camera and switches off cameras left over from earlier scenes.
    ///
    /// Why: the DPI ruler scenes (build index 0 and 1) keep their "Main Camera" alive with DontDestroyOnLoad
    /// (the package's DisableVR script sits on it). That camera is tagged MainCamera, stands at (0, 1, -10)
    /// and is a stereo camera, so in the game it (1) was picked by Camera.main, which put the mission board
    /// behind the player and mirrored, and (2) rendered the whole scene a second time every frame.
    /// The leftover GameObject stays alive (DisableVR still has to start VR); only its Camera and
    /// AudioListener are switched off and it loses the MainCamera tag.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [RequireComponent(typeof(Camera))]
    public class SMRPlayerCamera : MonoBehaviour
    {
        public static Camera Main { get; private set; }

        void Awake()
        {
            Main = GetComponent<Camera>();
            if (!CompareTag("MainCamera")) gameObject.tag = "MainCamera";
            // nothing in this game samples the depth or colour texture - don't let URP copy them
            var data = GetComponent<UniversalAdditionalCameraData>();
            if (data != null)
            {
                data.requiresDepthOption = CameraOverrideOption.Off;
                data.requiresColorOption = CameraOverrideOption.Off;
            }
            SwitchOffOtherCameras();
        }

        void Start()
        {
            SwitchOffOtherCameras();
            Invoke(nameof(SwitchOffOtherCameras), 1f);   // VR starts a moment after the scene loads
        }

        void OnDestroy()
        {
            if (Main == GetComponent<Camera>()) Main = null;
        }

        void SwitchOffOtherCameras()
        {
            foreach (var c in Camera.allCameras)
            {
                if (c == null || c == Main) continue;
                if (c.gameObject.scene == gameObject.scene) continue;    // cameras that belong to this scene stay
                c.enabled = false;
                if (c.CompareTag("MainCamera")) c.gameObject.tag = "Untagged";
                var listener = c.GetComponent<AudioListener>();
                if (listener) listener.enabled = false;
                Debug.Log("[Space Math Rescue] Switched off the leftover camera '" + c.name + "' from an earlier scene.");
            }
        }
    }
}
