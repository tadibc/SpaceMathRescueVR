using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Bold frames-per-second readout fixed to the right side of the view (it sits on the camera,
    /// so it shows in both eyes in VR). Green at the target frame rate, yellow a bit below, red when low.
    /// </summary>
    public class SMRFpsCounter : MonoBehaviour
    {
        public bool show = true;
        [Tooltip("Position in front of the camera: right, up, distance (metres)")]
        public Vector3 localPosition = new Vector3(0.22f, 0.34f, 1f);
        public float textHeight = 0.045f;
        public float refreshSeconds = 0.5f;

        TextMeshPro _text;
        int _frames;
        float _time;

        void Start()
        {
            var holder = new GameObject("FPS Counter").transform;
            holder.SetParent(transform, false);
            holder.localPosition = localPosition;
            holder.localRotation = Quaternion.identity;
            _text = SMRUtil.Text(holder, "-- FPS", textHeight, Color.white, Vector3.zero, 0.5f);
            _text.fontStyle = FontStyles.Bold;
            _text.alignment = TextAlignmentOptions.Right;
            _text.outlineWidth = 0.3f;
            _text.outlineColor = new Color32(0, 0, 0, 255);
            // always drawn on top of the scene
            var mat = _text.fontMaterial;
            if (mat.HasProperty("unity_GUIZTestMode")) mat.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = 4000;
            holder.gameObject.SetActive(show);
        }

        void Update()
        {
            if (_text == null) return;
            if (_text.gameObject.activeSelf != show) _text.transform.parent.gameObject.SetActive(show);
            _frames++;
            _time += Time.unscaledDeltaTime;
            if (_time < refreshSeconds) return;
            float fps = _frames / _time;
            _frames = 0;
            _time = 0f;
            int target = Application.targetFrameRate > 0 ? Application.targetFrameRate : 60;
            _text.color = fps >= target * 0.9f ? new Color(0.35f, 1f, 0.45f) : fps >= target * 0.6f ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.3f);
            _text.text = Mathf.RoundToInt(fps) + " FPS";
        }
    }
}
