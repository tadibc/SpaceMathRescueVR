using System.Collections;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    public enum NovaSpot { Board, Storm, Lab, Rescue, Center }

    /// <summary>
    /// NOVA - the friendly robot co-pilot. She floats next to you, speaks every instruction and question
    /// aloud (English or Finnish, through <see cref="SMRSpeech"/>), shows subtitles in a speech bubble,
    /// moves her mouth while talking, blinks, waves, cheers and points at things.
    /// Built from simple shapes so it costs almost nothing to render on a phone.
    /// </summary>
    public class SMRGuide : MonoBehaviour
    {
        public static SMRGuide I;

        [Header("Look")]
        public Color bodyColor = new Color(0.93f, 0.92f, 1f);
        public Color accentColor = new Color(1f, 0.45f, 0.75f);   // pink
        public Color eyeColor = new Color(0.3f, 0.95f, 1f);        // cyan
        public Color visorColor = new Color(0.06f, 0.07f, 0.2f);

        [Header("Speech bubble")]
        public bool showSubtitles = true;
        public float subtitleHold = 1.6f;

        [Header("Movement")]
        public float moveSpeed = 2.2f;

        Transform _root, _body, _head, _eyeL, _eyeR, _mouth, _armL, _armR, _antennaTip, _jet;
        Transform _bubble;
        TextMeshPro _bubbleText;
        Renderer _bubblePanel;
        Vector3 _targetPos;
        float _targetScale = 1f, _scale = 1f;
        float _blinkTimer = 2f, _bubbleTimer;
        float _happyTimer, _waveTimer, _danceTimer;
        Vector3 _pointAt;
        float _pointTimer;
        Material _eyeMat, _tipMat;

        public static bool Speaking { get { return SMRSpeech.I != null && SMRSpeech.I.IsSpeaking; } }

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            Build();
            GoTo(NovaSpot.Board, true);
        }

        // ================================================================== public API

        /// <summary>Nova says a line (voice + speech bubble). queue = wait for the current line to finish.</summary>
        public static void Say(string text, bool queue = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (SMRSpeech.I) SMRSpeech.I.Speak(text, queue);
            if (I) I.ShowBubble(text, queue);
        }

        public static void SayKey(string key, params object[] args)
        {
            Say(args != null && args.Length > 0 ? SMRLoc.F(key, args) : SMRLoc.Get(key));
        }

        public static void Quiet()
        {
            if (SMRSpeech.I) SMRSpeech.I.Stop();
            if (I) I._bubbleTimer = 0f;
        }

        /// <summary>Waits until Nova has finished talking (or maxSeconds pass).</summary>
        public static IEnumerator WaitUntilQuiet(float maxSeconds = 8f)
        {
            float t = 0f;
            yield return new WaitForSeconds(0.35f);
            while (Speaking && t < maxSeconds) { t += Time.deltaTime; yield return null; }
        }

        public static void GoTo(NovaSpot spot, bool instant = false)
        {
            if (!I) return;
            float yaw, pitch, dist, scale;
            switch (spot)
            {
                case NovaSpot.Storm: yaw = -52f; pitch = -19f; dist = 1.7f; scale = 0.6f; break;
                case NovaSpot.Lab: yaw = 23f; pitch = -30f; dist = 1.6f; scale = 0.55f; break;
                case NovaSpot.Rescue: yaw = -44f; pitch = -11f; dist = 2.5f; scale = 0.8f; break;
                case NovaSpot.Center: yaw = 0f; pitch = -14f; dist = 2.5f; scale = 0.9f; break;
                default: yaw = 38f; pitch = 1f; dist = 3.0f; scale = 1f; break;   // right of the board, clear of the far planet (upper left)
            }
            I._targetPos = SMRHud.Dir(yaw, pitch) * dist;
            I._targetScale = scale;
            if (instant && I._root)
            {
                I._root.position = I._targetPos;
                I._scale = scale;
                I._root.localScale = Vector3.one * scale;
            }
        }

        public static void Happy() { if (I) I._happyTimer = 1.1f; }
        public static void Wave() { if (I) I._waveTimer = 2.2f; }
        public static void Dance(float seconds) { if (I) I._danceTimer = seconds; }
        public static void Point(Vector3 worldTarget, float seconds = 3f) { if (I) { I._pointAt = worldTarget; I._pointTimer = seconds; } }

        // ================================================================== build

        void Build()
        {
            var art = SMRArt.I;
            if (art == null) return;
            var body = art.CloneTinted(art.metal, bodyColor);
            if (body.HasProperty("_Smoothness")) body.SetFloat("_Smoothness", 0.75f);
            var visor = art.CloneTinted(art.metalDark, visorColor);
            if (visor.HasProperty("_Smoothness")) visor.SetFloat("_Smoothness", 0.95f);
            _eyeMat = art.CloneTinted(art.glowBlue, eyeColor);
            var pink = art.CloneTinted(art.glowRed, accentColor);
            _tipMat = art.CloneTinted(art.glowGold, new Color(1f, 0.85f, 0.3f));

            _root = new GameObject("Nova").transform;
            _root.SetParent(transform, false);

            _body = new GameObject("Body").transform;
            _body.SetParent(_root, false);

            // torso + belly light
            SMRUtil.Prim(PrimitiveType.Sphere, _body, body, new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.32f, 0.27f)).name = "Torso";
            SMRUtil.Prim(PrimitiveType.Sphere, _body, pink, new Vector3(0f, 0.01f, 0.125f), new Vector3(0.085f, 0.085f, 0.03f)).name = "Heart";
            SMRUtil.Prim(PrimitiveType.Cylinder, _body, pink, new Vector3(0f, 0.12f, 0f), new Vector3(0.22f, 0.012f, 0.22f)).name = "Collar";

            // jet glow under the body
            _jet = SMRUtil.Prim(PrimitiveType.Sphere, _body, _eyeMat, new Vector3(0f, -0.17f, 0f), new Vector3(0.11f, 0.06f, 0.11f)).transform;
            _jet.name = "Jet";

            // head
            _head = new GameObject("Head").transform;
            _head.SetParent(_body, false);
            _head.localPosition = new Vector3(0f, 0.3f, 0f);
            SMRUtil.Prim(PrimitiveType.Sphere, _head, body, Vector3.zero, new Vector3(0.38f, 0.3f, 0.32f)).name = "Skull";
            SMRUtil.Prim(PrimitiveType.Sphere, _head, visor, new Vector3(0f, -0.005f, 0.095f), new Vector3(0.31f, 0.21f, 0.15f)).name = "Visor";
            _eyeL = SMRUtil.Prim(PrimitiveType.Sphere, _head, _eyeMat, new Vector3(-0.065f, 0.02f, 0.165f), new Vector3(0.055f, 0.07f, 0.02f)).transform;
            _eyeR = SMRUtil.Prim(PrimitiveType.Sphere, _head, _eyeMat, new Vector3(0.065f, 0.02f, 0.165f), new Vector3(0.055f, 0.07f, 0.02f)).transform;
            _mouth = SMRUtil.Prim(PrimitiveType.Sphere, _head, _eyeMat, new Vector3(0f, -0.055f, 0.162f), new Vector3(0.05f, 0.012f, 0.015f)).transform;
            SMRUtil.Prim(PrimitiveType.Sphere, _head, pink, new Vector3(-0.115f, -0.04f, 0.13f), new Vector3(0.035f, 0.022f, 0.012f)).name = "CheekL";
            SMRUtil.Prim(PrimitiveType.Sphere, _head, pink, new Vector3(0.115f, -0.04f, 0.13f), new Vector3(0.035f, 0.022f, 0.012f)).name = "CheekR";
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = SMRUtil.Prim(PrimitiveType.Cylinder, _head, pink, new Vector3(0.19f * s, 0f, 0f), new Vector3(0.1f, 0.02f, 0.1f));
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                ear.name = "Ear";
            }
            SMRUtil.Prim(PrimitiveType.Cylinder, _head, body, new Vector3(0f, 0.19f, 0f), new Vector3(0.012f, 0.05f, 0.012f)).name = "Antenna";
            _antennaTip = SMRUtil.Prim(PrimitiveType.Sphere, _head, _tipMat, new Vector3(0f, 0.25f, 0f), Vector3.one * 0.05f).transform;

            // arms (pivot at the shoulder)
            _armL = Arm(_body, body, pink, -1f);
            _armR = Arm(_body, body, pink, 1f);

            // speech bubble
            _bubble = new GameObject("SpeechBubble").transform;
            _bubble.SetParent(_root, false);
            _bubble.localPosition = new Vector3(0f, 0.8f, 0f);
            var panel = SMRUtil.Prim(PrimitiveType.Quad, _bubble, art.CloneTinted(art.panel, new Color(0.12f, 0.08f, 0.3f, 0.88f)), new Vector3(0f, 0f, 0.01f), new Vector3(1.3f, 0.46f, 1f));
            panel.name = "BubblePanel";
            panel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _bubblePanel = panel.GetComponent<Renderer>();
            var tail = SMRUtil.Prim(PrimitiveType.Quad, _bubble, _bubblePanel.sharedMaterial, new Vector3(0f, -0.24f, 0.01f), new Vector3(0.1f, 0.1f, 1f));
            tail.transform.localRotation = Quaternion.Euler(0f, 180f, 45f);
            _bubbleText = SMRUtil.Text(_bubble, "", 0.072f, Color.white, Vector3.zero, 1.2f, true, 0.4f);
            _bubbleText.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _bubble.gameObject.SetActive(false);

            SMRUtil.KillColliders(_root.gameObject);
        }

        Transform Arm(Transform parent, Material body, Material hand, float side)
        {
            var shoulder = new GameObject(side < 0 ? "ArmL" : "ArmR").transform;
            shoulder.SetParent(parent, false);
            shoulder.localPosition = new Vector3(0.15f * side, 0.06f, 0f);
            shoulder.localRotation = Quaternion.Euler(0f, 0f, 25f * side);
            SMRUtil.Prim(PrimitiveType.Capsule, shoulder, body, new Vector3(0f, -0.08f, 0f), new Vector3(0.05f, 0.075f, 0.05f));
            SMRUtil.Prim(PrimitiveType.Sphere, shoulder, hand, new Vector3(0f, -0.17f, 0f), Vector3.one * 0.06f);
            return shoulder;
        }

        void ShowBubble(string text, bool queued)
        {
            if (!showSubtitles || _bubble == null) return;
            _bubble.gameObject.SetActive(true);
            _bubbleText.text = queued && _bubbleTimer > 0f && !string.IsNullOrEmpty(_bubbleText.text)
                ? _bubbleText.text + "\n" + text
                : text;
            _bubbleTimer = subtitleHold + Mathf.Clamp(text.Length * 0.06f, 1.5f, 9f);
        }

        // ================================================================== animation

        void Update()
        {
            if (_root == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            var cam = SMRUtil.Cam;

            // fly to the target spot
            _root.position = Vector3.Lerp(_root.position, _targetPos, 1f - Mathf.Exp(-moveSpeed * dt));
            _scale = Mathf.Lerp(_scale, _targetScale, 1f - Mathf.Exp(-moveSpeed * dt));
            _root.localScale = Vector3.one * _scale;

            // always face you
            Vector3 camPos = cam ? cam.position : Vector3.zero;
            Vector3 toCam = camPos - _root.position;
            toCam.y *= 0.4f;
            if (toCam.sqrMagnitude > 0.001f) _root.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);

            // hover bob + happy hop + dance
            float bob = Mathf.Sin(t * 1.7f) * 0.035f;
            float hop = _happyTimer > 0f ? Mathf.Abs(Mathf.Sin((1.1f - _happyTimer) * Mathf.PI * 2.7f)) * 0.12f : 0f;
            _body.localPosition = new Vector3(0f, bob + hop, 0f);
            float spin = _danceTimer > 0f ? t * 240f : (_happyTimer > 0f ? (1.1f - _happyTimer) / 1.1f * 360f : 0f);
            float tilt = Mathf.Sin(t * 1.1f) * 4f + (_danceTimer > 0f ? Mathf.Sin(t * 8f) * 12f : 0f);
            _body.localRotation = Quaternion.Euler(0f, spin, tilt);
            _happyTimer = Mathf.Max(0f, _happyTimer - dt);
            _danceTimer = Mathf.Max(0f, _danceTimer - dt);

            // head looks slightly toward what she points at
            if (_head)
            {
                float nod = Speaking ? Mathf.Sin(t * 5.3f) * 4f : 0f;
                _head.localRotation = Quaternion.Euler(nod, Mathf.Sin(t * 0.7f) * 8f, 0f);
            }

            // arms: idle sway, wave, point, cheer
            bool cheer = _happyTimer > 0f || _danceTimer > 0f;
            float swayL = 25f + Mathf.Sin(t * 1.7f) * 6f;
            float swayR = 25f + Mathf.Sin(t * 1.7f + 1f) * 6f;
            Quaternion left = Quaternion.Euler(0f, 0f, -swayL);
            Quaternion right = Quaternion.Euler(0f, 0f, swayR);
            if (cheer)
            {
                left = Quaternion.Euler(0f, 0f, -150f - Mathf.Sin(t * 14f) * 15f);
                right = Quaternion.Euler(0f, 0f, 150f + Mathf.Sin(t * 14f) * 15f);
            }
            else if (_waveTimer > 0f)
            {
                right = Quaternion.Euler(0f, 0f, 140f + Mathf.Sin(t * 10f) * 25f);
            }
            else if (_pointTimer > 0f)
            {
                // raise the arm on the side of the target, toward it
                Vector3 local = _body.InverseTransformPoint(_pointAt);
                bool onRight = local.x > 0f;
                float elev = Mathf.Atan2(local.y, Mathf.Abs(local.x) + 0.0001f) * Mathf.Rad2Deg;
                float a = Mathf.Clamp(90f + elev, 40f, 175f);
                if (onRight) right = Quaternion.Euler(0f, 0f, a); else left = Quaternion.Euler(0f, 0f, -a);
            }
            _waveTimer = Mathf.Max(0f, _waveTimer - dt);
            _pointTimer = Mathf.Max(0f, _pointTimer - dt);
            float k = 1f - Mathf.Exp(-10f * dt);
            if (_armL) _armL.localRotation = Quaternion.Slerp(_armL.localRotation, left, k);
            if (_armR) _armR.localRotation = Quaternion.Slerp(_armR.localRotation, right, k);

            // mouth moves while speaking
            if (_mouth)
            {
                float open = Speaking ? 0.012f + Mathf.PerlinNoise(t * 9f, 0.3f) * 0.04f : 0.012f;
                float width = Speaking ? 0.05f + Mathf.PerlinNoise(t * 6f, 2.1f) * 0.02f : (cheer ? 0.07f : 0.05f);
                _mouth.localScale = Vector3.Lerp(_mouth.localScale, new Vector3(width, open, 0.015f), 1f - Mathf.Exp(-25f * dt));
            }

            // blink (and happy squint)
            _blinkTimer -= dt;
            float eyeY = 0.07f;
            if (_blinkTimer < 0.12f) eyeY = 0.008f;
            if (_blinkTimer < 0f) _blinkTimer = Random.Range(2.2f, 5f);
            if (cheer) eyeY = 0.03f;
            if (_eyeL) _eyeL.localScale = new Vector3(0.055f, eyeY, 0.02f);
            if (_eyeR) _eyeR.localScale = new Vector3(0.055f, eyeY, 0.02f);

            // glowing bits pulse
            if (_antennaTip) _antennaTip.localScale = Vector3.one * (0.045f + Mathf.Sin(t * (Speaking ? 12f : 3f)) * 0.01f);
            if (_jet) _jet.localScale = new Vector3(0.11f, 0.05f + Mathf.PerlinNoise(t * 7f, 5f) * 0.03f, 0.11f);

            // speech bubble
            if (_bubble)
            {
                if (_bubbleTimer > 0f)
                {
                    if (!Speaking) _bubbleTimer -= dt;
                    if (!_bubble.gameObject.activeSelf) _bubble.gameObject.SetActive(true);
                }
                else if (_bubble.gameObject.activeSelf) _bubble.gameObject.SetActive(false);
            }
        }
    }
}
