using System.Collections;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Explosions, lasers, tractor beams, pop-up text and the warp fade. All built in code.</summary>
    public class SMRFx : MonoBehaviour
    {
        public static SMRFx I;

        Renderer _fadeSphere;
        Material _fadeMat;

        void Awake()
        {
            I = this;
        }

        // ---------------- particles ----------------

        public static void Explosion(Vector3 pos, Color color, float size = 1f, int count = 40)
        {
            var go = new GameObject("FX_Explosion");
            go.SetActive(false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * size, 5f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f * size, 0.4f * size);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count + 10;
            main.playOnAwake = true;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.2f * size;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            var r = go.GetComponent<ParticleSystemRenderer>();
            if (SMRArt.I != null) r.sharedMaterial = SMRArt.I.particle;
            go.SetActive(true);
        }

        public static void Confetti(Vector3 pos, float size = 1f)
        {
            Color[] cols = { new Color(1f, 0.3f, 0.4f), new Color(0.3f, 0.9f, 1f), new Color(1f, 0.85f, 0.2f), new Color(0.5f, 1f, 0.4f), new Color(0.8f, 0.5f, 1f) };
            foreach (var c in cols) Explosion(pos + Random.insideUnitSphere * 0.3f * size, c, size, 25);
        }

        // ---------------- lines ----------------

        public static LineRenderer Line(Color color, float width)
        {
            var go = new GameObject("FX_Line");
            var lr = go.AddComponent<LineRenderer>();
            if (SMRArt.I != null) lr.sharedMaterial = SMRArt.I.beam;
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.numCapVertices = 4;
            lr.startWidth = width;
            lr.endWidth = width * 0.6f;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        public static void Laser(Vector3 from, Vector3 to, Color color, float width = 0.07f, float time = 0.3f)
        {
            if (I != null) I.StartCoroutine(I.LaserCo(from, to, color, width, time));
        }

        IEnumerator LaserCo(Vector3 from, Vector3 to, Color color, float width, float time)
        {
            var lr = Line(color, width);
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            float t = 0f;
            while (t < time)
            {
                float a = 1f - t / time;
                var c = new Color(color.r, color.g, color.b, a);
                lr.startColor = c;
                lr.endColor = c;
                t += Time.deltaTime;
                yield return null;
            }
            Destroy(lr.gameObject);
        }

        // ---------------- text ----------------

        public static void PopText(Vector3 pos, string text, Color color, float height = 0.35f, float duration = 1.4f)
        {
            if (I != null) I.StartCoroutine(I.PopCo(pos, text, color, height, duration));
        }

        IEnumerator PopCo(Vector3 pos, string text, Color color, float height, float duration)
        {
            var root = new GameObject("FX_Pop");
            root.transform.position = pos;
            var tmp = SMRUtil.Text(root.transform, text, height, color, Vector3.zero, 8f);
            root.AddComponent<Billboard>();
            float t = 0f;
            while (t < duration)
            {
                root.transform.position = pos + Vector3.up * (t * 0.45f);
                var c = color;
                c.a = 1f - Mathf.Clamp01((t - duration * 0.6f) / (duration * 0.4f));
                tmp.color = c;
                t += Time.deltaTime;
                yield return null;
            }
            Destroy(root);
        }

        // ---------------- screen fade (sphere around the head) ----------------

        void EnsureFade()
        {
            if (_fadeSphere != null) return;
            var cam = SMRUtil.Cam;
            if (cam == null || SMRArt.I == null) return;
            var go = SMRUtil.Prim(PrimitiveType.Sphere, cam, null, Vector3.zero, Vector3.one * 0.6f);
            go.name = "FX_FadeSphere";
            _fadeSphere = go.GetComponent<Renderer>();
            _fadeMat = new Material(SMRArt.I.fade);
            _fadeSphere.sharedMaterial = _fadeMat;
            _fadeSphere.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetFade(new Color(0, 0, 0, 0));
        }

        void SetFade(Color c)
        {
            _fadeMat.color = c;
            _fadeSphere.enabled = c.a > 0.001f;
        }

        public static IEnumerator Fade(Color color, float toAlpha, float time)
        {
            if (I == null) yield break;
            I.EnsureFade();
            if (I._fadeMat == null) yield break;
            float from = I._fadeMat.color.a;
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                var c = color;
                c.a = Mathf.Lerp(from, toAlpha, Mathf.Clamp01(t / time));
                I.SetFade(c);
                yield return null;
            }
            var end = color;
            end.a = toAlpha;
            I.SetFade(end);
        }
    }
}
