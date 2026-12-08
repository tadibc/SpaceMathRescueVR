using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Phase 2 - CRYSTAL FUEL LAB ("make the number", number bonds / composition).
    /// Number crystals float around you in zero-g (Impossible). Grab one (package Grabbable: TAP),
    /// look at the fuel tank to drop it in. Crystals must add up to exactly the target.
    /// Too much? The tank spits them back out - no penalty, just try again.
    /// </summary>
    public class CrystalLab : MonoBehaviour
    {
        [Header("Layout")]
        public Vector3 tankPosition = new Vector3(0f, -0.55f, 1.3f);
        public float crystalDistance = 2.3f;
        public Vector2 crystalYaw = new Vector2(20f, 55f);     // keeps the middle free for the board and tank
        public Vector2 crystalPitch = new Vector2(-6f, 5f);
        [Tooltip("How close (degrees) a held crystal must be to the tank to drop in")]
        public float absorbAngle = 14f;

        [Header("Fuel")]
        public float fuelPerRound = 0.25f;

        public Color[] crystalColors =
        {
            new Color(0.3f, 0.85f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.45f, 0.7f),
            new Color(0.4f, 1f, 0.55f), new Color(1f, 0.75f, 0.25f)
        };

        Transform _tank;
        TextMeshPro _targetText, _sumText;
        Transform _liquid;
        Material _liquidMat;
        readonly List<NumberCrystal> _crystals = new List<NumberCrystal>();
        readonly List<NumberCrystal> _inTank = new List<NumberCrystal>();
        readonly List<Material> _mats = new List<Material>();
        int _target, _sum, _mistakes;
        NumStyle _style = NumStyle.Int;

        /// <summary>A value as shown on crystals and the board (fractions, decimals, euros...).</summary>
        string S(int v) { return MathProblems.Show(v, _style); }
        bool _done, _busy;

        Vector3 TankMouth { get { return tankPosition + Vector3.up * 0.25f; } }

        /// <summary>Number to make and where crystals go in (used by the demo-video autopilot).</summary>
        public int Target { get { return _target; } }
        public bool RoundDone { get { return _done; } }
        public Vector3 TankMouthPoint { get { return TankMouth; } }

        public IEnumerator Run(int rounds)
        {
            var game = SMRGame.I;
            var hud = SMRHud.I;
            NumberCrystal.Held = null;
            BuildTank();
            _tank.gameObject.SetActive(true);

            hud.SetTitle(SMRLoc.Get("lab_title"));
            hud.SetQuestion(SMRLoc.Get("make_number"));
            hud.SetFeedback("", hud.good);
            hud.SetInfo(SMRLoc.Get("lab_intro"));
            SMRGuide.GoTo(NovaSpot.Lab);
            SMRGuide.SayKey("nova_crystals");
            SMRGuide.Point(tankPosition, 3f);
            yield return new WaitForSeconds(3f);

            for (int r = 0; r < rounds; r++)
            {
                var round = MathProblems.MakeCrystalRound(game.grade, game.Level);
                _target = round.target;
                _style = round.style;
                _sum = 0;
                _mistakes = 0;
                _inTank.Clear();
                _done = false;
                _busy = false;

                hud.SetTitle(SMRLoc.F("lab_title_n", r + 1, rounds));
                hud.SetQuestion(SMRLoc.F("make_x", S(_target)));
                hud.SetFeedback("", hud.good);
                hud.SetInfo(r == 0 ? SMRLoc.F("find_add", S(_target)) : "");
                SMRGuide.Say(SMRLoc.F("make_x", S(_target)), true);
                UpdateTank();
                Spawn(round.crystals);

                while (!_done) yield return null;
                yield return new WaitForSeconds(2.6f);
                ClearCrystals();
            }

            hud.SetInfo("");
            _tank.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ crystals

        void Spawn(List<int> values)
        {
            ClearCrystals();
            int n = values.Count;
            int left = (n + 1) / 2;
            int right = n - left;
            for (int i = 0; i < n; i++)
            {
                bool isLeft = i < left;
                int idx = isLeft ? i : i - left;
                int count = isLeft ? left : right;
                float t = count <= 1 ? 0.5f : idx / (float)(count - 1);
                float yaw = Mathf.Lerp(crystalYaw.x, crystalYaw.y, t) * (isLeft ? -1f : 1f);
                float pitch = Mathf.Lerp(crystalPitch.x, crystalPitch.y, (i % 2 == 0) ? 0.25f : 0.85f);
                Vector3 home = SMRHud.Dir(yaw, pitch) * crystalDistance;

                var mat = SMRArt.I.CloneTinted(SMRArt.I.crystal, crystalColors[i % crystalColors.Length]);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", crystalColors[i % crystalColors.Length] * 0.7f);
                _mats.Add(mat);
                var c = NumberCrystal.Create(transform, values[i], home, mat, S(values[i]));
                _crystals.Add(c);
                SMRFx.Explosion(home, crystalColors[i % crystalColors.Length], 0.3f, 12);
            }
            // crystals never bump into each other
            for (int a = 0; a < _crystals.Count; a++)
                for (int b = a + 1; b < _crystals.Count; b++)
                    Physics.IgnoreCollision(_crystals[a].GetComponent<Collider>(), _crystals[b].GetComponent<Collider>());
        }

        void ClearCrystals()
        {
            foreach (var c in _crystals)
                if (c)
                {
                    c.ForceRelease();
                    Destroy(c.gameObject);
                }
            _crystals.Clear();
            _inTank.Clear();
            foreach (var m in _mats) if (m) Destroy(m);
            _mats.Clear();
            NumberCrystal.Held = null;
        }

        void Update()
        {
            if (_tank == null || !_tank.gameObject.activeSelf || _done || _busy) return;
            var held = NumberCrystal.Held;
            if (held == null || held.Absorbed) return;
            var cam = SMRUtil.Cam;
            if (cam == null) return;
            float ang = Vector3.Angle(TankMouth - cam.position, held.transform.position - cam.position);
            if (ang < absorbAngle)
            {
                _busy = true;
                var c = held;
                SMRAudio.Pop();
                c.Absorb(TankMouth, () => OnAbsorbed(c));
            }
        }

        void OnAbsorbed(NumberCrystal c)
        {
            var hud = SMRHud.I;
            _inTank.Add(c);
            _sum += c.value;
            UpdateTank();
            SMRFx.Explosion(TankMouth, new Color(0.4f, 1f, 0.6f), 0.35f, 15);

            if (_sum == _target)
            {
                _done = true;
                SMRGame.I.RegisterCorrect(_mistakes == 0);
                SMRAudio.Correct();
                hud.SetQuestion(Expression() + " = " + S(_target));
                hud.SetFeedback(SMRLoc.F("made_x", S(_target)), hud.good);
                hud.SetInfo(_inTank.Count >= 2 && SMRGame.I.band != Band.Cadet ? SMRLoc.F("another_way", S(_target)) : "");
                SMRGuide.Say(SMRLoc.F("made_x", S(_target)));
                SMRGuide.Happy();
                SMRGame.I.AddFuel(fuelPerRound);
                SMRFx.PopText(tankPosition + Vector3.up * 0.7f, SMRLoc.Get("plus_fuel"), new Color(0.5f, 1f, 0.5f), 0.18f);
                foreach (var other in _crystals)
                    if (other && !other.Absorbed) SMRFx.Explosion(other.transform.position, Color.white, 0.25f, 8);
                return;
            }

            if (_sum > _target)
            {
                Mistake();
                SMRAudio.Wrong();
                hud.SetFeedback(SMRLoc.F("too_much", S(_sum), S(_target)), hud.warn);
                SMRGuide.SayKey("nova_too_much");
                StartCoroutine(EjectAll());
                return;
            }

            int need = _target - _sum;
            if (!MathProblems.CanMake(RemainingValues(), need))
            {
                Mistake();
                SMRAudio.Wrong();
                hud.SetFeedback(SMRLoc.F("no_crystals", S(need)), hud.warn);
                SMRGuide.Say(SMRLoc.F("no_crystals", S(need)));
                StartCoroutine(EjectAll());
                return;
            }

            if (SMRGame.I.band == Band.Commander)
                hud.SetFeedback(SMRLoc.F("thats_howmany", S(_sum), S(_target)), new Color(0.6f, 0.9f, 1f));
            else
                hud.SetFeedback(SMRLoc.F("thats_need", S(_sum), S(need)), new Color(0.6f, 0.9f, 1f));
            SMRGuide.Say(SMRGame.I.band == Band.Commander ? SMRLoc.F("thats_howmany", S(_sum), S(_target)) : SMRLoc.F("thats_need", S(_sum), S(need)));
            _busy = false;
        }

        void Mistake()
        {
            _mistakes++;
            SMRGame.I.RegisterMistake();
            if (_mistakes >= 2)
            {
                var all = new List<int>();
                foreach (var c in _crystals) if (c) all.Add(c.value);
                var sol = FindSolution(all, _target);
                if (sol != null && sol.Count > 0)
                {
                    SMRHud.I.SetInfo(SMRLoc.F("lab_hint", S(sol[0]), S(_target)));
                    SMRGuide.Say(SMRLoc.Get("nova_hint") + " " + SMRLoc.F("lab_hint", S(sol[0]), S(_target)), true);
                }
            }
        }

        IEnumerator EjectAll()
        {
            yield return new WaitForSeconds(1.8f);
            foreach (var c in _inTank) if (c) c.Eject(TankMouth);
            _inTank.Clear();
            _sum = 0;
            UpdateTank();
            SMRHud.I.SetFeedback(SMRLoc.Get("try_again"), new Color(0.6f, 0.9f, 1f));
            yield return new WaitForSeconds(0.5f);
            _busy = false;
        }

        List<int> RemainingValues()
        {
            var list = new List<int>();
            foreach (var c in _crystals) if (c && !c.Absorbed) list.Add(c.value);
            return list;
        }

        static List<int> FindSolution(List<int> values, int target)
        {
            int n = values.Count;
            List<int> best = null;
            for (int mask = 1; mask < (1 << n); mask++)
            {
                int s = 0;
                var pick = new List<int>();
                for (int i = 0; i < n; i++)
                    if ((mask & (1 << i)) != 0) { s += values[i]; pick.Add(values[i]); }
                if (s == target && (best == null || pick.Count < best.Count)) best = pick;
            }
            return best;
        }

        string Expression()
        {
            if (_inTank.Count == 0) return "0";
            var sb = new StringBuilder();
            for (int i = 0; i < _inTank.Count; i++)
            {
                if (i > 0) sb.Append(" + ");
                sb.Append(S(_inTank[i].value));
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ tank

        void BuildTank()
        {
            if (_tank != null) return;
            var art = SMRArt.I;
            _tank = new GameObject("FuelTank").transform;
            _tank.SetParent(transform, false);
            _tank.position = tankPosition;

            SMRUtil.Prim(PrimitiveType.Cylinder, _tank, art.metal, new Vector3(0f, -0.2f, 0f), new Vector3(0.42f, 0.04f, 0.42f));
            SMRUtil.Prim(PrimitiveType.Cylinder, _tank, art.glowBlue, new Vector3(0f, 0.23f, 0f), new Vector3(0.4f, 0.015f, 0.4f));

            var glass = SMRUtil.Prim(PrimitiveType.Cylinder, _tank, null, new Vector3(0f, 0.01f, 0f), new Vector3(0.36f, 0.21f, 0.36f));
            var gm = new Material(art.halo);
            gm.color = new Color(0.5f, 0.9f, 1f, 0.22f);
            glass.GetComponent<Renderer>().sharedMaterial = gm;

            var liquid = SMRUtil.Prim(PrimitiveType.Cylinder, _tank, null, new Vector3(0f, -0.19f, 0f), new Vector3(0.3f, 0.001f, 0.3f));
            _liquidMat = new Material(art.glowGreen);
            liquid.GetComponent<Renderer>().sharedMaterial = _liquidMat;
            _liquid = liquid.transform;

            var labels = new GameObject("Labels").transform;
            labels.SetParent(_tank, false);
            labels.localPosition = Vector3.zero;
            labels.gameObject.AddComponent<Billboard>();
            _targetText = SMRUtil.Text(labels, "", 0.09f, new Color(1f, 0.9f, 0.4f), new Vector3(0f, 0.36f, 0f), 1.2f);
            _sumText = SMRUtil.Text(labels, "", 0.07f, Color.white, new Vector3(0f, -0.3f, -0.25f), 1.4f);
        }

        void UpdateTank()
        {
            if (_tank == null) return;
            _targetText.text = SMRLoc.F("tank_make", S(_target));
            _sumText.text = _inTank.Count == 0 ? SMRLoc.Get("tank_empty") : Expression() + " = " + S(_sum);
            float f = _target > 0 ? Mathf.Clamp01(_sum / (float)_target) : 0f;
            float h = Mathf.Max(0.001f, 0.2f * f);
            _liquid.localScale = new Vector3(0.3f, h, 0.3f);
            _liquid.localPosition = new Vector3(0f, -0.2f + h, 0f);
            Color c = _sum > _target ? new Color(1f, 0.35f, 0.3f) : new Color(0.35f, 1f, 0.5f);
            if (_liquidMat.HasProperty("_BaseColor")) _liquidMat.SetColor("_BaseColor", c);
            if (_liquidMat.HasProperty("_EmissionColor")) _liquidMat.SetColor("_EmissionColor", c * 0.8f);
        }

        public void Abort()
        {
            StopAllCoroutines();
            ClearCrystals();
            if (_tank) _tank.gameObject.SetActive(false);
        }
    }
}
