using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Phase 4 - RESCUE (Rare / Impossible: floating next to an alien planet).
    /// Space pups wait in pods arranged in dice / ten-frame patterns so kids can count, skip-count
    /// (equal groups = multiplication) or share fairly (division).
    /// Answer by HOLDING the screen on a number (package Hold interaction = "charging the tractor beam").
    /// The beam then pulls each pod into the rescue rocket while the count goes up: 4... 8... 12!
    /// </summary>
    public class RescueMission : MonoBehaviour
    {
        [Header("Pods")]
        public float podDistance = 6.2f;
        public float podSpread = 16f;
        public float podPitch = -5f;
        public float podSize = 1.25f;
        public float pupSpacing = 0.32f;
        public float pupSize = 0.27f;

        [Header("Loose pups (sharing / division)")]
        public float looseDistance = 4.6f;
        public float loosePitch = -16f;

        [Header("Answer buttons")]
        public float answerDistance = 2.6f;
        public float answerPitch = -26f;
        public float answerSpread = 22f;
        public Vector2 answerSize = new Vector2(0.56f, 0.32f);

        class Pod
        {
            public Transform root;
            public int size;
            public readonly List<Transform> pups = new List<Transform>();
        }

        readonly List<Pod> _pods = new List<Pod>();
        readonly List<Transform> _loose = new List<Transform>();
        readonly List<SMRButton> _answers = new List<SMRButton>();
        RescueRound _r;
        bool _correct;

        /// <summary>Right answer of the rescue question (used by the demo-video autopilot).</summary>
        public int CurrentAnswer { get { return _r != null ? _r.answer : int.MinValue; } }
        int _wrong;

        public IEnumerator Run(string planetName)
        {
            var game = SMRGame.I;
            var hud = SMRHud.I;
            _r = MathProblems.MakeRescueRound(game.grade, game.Level);
            _correct = false;
            _wrong = 0;

            hud.SetTitle(SMRLoc.F("rescue_title", planetName.ToUpper()));
            hud.SetQuestion(SMRLoc.Get("pups_found"));
            hud.SetFeedback("", hud.good);
            hud.SetInfo(SMRLoc.Get("waiting_pods"));
            SMRGuide.GoTo(NovaSpot.Rescue);
            SMRGuide.SayKey("nova_rescue");
            BuildPods(_r);
            yield return new WaitForSeconds(3f);

            hud.SetQuestion(_r.question);
            hud.SetInfo(_r.story + "\n" + SMRLoc.Get("hold_beam"));
            SMRGuide.Say(_r.spoken, true);

            var choices = MathProblems.RescueChoices(_r, 3);
            for (int i = 0; i < choices.Count; i++)
            {
                float yaw = (i - (choices.Count - 1) * 0.5f) * answerSpread;
                Vector3 pos = SMRHud.Dir(yaw, answerPitch) * answerDistance;
                var b = SMRButton.Create(transform, pos, answerSize, choices[i].ToString(), 0.2f,
                    new Color(0.1f, 0.35f, 0.75f, 0.92f), InteractMode.Hold, OnAnswer);
                b.value = choices[i];
                b.transform.localRotation = Quaternion.LookRotation(pos);
                _answers.Add(b);
            }

            while (!_correct) yield return null;

            foreach (var b in _answers) if (b) Destroy(b.gameObject);
            _answers.Clear();

            if (_r.Deals) yield return DealPups();
            yield return BeamUp();

            game.AddPups(_r.Total);
            hud.SetQuestion(_r.solved);
            hud.SetFeedback(SMRLoc.F("all_safe", _r.Total), hud.good);
            SMRGuide.Say(SMRLoc.F("all_safe", _r.Total));
            SMRGuide.Happy();
            hud.SetInfo("");
            SMRAudio.Fanfare();
            SMRFx.Confetti(SMRWorld.I.BeamTarget, 1.2f);
            yield return new WaitForSeconds(3f);
            Cleanup();
        }

        void OnAnswer(SMRButton b)
        {
            if (_correct) return;
            var hud = SMRHud.I;
            if (b.value == _r.answer)
            {
                _correct = true;
                SMRGame.I.RegisterCorrect(_wrong == 0);
                SMRAudio.Correct();
                hud.SetFeedback(SMRLoc.Get("correct_beam"), hud.good);
                hud.SetInfo(_r.Deals ? SMRLoc.Get("watch_share") : SMRLoc.Get("count_along"));
                SMRGuide.Say(SMRLoc.Get("correct_beam") + " " + (_r.Deals ? SMRLoc.Get("watch_share") : SMRLoc.Get("count_along")));
                return;
            }
            _wrong++;
            SMRGame.I.RegisterMistake();
            SMRAudio.Wrong();
            b.Interactable = false;
            hud.SetFeedback(SMRLoc.F("not_count", b.value), hud.warn);
            if (_wrong < 2) SMRGuide.Say(SMRLoc.F("not_count", b.value));
            if (_wrong >= 2)
            {
                hud.SetInfo(SMRLoc.F("hint", _r.hint));
                SMRGuide.Say(SMRLoc.Get("nova_hint") + " " + _r.hint);
                foreach (var a in _answers) if (a && a.value == _r.answer) a.SetHighlight(true);
            }
        }

        // ------------------------------------------------------------------ building

        void BuildPods(RescueRound r)
        {
            Cleanup();
            var art = SMRArt.I;
            int n = r.groupSizes.Length;
            for (int i = 0; i < n; i++)
            {
                float yaw = (i - (n - 1) * 0.5f) * podSpread;
                Vector3 pos = SMRHud.Dir(yaw, podPitch) * podDistance;
                var pod = new Pod { size = r.groupSizes[i] };
                pod.root = new GameObject("Pod_" + i).transform;
                pod.root.SetParent(transform, false);
                pod.root.position = pos;
                pod.root.rotation = Quaternion.LookRotation(pos);

                var plate = SMRUtil.Prim(PrimitiveType.Cylinder, pod.root, art.metalDark, new Vector3(0f, 0f, 0.2f), new Vector3(podSize, 0.04f, podSize));
                plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var rim = SMRUtil.Prim(PrimitiveType.Cylinder, pod.root, art.glowBlue, new Vector3(0f, 0f, 0.23f), new Vector3(podSize + 0.12f, 0.02f, podSize + 0.12f));
                rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var bubble = SMRUtil.Prim(PrimitiveType.Sphere, pod.root, null, new Vector3(0f, 0f, 0.05f), new Vector3(podSize * 1.02f, podSize * 1.02f, 0.5f));
                var bm = new Material(art.halo);
                bm.color = new Color(0.5f, 0.9f, 1f, 0.12f);
                bubble.GetComponent<Renderer>().sharedMaterial = bm;

                if (!r.Deals)
                {
                    var pattern = SMRUtil.Pattern(pod.size);
                    for (int k = 0; k < pattern.Length; k++)
                    {
                        var p = SMRUtil.MakePup(pod.root, new Vector3(pattern[k].x * pupSpacing, pattern[k].y * pupSpacing, -0.1f), pupSize, (i + k) % 3 == 0);
                        pod.pups.Add(p.transform);
                    }
                }
                _pods.Add(pod);
                pod.root.localScale = Vector3.one * 0.01f;
                StartCoroutine(PopIn(pod.root, 0.15f * i));
            }

            if (r.Deals)
            {
                int total = r.Total;
                int perRow = 10;
                int rows = Mathf.CeilToInt(total / (float)perRow);
                var center = SMRHud.Dir(0f, loosePitch) * looseDistance;
                var cloud = new GameObject("LoosePups").transform;
                cloud.SetParent(transform, false);
                cloud.position = center;
                cloud.rotation = Quaternion.LookRotation(center);
                const float sp = 0.26f;
                var area = SMRUtil.Prim(PrimitiveType.Quad, cloud, null, new Vector3(0f, 0f, 0.15f),
                    new Vector3(Mathf.Min(perRow, total) * sp + 0.35f, rows * sp + 0.25f, 1f));
                area.name = "WaitingArea";
                var am = new Material(SMRArt.I.panel);
                am.color = new Color(0.3f, 0.8f, 1f, 0.18f);
                area.GetComponent<Renderer>().sharedMaterial = am;
                for (int k = 0; k < total; k++)
                {
                    int row = k / perRow, col = k % perRow;
                    int inRow = Mathf.Min(perRow, total - row * perRow);
                    float x = (col - (inRow - 1) * 0.5f) * sp + (col >= 5 ? 0.1f : 0f) - (inRow > 5 ? 0.05f : 0f);
                    float y = ((rows - 1) * 0.5f - row) * sp;
                    var p = SMRUtil.MakePup(cloud, new Vector3(x, y, 0f), 0.2f, k % 2 == 0);
                    _loose.Add(p.transform);
                }
            }
        }

        IEnumerator PopIn(Transform t, float delay)
        {
            yield return new WaitForSeconds(delay);
            SMRAudio.Pop();
            float k = 0f;
            while (k < 1f && t != null)
            {
                k += Time.deltaTime / 0.4f;
                float s = Mathf.Clamp01(k);
                t.localScale = Vector3.one * (s + Mathf.Sin(s * Mathf.PI) * 0.25f);
                yield return null;
            }
            if (t) t.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ animations

        /// <summary>Division: deal the pups out one at a time, round-robin, like dealing cards.</summary>
        IEnumerator DealPups()
        {
            var hud = SMRHud.I;
            int pods = _pods.Count;
            int each = _r.Each;
            var pattern = SMRUtil.Pattern(each);
            hud.SetInfo(SMRLoc.Get("sharing"));
            for (int k = 0; k < _loose.Count; k++)
            {
                var pup = _loose[k];
                if (!pup) continue;
                var pod = _pods[k % pods];
                int slot = k / pods;
                var bob = pup.GetComponent<Bob>();
                if (bob) Destroy(bob);
                pup.SetParent(pod.root, true);
                Vector3 target = new Vector3(pattern[slot].x * pupSpacing, pattern[slot].y * pupSpacing, -0.1f);
                Vector3 start = pup.localPosition;
                Vector3 startScale = pup.localScale;
                Vector3 endScale = Vector3.one * pupSize;
                float t = 0f;
                SMRAudio.Count(slot);
                while (t < 1f)
                {
                    t += Time.deltaTime / 0.22f;
                    float e = Mathf.Clamp01(t);
                    pup.localPosition = Vector3.Lerp(start, target, e) + Vector3.back * Mathf.Sin(e * Mathf.PI) * 0.4f;
                    pup.localScale = Vector3.Lerp(startScale, endScale, e);
                    pup.localRotation = Quaternion.identity;
                    yield return null;
                }
                pod.pups.Add(pup);
                if ((k + 1) % pods == 0)
                {
                    hud.SetFeedback(SMRLoc.F("n_each_progress", (k + 1) / pods), new Color(0.6f, 0.9f, 1f));
                    yield return new WaitForSeconds(0.25f);
                }
            }
            _loose.Clear();
            var waiting = transform.Find("LoosePups");
            if (waiting) waiting.gameObject.SetActive(false);
            foreach (var pod in _pods)
                SMRUtil.Text(pod.root, each.ToString(), 0.34f, new Color(1f, 0.9f, 0.3f), new Vector3(podSize * 0.5f + 0.1f, podSize * 0.35f, -0.1f), 1f);
            hud.SetFeedback(SMRLoc.F("n_each", each), hud.good);
            yield return new WaitForSeconds(1.6f);
            if (_r.op == Op.FractionOf)
            {
                // light up the pods the question was about and say how many pups they hold
                for (int i = 0; i < _r.parts && i < _pods.Count; i++)
                {
                    SMRFx.Explosion(_pods[i].root.position, new Color(1f, 0.9f, 0.3f), 0.5f, 14);
                    SMRAudio.Count(i);
                    yield return new WaitForSeconds(0.35f);
                }
                hud.SetFeedback(SMRLoc.F("k_pods", _r.parts, _r.answer), hud.good);
                SMRGuide.Say(SMRLoc.F("k_pods", _r.parts, _r.answer));
                yield return new WaitForSeconds(1.8f);
            }
        }

        /// <summary>Tractor-beam every pod into the rocket while skip-counting out loud on the board.</summary>
        IEnumerator BeamUp()
        {
            var hud = SMRHud.I;
            Vector3 dest = SMRWorld.I.BeamTarget;
            int running = 0;
            var sb = new StringBuilder();
            for (int i = 0; i < _pods.Count; i++)
            {
                var pod = _pods[i];
                var beam = SMRFx.Line(new Color(0.5f, 1f, 0.6f, 0.65f), 0.25f);
                SMRAudio.Beam();
                Vector3 start = pod.root.position;
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / 1.0f;
                    float e = Mathf.Clamp01(t);
                    pod.root.position = Vector3.Lerp(start, dest, e * e);
                    pod.root.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, e * e);
                    beam.SetPosition(0, dest);
                    beam.SetPosition(1, pod.root.position);
                    yield return null;
                }
                Destroy(beam.gameObject);
                running += pod.size;
                if (sb.Length > 0) sb.Append("... ");
                sb.Append(running);
                hud.SetQuestion(sb.ToString());
                SMRAudio.Count(i * 2);
                SMRFx.PopText(dest + Vector3.up * 1.2f, "+" + pod.size, new Color(0.6f, 1f, 0.6f), 0.5f);
                SMRFx.Explosion(dest, new Color(0.5f, 1f, 0.6f), 0.5f, 15);
                Destroy(pod.root.gameObject);
                yield return new WaitForSeconds(0.25f);
            }
            _pods.Clear();
            yield return new WaitForSeconds(0.6f);
        }

        void Cleanup()
        {
            foreach (var p in _pods) if (p.root) Destroy(p.root.gameObject);
            _pods.Clear();
            foreach (var l in _loose) if (l) Destroy(l.gameObject);
            _loose.Clear();
            var cloud = transform.Find("LoosePups");
            if (cloud) Destroy(cloud.gameObject);
            foreach (var b in _answers) if (b) Destroy(b.gameObject);
            _answers.Clear();
        }

        public void Abort()
        {
            StopAllCoroutines();
            Cleanup();
        }
    }
}
