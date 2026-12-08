#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceMathRescue
{
    /// <summary>
    /// Editor-only demo player for the presentation video (menu: Space Math Rescue > Record Demo Video).
    /// It plays one mission the way a child would: turns the head smoothly, dwells on menu buttons,
    /// taps the right asteroid (after one wrong try, to show the hints), grabs crystals into the tank,
    /// tilts the head for the warp and holds the beam on the rescue answer, then enjoys the victory party.
    /// Uses the real game input (gaze + simulated screen touches), so every reticle and effect is genuine.
    /// </summary>
    [DefaultExecutionOrder(-800)]
    public class SMRDemoAutopilot : MonoBehaviour
    {
        public static SMRDemoAutopilot I;
        public int demoGrade = 3;
        public bool Finished { get; private set; }
        public readonly List<KeyValuePair<float, string>> Marks = new List<KeyValuePair<float, string>>();

        Transform _head;          // the Player object (parent of the camera) - what SMRDesktopControls turns
        float _yaw, _pitch, _roll, _yawVel, _pitchVel, _rollVel;
        float _targetYaw, _targetPitch, _targetRoll;
        System.Func<Vector3> _lookAt;   // world point to look at (tracked every frame)
        public float headSmoothTime = 0.38f;

        void Awake() { I = this; }

        IEnumerator Start()
        {
            yield return null;
            var cam = SMRPlayerCamera.Main != null ? SMRPlayerCamera.Main.transform : Camera.main.transform;
            _head = cam.parent != null ? cam.parent : cam;
            var desk = _head.GetComponent<SMRDesktopControls>();
            if (desk) desk.enabled = false;
            var fps = FindAnyObjectByType<SMRFpsCounter>();
            if (fps) fps.show = false;            // no FPS readout in the video
            Vector3 e = _head.localEulerAngles;
            _yaw = _targetYaw = 0f; _pitch = _targetPitch = 0f; _roll = _targetRoll = 0f;
            StartCoroutine(Run());
        }

        // ------------------------------------------------------------------ head

        void Update()
        {
            if (_head == null) return;
            if (_lookAt != null)
            {
                Vector3 eye = SMRUtil.Cam != null ? SMRUtil.Cam.position : _head.position;
                Vector3 d = _lookAt() - eye;
                if (d.sqrMagnitude > 1e-4f)
                {
                    d.Normalize();
                    _targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    _targetPitch = -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
                }
            }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            _yaw = Mathf.SmoothDampAngle(_yaw, _targetYaw, ref _yawVel, headSmoothTime, 140f, dt);
            _pitch = Mathf.SmoothDampAngle(_pitch, _targetPitch, ref _pitchVel, headSmoothTime, 140f, dt);
            _roll = Mathf.SmoothDampAngle(_roll, _targetRoll, ref _rollVel, 0.25f, 120f, dt);
            // a tiny bit of natural head movement
            float t = Time.time;
            float swayYaw = (Mathf.PerlinNoise(t * 0.35f, 1.7f) - 0.5f) * 0.9f;
            float swayPitch = (Mathf.PerlinNoise(3.1f, t * 0.3f) - 0.5f) * 0.6f;
            _head.localRotation = Quaternion.Euler(_pitch + swayPitch, _yaw + swayYaw, _roll);
        }

        void Look(Vector3 worldPoint) { var p = worldPoint; _lookAt = () => p; }
        void Look(Transform t) { if (t != null) _lookAt = () => t ? t.position : Vector3.forward; }
        void LookDir(float yaw, float pitchUp) { _lookAt = null; _targetYaw = yaw; _targetPitch = -pitchUp; }
        bool OnTarget(float degrees = 2.5f)
        {
            return Mathf.Abs(Mathf.DeltaAngle(_yaw, _targetYaw)) < degrees && Mathf.Abs(Mathf.DeltaAngle(_pitch, _targetPitch)) < degrees;
        }

        void Mark(string name)
        {
            Marks.Add(new KeyValuePair<float, string>(Time.time, name));
            Debug.Log("[Space Math Rescue] Demo: " + name);
        }

        // ------------------------------------------------------------------ touch (same path as a real phone tap)

        static void Touch(UnityEngine.InputSystem.TouchPhase phase)
        {
            var ts = Touchscreen.current;
            if (ts == null) return;
            InputSystem.QueueStateEvent(ts, new TouchState
            {
                touchId = 7,
                phase = phase,
                position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f),
                pressure = 1f
            });
        }

        // A tap does exactly what TriggerInteract does on a real tap: SendMessage("Interact") to the object
        // under the gaze. (Simulated touches are dropped by the Input System while the Game view isn't focused.)
        IEnumerator Tap()
        {
            var sel = CameraInteract.selected;
            if (sel != null) sel.SendMessage("Interact", SendMessageOptions.DontRequireReceiver);
            yield return null;
        }

        /// <summary>Holding the screen on a Hold object: keep looking at it for the hold time, then it fires.</summary>
        IEnumerator HoldTouch(float seconds)
        {
            var sel = CameraInteract.selected;
            float t = 0f;
            while (t < seconds && CameraInteract.selected == sel) { t += Time.deltaTime; yield return null; }
            if (sel != null && CameraInteract.selected == sel) sel.SendMessage("Interact", SendMessageOptions.DontRequireReceiver);
            yield return null;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Let Nova finish her sentence (as a child would listen), then a short pause.</summary>
        static IEnumerator Quiet(float max = 15f, float pause = 0.4f)
        {
            yield return null;
            yield return WaitFor(() => !SMRGuide.Speaking, max);
            yield return Wait(pause);
        }

        static IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }

        static IEnumerator WaitFor(System.Func<bool> cond, float timeout)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        static SMRButton FindButton(System.Func<SMRButton, bool> match)
        {
            foreach (var b in FindObjectsByType<SMRButton>(FindObjectsSortMode.None))
                if (b != null && b.isActiveAndEnabled && match(b)) return b;
            return null;
        }

        static SMRButton ButtonWithText(string contains)
        {
            return FindButton(b => b.label != null && b.label.text.ToUpperInvariant().Contains(contains.ToUpperInvariant()));
        }

        static Transform Board()
        {
            return SMRHud.I != null && SMRHud.I.Pivot != null ? SMRHud.I.Pivot.Find("MissionBoard") : null;
        }

        static Transform Nova()
        {
            return SMRGuide.I != null ? SMRGuide.I.transform.Find("Nova") : null;
        }

        /// <summary>Look away (so the button arms), then onto the button until it fires or disappears.</summary>
        IEnumerator DwellOn(SMRButton b, float timeout = 8f)
        {
            if (b == null) yield break;
            Vector3 p = b.transform.position;
            Look(p + Vector3.up * 0.9f);
            yield return Wait(0.6f);
            Look(b.transform);
            yield return WaitFor(() => b == null || !b.isActiveAndEnabled, timeout);
        }

        IEnumerator LookUntilSelected(Transform t, Interactive target, float timeout)
        {
            Look(t);
            yield return WaitFor(() => t == null || CameraInteract.selected == target, timeout);
        }

        // ------------------------------------------------------------------ the demo

        IEnumerator Run()
        {
            var game = SMRGame.I;
            Mark("start");
            LookDir(0f, 1f);

            // 1. intro splash in VR
            yield return WaitFor(() => SMRIntroSplash.Playing, 4f);
            yield return WaitFor(() => !SMRIntroSplash.Playing, 40f);
            Mark("title");

            // 2. title: say hello to Nova, glance at the board, pick a grade
            yield return WaitFor(() => ButtonWithText("GRADE " + demoGrade) != null, 60f);
            yield return Wait(0.6f);
            var nova = Nova();
            if (nova) { Look(nova); yield return Wait(4.5f); }
            var board = Board();
            if (board) { Look(board.position + Vector3.up * 0.3f); yield return Wait(2.2f); }
            yield return Quiet(14f);
            for (int tries = 0; tries < 4 && ButtonWithText("GRADE " + demoGrade) != null; tries++)
                yield return DwellOn(ButtonWithText("GRADE " + demoGrade));
            Mark("grade");

            // 3. briefing: look at the planet Nova points at, then READY
            yield return WaitFor(() => ButtonWithText("READY") != null, 60f);
            var world = SMRWorld.I;
            if (world != null && world.planets != null && game.planetIndex < world.planets.Length && world.planets[game.planetIndex] != null)
            {
                yield return Wait(1.2f);
                Look(world.planets[game.planetIndex]);
                yield return Wait(3.2f);
            }
            if (board) { Look(board.position); yield return Wait(1.6f); }
            yield return Quiet(12f);
            for (int tries = 0; tries < 4 && ButtonWithText("READY") != null; tries++)
                yield return DwellOn(ButtonWithText("READY"));
            Mark("storm");

            // 4. asteroid storm
            var storm = FindAnyObjectByType<AsteroidStorm>();
            if (storm != null && board) Look(board.position);
            for (int q = 0; q < game.asteroidQuestions && storm != null; q++)
            {
                yield return WaitFor(() => storm.QuestionOpen && CountAsteroids() >= 3, 60f);
                Mark("question " + (q + 1));
                if (board) Look(board.position + Vector3.up * 0.25f);
                yield return Wait(1.2f);   // read the question
                yield return Quiet(10f);   // ...and hear Nova read it
                if (q == 1)
                {
                    // one wrong try on the second question - shows the friendly feedback
                    var wrong = PickAsteroid(storm, false);
                    if (wrong != null)
                    {
                        yield return LookUntilSelected(wrong.transform, wrong, 6f);
                        yield return Wait(0.35f);
                        yield return Tap();
                        yield return Wait(0.6f);
                        yield return Quiet(5f, 0.6f);
                    }
                }
                var right = PickAsteroid(storm, true);
                if (right == null) continue;
                yield return LookUntilSelected(right.transform, right, 8f);
                yield return Wait(0.3f);
                yield return Tap();
                for (int tries = 0; tries < 3 && storm.QuestionOpen; tries++)
                {
                    yield return WaitFor(() => !storm.QuestionOpen, 2.5f);
                    if (!storm.QuestionOpen) break;
                    right = PickAsteroid(storm, true);           // missed (moved) - aim and tap again
                    if (right == null) break;
                    yield return LookUntilSelected(right.transform, right, 6f);
                    yield return Tap();
                }
                if (board) Look(board.position + Vector3.up * 0.25f);
                yield return Wait(0.8f);
            }

            // 5. crystal lab
            var lab = FindAnyObjectByType<CrystalLab>();
            yield return WaitFor(() => FindObjectsByType<NumberCrystal>(FindObjectsSortMode.None).Length > 0, 60f);
            Mark("lab");
            for (int r = 0; r < game.crystalRounds && lab != null; r++)
            {
                yield return WaitFor(() => lab.Target > 0 && !lab.RoundDone && FindObjectsByType<NumberCrystal>(FindObjectsSortMode.None).Length > 1, 60f);
                if (board) Look(board.position + Vector3.up * 0.2f);
                yield return Wait(1.4f);
                yield return Quiet(12f, 0.2f);
                var pick = PlanCrystals(lab.Target);
                foreach (var c in pick)
                {
                    if (c == null || c.Absorbed) continue;
                    yield return LookUntilSelected(c.transform, c.GetComponent<Interactive>(), 6f);
                    yield return Wait(0.3f);
                    yield return Tap();                       // grab
                    yield return Wait(0.35f);
                    Look(lab.TankMouthPoint);                 // carry it to the tank
                    yield return WaitFor(() => c == null || c.Absorbed, 6f);
                    yield return Wait(0.6f);
                    yield return Quiet(4f, 0.2f);
                }
                for (int extra = 0; extra < 4 && !lab.RoundDone; extra++)
                {
                    // something went wrong (crystals ejected) - plan again with what is left
                    yield return Wait(2.5f);
                    if (lab.RoundDone) break;
                    foreach (var c in PlanCrystals(lab.Target))
                    {
                        if (c == null || c.Absorbed) continue;
                        yield return LookUntilSelected(c.transform, c.GetComponent<Interactive>(), 6f);
                        yield return Tap();
                        yield return Wait(0.35f);
                        Look(lab.TankMouthPoint);
                        yield return WaitFor(() => c == null || c.Absorbed, 6f);
                        yield return Wait(1.1f);
                    }
                }
                if (board) Look(board.position + Vector3.up * 0.2f);
                yield return Wait(1.5f);
            }

            // 6. warp: look at the button and tilt the head
            yield return WaitFor(() => FindButton(b => b.interactModeOverride == InteractMode.Twist) != null, 60f);
            Mark("warp");
            var warpBtn = FindButton(b => b.interactModeOverride == InteractMode.Twist);
            if (board) { Look(board.position + Vector3.up * 0.2f); yield return Wait(1.6f); }
            yield return Quiet(10f, 0.2f);
            if (warpBtn != null)
            {
                yield return LookUntilSelected(warpBtn.transform, warpBtn, 6f);
                yield return Wait(0.5f);
                _targetRoll = -14f;
                yield return WaitFor(() => warpBtn == null, 5f);
                _targetRoll = 0f;
            }
            LookDir(0f, 4f);
            yield return Wait(4.5f);

            // 7. rescue: watch the pods, hold the beam on the right answer, watch the pups beam up
            var rescue = FindAnyObjectByType<RescueMission>();
            yield return WaitFor(() => FindButton(b => b.interactModeOverride == InteractMode.Hold) != null, 60f);
            Mark("rescue");
            if (rescue != null) { LookDir(0f, rescue.podPitch); yield return Wait(2.4f); }
            if (board) { Look(board.position + Vector3.up * 0.15f); yield return Wait(2.4f); }
            yield return Quiet(14f, 0.3f);
            var answer = rescue != null ? FindButton(b => b.interactModeOverride == InteractMode.Hold && b.value == rescue.CurrentAnswer) : null;
            if (answer != null)
            {
                Look(answer.transform.position + Vector3.up * 0.8f);
                yield return Wait(0.6f);
                yield return LookUntilSelected(answer.transform, answer, 6f);
                yield return Wait(0.3f);
                yield return HoldTouch(1.9f);
                for (int tries = 0; tries < 3 && answer != null && answer.isActiveAndEnabled; tries++)
                {
                    yield return LookUntilSelected(answer.transform, answer, 4f);
                    yield return HoldTouch(1.9f);
                }
            }
            if (rescue != null) LookDir(0f, rescue.podPitch + 2f);
            Mark("pups");
            yield return WaitFor(() => ButtonWithText("PLAY AGAIN") != null || ButtonWithText("NEXT") != null, 90f);

            // 8. victory party
            Mark("victory");
            if (board) Look(board.position + Vector3.up * 0.2f);
            yield return Wait(3.5f);
            LookDir(-45f, 6f); yield return Wait(3f);
            LookDir(45f, 6f); yield return Wait(3.2f);
            if (world != null) { Look(world.SunPosition); yield return Wait(2f); }
            yield return Quiet(10f, 1.5f);
            if (board) Look(board.position + Vector3.up * 0.2f);
            yield return Wait(3f);
            Mark("end");
            Finished = true;
        }

        static int CountAsteroids()
        {
            int n = 0;
            foreach (var a in FindObjectsByType<AnswerAsteroid>(FindObjectsSortMode.None)) if (a != null && a.isActiveAndEnabled) n++;
            return n;
        }

        static AnswerAsteroid PickAsteroid(AsteroidStorm storm, bool right)
        {
            AnswerAsteroid best = null;
            float bestAngle = 999f;
            foreach (var a in FindObjectsByType<AnswerAsteroid>(FindObjectsSortMode.None))
            {
                if (a == null || !a.isActiveAndEnabled) continue;
                if ((a.value == storm.CurrentAnswer) != right) continue;
                float ang = Vector3.Angle(Vector3.forward, a.transform.position);
                if (ang < bestAngle) { bestAngle = ang; best = a; }
            }
            return best;
        }

        /// <summary>Two crystals that make the target if possible (more otherwise).</summary>
        static List<NumberCrystal> PlanCrystals(int target)
        {
            var all = new List<NumberCrystal>();
            foreach (var c in FindObjectsByType<NumberCrystal>(FindObjectsSortMode.None)) if (c != null && !c.Absorbed) all.Add(c);
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    if (all[i].value + all[j].value == target) return new List<NumberCrystal> { all[i], all[j] };
            for (int i = 0; i < all.Count; i++)
                if (all[i].value == target) return new List<NumberCrystal> { all[i] };
            int n = all.Count;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                int sum = 0;
                var set = new List<NumberCrystal>();
                for (int k = 0; k < n; k++) if ((mask & (1 << k)) != 0) { sum += all[k].value; set.Add(all[k]); }
                if (sum == target) return set;
            }
            return all.Count > 0 ? new List<NumberCrystal> { all[0] } : all;
        }
    }
}
#endif
