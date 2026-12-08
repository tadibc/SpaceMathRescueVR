using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// World-space UI (no head-locked text - easier on the eyes in Cardboard):
    ///  * the Mission Board up front (title / question / feedback / instructions)
    ///  * the cockpit dashboard below (fuel gauge, pups rescued, stars)
    ///  * menu buttons (attached to a pivot that can lazily follow your gaze)
    /// </summary>
    public class SMRHud : MonoBehaviour
    {
        public static SMRHud I;

        [Header("Mission board")]
        public float boardDistance = 3.4f;
        public float boardHeight = 0.62f;
        public Vector2 boardSize = new Vector2(2.8f, 1.4f);

        [Header("See-through board while asteroids are coming")]
        [Tooltip("How see-through the board background is during the Asteroid Storm (0.1 = 10% opacity, 1 = normal). The text stays fully visible.")]
        [Range(0f, 1f)] public float stormBoardOpacity = 0.1f;
        [Tooltip("Seconds to fade between normal and see-through.")]
        public float boardFadeSeconds = 0.4f;

        [Header("Lazy follow (menus only)")]
        public float followThreshold = 35f;
        public float followSpeed = 90f;

        [Header("Colours")]
        public Color titleColor = new Color(0.45f, 0.9f, 1f);
        public Color infoColor = new Color(1f, 0.93f, 0.7f);
        public Color good = new Color(0.4f, 1f, 0.45f);
        public Color warn = new Color(1f, 0.6f, 0.3f);

        public Transform Pivot { get; private set; }
        public bool Follow { get; set; }

        Transform _board;
        Material _panelMat, _edgeMat;
        Color _panelColor, _edgeColor;
        float _seeThrough, _seeThroughTarget;   // 0 = normal board, 1 = see-through
        TextMeshPro _title, _question, _feedback, _info;
        Transform _fuelFill;
        TextMeshPro _fuelText, _pupsText, _starsText;
        float _fuelShown, _fuelTarget;
        float _fillWidth = 0.56f;
        bool _following;
        readonly List<SMRButton> _buttons = new List<SMRButton>();
        readonly List<GameObject> _stars = new List<GameObject>();
        Coroutine _feedbackCo;

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            Build();
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            var art = SMRArt.I;

            Pivot = new GameObject("HUD_Pivot").transform;
            Pivot.SetParent(transform, false);

            _board = new GameObject("MissionBoard").transform;
            _board.SetParent(Pivot, false);
            var bp = new Vector3(0f, boardHeight, boardDistance);
            _board.localPosition = bp;
            _board.localRotation = Quaternion.LookRotation(bp);

            var bg = SMRUtil.Prim(PrimitiveType.Quad, _board, null, Vector3.zero, new Vector3(boardSize.x, boardSize.y, 1f));
            bg.name = "Panel";
            var m = new Material(art.panel);
            m.color = new Color(0.03f, 0.06f, 0.16f, 0.82f);
            bg.GetComponent<Renderer>().sharedMaterial = m;
            _panelMat = m; _panelColor = m.color;
            var edge = SMRUtil.Prim(PrimitiveType.Quad, _board, null, new Vector3(0f, 0f, 0.01f), new Vector3(boardSize.x + 0.06f, boardSize.y + 0.06f, 1f));
            edge.name = "Edge";
            var em = new Material(art.panel);
            em.color = new Color(0.3f, 0.8f, 1f, 0.6f);
            edge.GetComponent<Renderer>().sharedMaterial = em;
            _edgeMat = em; _edgeColor = em.color;

            float w = boardSize.x - 0.15f;
            _title = SMRUtil.Text(_board, "", 0.12f, titleColor, new Vector3(0f, 0.56f, -0.02f), w, true, 0.18f);
            _question = SMRUtil.Text(_board, "", 0.36f, Color.white, new Vector3(0f, 0.27f, -0.02f), w, true, 0.42f);
            _feedback = SMRUtil.Text(_board, "", 0.13f, good, new Vector3(0f, -0.03f, -0.02f), w, true, 0.2f);
            _info = SMRUtil.Text(_board, "", 0.1f, infoColor, new Vector3(0f, -0.4f, -0.02f), w, true, 0.5f);

            BuildCockpit(art);
        }

        void BuildCockpit(SMRArt art)
        {
            var cockpit = new GameObject("Cockpit").transform;
            cockpit.SetParent(transform, false);

            // floor of the rescue pod you sit in (grounding = more comfortable VR)
            SMRUtil.Prim(PrimitiveType.Cylinder, cockpit, art.metalDark, new Vector3(0f, -1.25f, 0.2f), new Vector3(2.6f, 0.04f, 2.6f)).name = "Floor";
            SMRUtil.Prim(PrimitiveType.Cylinder, cockpit, art.glowBlue, new Vector3(0f, -1.27f, 0.2f), new Vector3(2.75f, 0.03f, 2.75f)).name = "FloorRim";

            // console body
            var console = SMRUtil.Prim(PrimitiveType.Cube, cockpit, art.metal, new Vector3(0f, -1.1f, 1.2f), new Vector3(1.9f, 0.45f, 0.5f));
            console.name = "Console";
            console.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);

            // cannons left & right
            for (int s = -1; s <= 1; s += 2)
            {
                var barrel = SMRUtil.Prim(PrimitiveType.Cylinder, cockpit, art.metal, new Vector3(0.95f * s, -0.62f, 1.15f), new Vector3(0.09f, 0.32f, 0.09f));
                barrel.name = "Cannon";
                barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                SMRUtil.Prim(PrimitiveType.Sphere, cockpit, art.glowBlue, new Vector3(0.95f * s, -0.62f, 1.48f), Vector3.one * 0.1f).name = "CannonTip";
            }

            // dashboard screen
            var dash = new GameObject("Dashboard").transform;
            dash.SetParent(cockpit, false);
            var dp = new Vector3(0f, -0.85f, 1.05f);
            dash.localPosition = dp;
            dash.localRotation = Quaternion.LookRotation(dp);

            var screen = SMRUtil.Prim(PrimitiveType.Quad, dash, null, Vector3.zero, new Vector3(1.75f, 0.42f, 1f));
            var sm = new Material(art.panel);
            sm.color = new Color(0.02f, 0.05f, 0.1f, 0.9f);
            screen.GetComponent<Renderer>().sharedMaterial = sm;

            // fuel gauge (left)
            _fuelLabel = SMRUtil.Text(dash, SMRLoc.Get("fuel"), 0.07f, titleColor, new Vector3(-0.55f, 0.13f, -0.02f), 0.6f);
            SMRUtil.Prim(PrimitiveType.Quad, dash, art.metalDark, new Vector3(-0.55f, 0.0f, -0.01f), new Vector3(_fillWidth + 0.04f, 0.11f, 1f));
            var fill = SMRUtil.Prim(PrimitiveType.Quad, dash, art.glowGreen, new Vector3(-0.55f, 0.0f, -0.015f), new Vector3(_fillWidth, 0.08f, 1f));
            _fuelFill = fill.transform;
            _fuelText = SMRUtil.Text(dash, "0%", 0.065f, Color.white, new Vector3(-0.55f, -0.12f, -0.02f), 0.6f);

            // counters (right)
            _pupsText = SMRUtil.Text(dash, SMRLoc.F("pups_saved", 0), 0.065f, Color.white, new Vector3(0.55f, 0.08f, -0.02f), 0.7f);
            _starsText = SMRUtil.Text(dash, SMRLoc.F("stars_n", 0), 0.065f, new Color(1f, 0.85f, 0.25f), new Vector3(0.55f, -0.07f, -0.02f), 0.7f);

            SetFuel(0f, true);
        }

        // ------------------------------------------------------------------ update

        void LateUpdate()
        {
            var cam = SMRUtil.Cam;
            if (cam == null || Pivot == null) return;
            Pivot.position = cam.position;

            if (Follow)
            {
                float camYaw = cam.eulerAngles.y;
                float pivYaw = Pivot.eulerAngles.y;
                float delta = Mathf.DeltaAngle(pivYaw, camYaw);
                if (Mathf.Abs(delta) > followThreshold) _following = true;
                if (_following)
                {
                    pivYaw = Mathf.MoveTowardsAngle(pivYaw, camYaw, followSpeed * Time.deltaTime);
                    if (Mathf.Abs(Mathf.DeltaAngle(pivYaw, camYaw)) < 2f) _following = false;
                    Pivot.rotation = Quaternion.Euler(0f, pivYaw, 0f);
                }
            }

            if (!Mathf.Approximately(_seeThrough, _seeThroughTarget))
            {
                _seeThrough = Mathf.MoveTowards(_seeThrough, _seeThroughTarget, Time.deltaTime / Mathf.Max(0.01f, boardFadeSeconds));
                ApplyBoardOpacity();
            }

            if (_fuelFill != null && !Mathf.Approximately(_fuelShown, _fuelTarget))
            {
                _fuelShown = Mathf.MoveTowards(_fuelShown, _fuelTarget, Time.deltaTime * 0.6f);
                ApplyFuel();
            }
        }

        /// <summary>Turn the board/menu pivot back to straight ahead (world +Z).</summary>
        public void ResetPivot()
        {
            if (Pivot != null) Pivot.rotation = Quaternion.identity;
            _following = false;
        }

        // ------------------------------------------------------------------ text API

        public void SetTitle(string s) { if (_title) _title.text = s; }
        public void SetQuestion(string s) { if (_question) _question.text = s; }
        public void SetInfo(string s) { if (_info) _info.text = s; }

        public void SetFeedback(string s, Color c, float clearAfter = 0f)
        {
            if (!_feedback) return;
            if (_feedbackCo != null) StopCoroutine(_feedbackCo);
            _feedback.text = s;
            _feedback.color = c;
            if (clearAfter > 0f) _feedbackCo = StartCoroutine(ClearFeedback(clearAfter));
        }

        IEnumerator ClearFeedback(float t)
        {
            yield return new WaitForSeconds(t);
            if (_feedback) _feedback.text = "";
            _feedbackCo = null;
        }

        /// <summary>
        /// Makes only the board's background see-through (texts stay as they are) - used while asteroids are coming,
        /// so you can see the rocks behind the board.
        /// </summary>
        public void SetBoardSeeThrough(bool on, bool instant = false)
        {
            _seeThroughTarget = on ? 1f : 0f;
            if (instant) { _seeThrough = _seeThroughTarget; ApplyBoardOpacity(); }
        }

        void ApplyBoardOpacity()
        {
            if (_panelMat == null || _edgeMat == null) return;
            // the edge quad sits behind the panel, so split the opacity between the two layers:
            // together they cover the stars with exactly stormBoardOpacity
            float layer = 1f - Mathf.Sqrt(1f - Mathf.Clamp01(stormBoardOpacity));
            var p = _panelColor; p.a = Mathf.Lerp(_panelColor.a, Mathf.Min(_panelColor.a, layer), _seeThrough); _panelMat.color = p;
            var e = _edgeColor; e.a = Mathf.Lerp(_edgeColor.a, Mathf.Min(_edgeColor.a, layer), _seeThrough); _edgeMat.color = e;
        }

        public void ShowBoard(bool on)
        {
            if (_board) _board.gameObject.SetActive(on);
        }

        public void Clear()
        {
            SetTitle(""); SetQuestion(""); SetFeedback("", good); SetInfo("");
        }

        // ------------------------------------------------------------------ dashboard

        public void SetFuel(float fraction, bool instant = false)
        {
            _fuelTarget = Mathf.Clamp01(fraction);
            if (instant) { _fuelShown = _fuelTarget; ApplyFuel(); }
        }

        void ApplyFuel()
        {
            float f = Mathf.Max(0.001f, _fuelShown);
            _fuelFill.localScale = new Vector3(_fillWidth * f, 0.08f, 1f);
            _fuelFill.localPosition = new Vector3(-0.55f - _fillWidth * 0.5f + _fillWidth * f * 0.5f, 0f, -0.015f);
            if (_fuelText) _fuelText.text = Mathf.RoundToInt(_fuelShown * 100f) + "%";
        }

        public void SetPups(int n) { _pups = n; if (_pupsText) _pupsText.text = SMRLoc.F("pups_saved", n); }
        public void SetStars(int n) { _starCount = n; if (_starsText) _starsText.text = SMRLoc.F("stars_n", n); }

        int _pups, _starCount;
        TextMeshPro _fuelLabel;

        void OnEnable() { SMRLoc.Changed += Relabel; }
        void OnDisable() { SMRLoc.Changed -= Relabel; }

        void Relabel()
        {
            if (_fuelLabel) _fuelLabel.text = SMRLoc.Get("fuel");
            SetPups(_pups);
            SetStars(_starCount);
        }

        // ------------------------------------------------------------------ buttons (on the pivot)

        /// <summary>Adds a button below the board. x = sideways offset in metres, y = height.</summary>
        public SMRButton AddButton(string text, float x, float y, Vector2 size, Color color, InteractMode mode, System.Action<SMRButton> onActivated, float textHeight = 0.11f)
        {
            var b = SMRButton.Create(Pivot, new Vector3(x, y, boardDistance - 0.3f), size, text, textHeight, color, mode, onActivated);
            b.FacePlayer();
            b.transform.localRotation = Quaternion.LookRotation(b.transform.localPosition);
            _buttons.Add(b);
            return b;
        }

        public void ClearButtons()
        {
            foreach (var b in _buttons) if (b) Destroy(b.gameObject);
            _buttons.Clear();
        }

        // ------------------------------------------------------------------ star rewards

        public IEnumerator ShowStars(int earned, int max = 3)
        {
            ClearStars();
            for (int i = 0; i < max; i++)
            {
                float x = (i - (max - 1) * 0.5f) * 0.55f;
                var star = SMRUtil.MakeStar(_board, new Vector3(x, boardSize.y * 0.5f + 0.32f, -0.2f), 0.01f);
                if (i >= earned)
                {
                    var r = star.GetComponent<Renderer>();
                    r.sharedMaterial = SMRArt.I.metalDark;
                }
                var spin = star.AddComponent<Spin>();
                spin.degreesPerSecond = new Vector3(0f, i < earned ? 60f : 0f, 0f);
                _stars.Add(star);
                float t = 0f;
                if (i < earned) SMRAudio.Count(i * 2);
                while (t < 0.35f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 0.35f);
                    float overshoot = 1f + Mathf.Sin(k * Mathf.PI) * 0.35f;
                    star.transform.localScale = Vector3.one * 0.42f * k * overshoot;
                    yield return null;
                }
                star.transform.localScale = Vector3.one * 0.42f;
                if (i < earned) SMRFx.Explosion(star.transform.position, new Color(1f, 0.85f, 0.2f), 0.4f, 18);
            }
        }

        public void ClearStars()
        {
            foreach (var s in _stars) if (s) Destroy(s);
            _stars.Clear();
        }

        /// <summary>Direction helper: yaw/pitch in degrees (pitch up = positive) relative to world forward.</summary>
        public static Vector3 Dir(float yaw, float pitchUp)
        {
            return Quaternion.Euler(-pitchUp, yaw, 0f) * Vector3.forward;
        }
    }
}
