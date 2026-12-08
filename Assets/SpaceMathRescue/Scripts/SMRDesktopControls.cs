using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR || UNITY_STANDALONE
using UnityEngine.InputSystem.EnhancedTouch;
#endif

namespace SpaceMathRescue
{
    /// <summary>
    /// Lets you play-test in the Unity Editor without a phone:
    ///   * hold RIGHT mouse button + move = look around (or arrow keys / WASD)
    ///   * LEFT click = tap the Cardboard screen (touch is simulated, so TriggerInteract works)
    ///   * hold LEFT click = hold the screen
    ///   * Q / E = tilt your head (for the TWIST warp button)
    /// Does nothing on the phone or when an XR headset is active.
    /// Put it on the Player (parent of the camera).
    /// </summary>
    public class SMRDesktopControls : MonoBehaviour
    {
        public float mouseSensitivity = 0.15f;
        public float keySpeed = 70f;
        public float tiltAngle = 25f;

        float _yaw, _pitch, _roll;

#if UNITY_EDITOR || UNITY_STANDALONE
        bool _simulating;

        void OnEnable()
        {
            if (!UnityEngine.XR.XRSettings.isDeviceActive)
            {
                TouchSimulation.Enable();
                _simulating = true;
            }
        }

        void OnDisable()
        {
            if (_simulating) TouchSimulation.Disable();
            _simulating = false;
        }

        void Update()
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive) return;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            Vector2 d = Vector2.zero;
            if (mouse != null && mouse.rightButton.isPressed) d += mouse.delta.ReadValue() * mouseSensitivity;
            float rollTarget = 0f;
            if (kb != null)
            {
                float step = keySpeed * Time.deltaTime;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) d.x -= step;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) d.x += step;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) d.y += step;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) d.y -= step;
                if (kb.qKey.isPressed) rollTarget = tiltAngle;
                if (kb.eKey.isPressed) rollTarget = -tiltAngle;
                if (kb.f9Key.wasPressedThisFrame)
                {
                    // F9 = save a screenshot of the Game view to <project>/Screenshots
                    string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Screenshots"));
                    System.IO.Directory.CreateDirectory(dir);
                    string file = System.IO.Path.Combine(dir, "smr_" + System.DateTime.Now.ToString("HHmmss") + ".png");
                    ScreenCapture.CaptureScreenshot(file);
                    Debug.Log("[Space Math Rescue] Screenshot saved: " + file);
                }
            }
            _yaw += d.x;
            _pitch = Mathf.Clamp(_pitch - d.y, -85f, 85f);
            _roll = Mathf.MoveTowards(_roll, rollTarget, 120f * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, _roll);
        }
#endif
    }
}
