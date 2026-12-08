#if UNITY_EDITOR
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Editor-only test (menu: Space Math Rescue > Test: Play With Leftover Ruler Camera).
    /// Recreates what the DPI ruler scenes leave behind on the phone: a "Main Camera" at (0, 1, -10),
    /// tagged MainCamera and kept alive with DontDestroyOnLoad, so the camera fix can be checked in Play mode.
    /// </summary>
    public static class SMRLeftoverCameraTest
    {
        public const string Key = "SMR_TestLeftoverCamera";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MakeLeftoverCamera()
        {
            if (!UnityEditor.SessionState.GetBool(Key, false)) return;
            UnityEditor.SessionState.SetBool(Key, false);
            var go = new GameObject("Main Camera (leftover from ruler scene - test)");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 1f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.depth = -1;
            Object.DontDestroyOnLoad(go);
            Debug.Log("[Space Math Rescue] Test: created a leftover ruler camera at (0, 1, -10).");
        }
    }
}
#endif
