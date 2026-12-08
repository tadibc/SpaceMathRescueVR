using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Phase 1 - ASTEROID STORM (Dangerous + Impossible in RIDE terms).
    /// A question appears on the board; numbered asteroids fly at the ship.
    /// Look at the right answer and TAP to blast it for fuel. Wrong rocks drift away,
    /// and after two misses the right one glows and a strategy hint appears.
    /// </summary>
    public class AsteroidStorm : MonoBehaviour
    {
        [Header("Spawning")]
        public float spawnDistance = 18f;
        public float shieldRadius = 4.8f;
        public float yawRange = 50f;
        public Vector2 pitchRange = new Vector2(-16f, 6f);
        public float asteroidSize = 2f;
        [Tooltip("Approach speed (m/s) per band: Cadet, Pilot, Commander")]
        public float[] speedByBand = { 0.75f, 1.0f, 1.3f };

        [Header("Fuel")]
        public float fuelPerQuestion = 0.125f;

        readonly List<AnswerAsteroid> _live = new List<AnswerAsteroid>();
        MathQuestion _q;
        bool _solved;

        /// <summary>Right answer of the question on the board (used by the demo-video autopilot).</summary>
        public int CurrentAnswer { get { return _q != null ? _q.answer : int.MinValue; } }
        /// <summary>A question is on the board and not answered yet.</summary>
        public bool QuestionOpen { get { return _q != null && !_solved; } }
        int _wrong;


        public IEnumerator Run(int questions)
        {
            var game = SMRGame.I;
            var hud = SMRHud.I;
            hud.SetTitle(SMRLoc.Get("ast_title"));
            hud.SetQuestion(SMRLoc.Get("get_ready"));
            hud.SetFeedback("", hud.good);
            hud.SetInfo(SMRLoc.Get("ast_intro"));
            SMRGuide.GoTo(NovaSpot.Storm);
            SMRGuide.SayKey("nova_asteroids");
            yield return new WaitForSeconds(3f);

            hud.SetBoardSeeThrough(true);   // see the asteroids through the board (only its background fades)
            for (int i = 0; i < questions; i++)
            {
                hud.SetTitle(SMRLoc.F("ast_title_n", i + 1, questions));
                _q = MathProblems.MakeQuestion(game.grade, game.Level);
                hud.SetQuestion(_q.text);
                hud.SetFeedback("", hud.good);
                hud.SetInfo(i == 0 ? SMRLoc.Get("ast_first") : "");
                SMRGuide.Say(_q.spoken, true);
                _solved = false;
                _wrong = 0;

                int n = game.band == Band.Cadet ? 3 : 4;
                List<int> choices = MathProblems.Choices(_q, n);
                for (int k = 0; k < choices.Count; k++)
                {
                    float yaw = Mathf.Lerp(-yawRange, yawRange, (k + 0.5f) / choices.Count) + Random.Range(-6f, 6f);
                    float pitch = Random.Range(pitchRange.x, pitchRange.y);
                    StartCoroutine(SpawnLater(choices[k], yaw, pitch, k * 0.4f));
                }

                while (!_solved) yield return null;
                yield return new WaitForSeconds(2.2f);
                ClearAll();
            }
            hud.SetBoardSeeThrough(false);
            hud.SetInfo("");
        }

        IEnumerator SpawnLater(int value, float yaw, float pitch, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 dir = SMRHud.Dir(yaw, pitch);
            float speed = speedByBand[Mathf.Clamp((int)SMRGame.I.band, 0, speedByBand.Length - 1)];
            var a = AnswerAsteroid.Create(this, value, dir * spawnDistance, -dir * speed, asteroidSize, MathProblems.Show(value, _q.style));
            _live.Add(a);
        }

        public void OnChosen(AnswerAsteroid a)
        {
            if (_solved || a == null || a.Dying) return;
            var hud = SMRHud.I;
            var world = SMRWorld.I;
            Color laser = new Color(0.3f, 0.95f, 1f, 1f);
            SMRFx.Laser(world.CannonLeft, a.transform.position, laser);
            SMRFx.Laser(world.CannonRight, a.transform.position, laser);
            SMRAudio.Laser();

            if (a.value == _q.answer)
            {
                _solved = true;
                SMRGame.I.RegisterCorrect(_wrong == 0);
                hud.SetQuestion(_q.solved);
                string praise = SMRLoc.Pick("praise");
                hud.SetFeedback(praise, hud.good);
                hud.SetInfo("");
                SMRGuide.Say(praise);
                SMRGuide.Happy();
                SMRFx.PopText(a.transform.position + Vector3.up * 1.4f, SMRLoc.Get("plus_fuel"), new Color(0.5f, 1f, 0.5f), 0.6f);
                a.Explode();
                SMRAudio.Correct();
                SMRGame.I.AddFuel(fuelPerQuestion);
                foreach (var other in _live) if (other && other != a) other.FlyAway();
            }
            else
            {
                _wrong++;
                SMRGame.I.RegisterMistake();
                SMRAudio.Wrong();
                a.Reject();
                hud.SetFeedback(SMRLoc.F("not_x", MathProblems.Show(a.value, _q.style)), hud.warn);
                if (_wrong < 2) SMRGuide.Say(SMRLoc.Pick("nova_try"));
                if (_wrong >= 2)
                {
                    hud.SetInfo(SMRLoc.F("hint", _q.hint));
                    SMRGuide.Say(SMRLoc.Get("nova_hint") + " " + _q.hint);
                    var right = _live.Find(o => o && !o.Dying && o.value == _q.answer);
                    if (right) SMRGuide.Point(right.transform.position);
                    foreach (var other in _live) if (other && !other.Dying && other.value == _q.answer) other.ShowHint();
                }
            }
        }

        public void OnShieldHit(AnswerAsteroid a)
        {
            SMRAudio.Shield();
            SMRFx.Explosion(a.transform.position, new Color(0.4f, 0.8f, 1f), 0.7f, 20);
            SMRHud.I.SetFeedback(SMRLoc.Get("shields"), new Color(0.5f, 0.85f, 1f), 2.5f);
            // come back in a free part of the sky, away from the other asteroids, so labels never overlap
            Vector3 dir = SMRHud.Dir(0f, 0f);
            float best = -1f;
            for (int t = 0; t < 12; t++)
            {
                Vector3 d = SMRHud.Dir(Random.Range(-yawRange, yawRange), Random.Range(pitchRange.x, pitchRange.y));
                float nearest = 180f;
                foreach (var o in _live)
                    if (o && o != a && !o.Dying) nearest = Mathf.Min(nearest, Vector3.Angle(d, o.transform.position));
                if (nearest > best) { best = nearest; dir = d; }
            }
            float speed = speedByBand[Mathf.Clamp((int)SMRGame.I.band, 0, speedByBand.Length - 1)];
            a.Respawn(dir * spawnDistance, -dir * speed);
        }

        void ClearAll()
        {
            foreach (var a in _live) if (a) Destroy(a.gameObject);
            _live.Clear();
        }

        public void Abort()
        {
            StopAllCoroutines();
            ClearAll();
            if (SMRHud.I) SMRHud.I.SetBoardSeeThrough(false);
        }
    }
}
