using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// A floating panel you activate through the CardboardInteract system.
    /// Pick the mode per button:
    ///   Dwell - just look at it (menus, hands-free)
    ///   Press - look + tap the screen
    ///   Hold  - look + hold the screen (charging the tractor beam)
    ///   Twist - look + tilt your head (warp lever)
    /// CameraInteract / TriggerInteract call Interact() via SendMessage.
    /// </summary>
    public class SMRButton : Interactive
    {
        public System.Action<SMRButton> onActivated;
        public int value;
        public TextMeshPro label;

        Renderer _bg;
        Material _bgMat;
        Color _color;
        Color _current;
        bool _interactable = true;
        bool _highlight;
        Vector3 _baseScale;
        float _pulse;
        bool _armed = true;

        public bool Interactable
        {
            get { return _interactable; }
            set
            {
                _interactable = value;
                UpdateCollider();
                if (label) label.color = value ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
        }

        public static SMRButton Create(Transform parent, Vector3 localPos, Vector2 size, string text, float textHeight,
                                       Color color, InteractMode mode, System.Action<SMRButton> onActivated)
        {
            var go = new GameObject("Button_" + text.Replace("\n", " "));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var b = go.AddComponent<SMRButton>();
            b.interactModeOverride = mode;
            if (mode == InteractMode.Dwell) b.dwellTimerOverride = 1.6f;   // a little longer so menus aren't picked by accident
            b.onActivated = onActivated;
            b._color = color;
            b._current = color;

            var bg = SMRUtil.Prim(PrimitiveType.Quad, go.transform, null, Vector3.zero, new Vector3(size.x, size.y, 1f));
            bg.name = "Background";
            b._bg = bg.GetComponent<Renderer>();
            b._bgMat = new Material(SMRArt.I.panel);
            b._bgMat.color = color;
            b._bg.sharedMaterial = b._bgMat;

            // thin bright frame so the button reads as "pressable"
            var frame = SMRUtil.Prim(PrimitiveType.Quad, go.transform, null, new Vector3(0f, 0f, 0.005f), new Vector3(size.x + 0.05f, size.y + 0.05f, 1f));
            frame.name = "Frame";
            var fm = new Material(SMRArt.I.panel);
            fm.color = new Color(1f, 1f, 1f, 0.55f);
            frame.GetComponent<Renderer>().sharedMaterial = fm;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(size.x + 0.05f, size.y + 0.05f, 0.1f);

            // A menu button that pops up right where you are already looking would be "dwelled" by accident.
            // Dwell buttons only switch on once your gaze has been away from them.
            if (mode == InteractMode.Dwell)
            {
                b._armed = false;
                col.enabled = false;
            }

            b.label = SMRUtil.Text(go.transform, text, textHeight, Color.white, new Vector3(0f, 0f, -0.02f), size.x * 0.95f);
            b._baseScale = go.transform.localScale;
            return b;
        }

        /// <summary>Faces the player (front of the panel = local -Z).</summary>
        public void FacePlayer()
        {
            SMRUtil.Face(transform);
        }

        public void SetHighlight(bool on) { _highlight = on; }

        void Start()
        {
            if (_baseScale == Vector3.zero) _baseScale = transform.localScale;
        }

        void UpdateCollider()
        {
            var col = GetComponent<Collider>();
            if (col) col.enabled = _interactable && _armed;
        }

        void Update()
        {
            if (!_armed)
            {
                var cam = SMRUtil.Cam;
                if (cam != null && _bg != null)
                {
                    var b = _bg.bounds;
                    b.Expand(0.05f);
                    if (!b.IntersectRay(new Ray(cam.position, cam.forward)))
                    {
                        _armed = true;
                        UpdateCollider();
                    }
                }
            }

            bool hover = _interactable && CameraInteract.selected == this;
            float s = hover ? 1.08f : 1f;
            if (_highlight) s += 0.06f * (0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
            _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 3f);
            s += _pulse * 0.15f;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * s, Time.deltaTime * 12f);

            Color target = _interactable ? _color : new Color(0.25f, 0.25f, 0.3f, 0.6f);
            if (hover) target = Color.Lerp(target, Color.white, 0.25f);
            if (_highlight) target = Color.Lerp(target, new Color(1f, 0.85f, 0.2f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
            _current = Color.Lerp(_current, target, Time.deltaTime * 10f);
            if (_bgMat) _bgMat.color = _current;
        }

        public new void Interact()
        {
            if (!_interactable) return;
            SMRAudio.Click();
            _pulse = 1f;
            if (onActivated != null) onActivated(this);
        }

        void OnDestroy()
        {
            if (_bgMat) Destroy(_bgMat);
        }
    }
}
