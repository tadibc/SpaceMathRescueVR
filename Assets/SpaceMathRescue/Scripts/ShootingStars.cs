using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Shooting stars now and then, a meteor shower every so often (many from one point in the sky),
    /// and a slow comet with a long glowing tail that crosses the sky.
    /// </summary>
    public class ShootingStars : MonoBehaviour
    {
        public float skyDistance = 160f;
        public Vector2 singleEvery = new Vector2(3f, 7f);
        public Vector2 showerEvery = new Vector2(35f, 60f);
        public int showerCount = 9;
        public float cometCrossSeconds = 45f;
        public Vector2 cometPauseSeconds = new Vector2(10f, 25f);
        public Color starColor = new Color(0.8f, 0.9f, 1f);
        public Color cometColor = new Color(0.55f, 0.95f, 1f);

        readonly List<TrailRenderer> _pool = new List<TrailRenderer>();
        Material _trailMat, _headMat;

        void Start()
        {
            var art = SMRArt.I;
            if (art == null) { enabled = false; return; }
            // drawn before the see-through mission board, so trails never paint over the text
            _trailMat = new Material(art.beam) { renderQueue = 2950 };
            _headMat = new Material(art.particle) { renderQueue = 2950 };
            StartCoroutine(Singles());
            StartCoroutine(Showers());
            StartCoroutine(Comets());
        }

        TrailRenderer Get()
        {
            foreach (var t in _pool) if (!t.gameObject.activeSelf) return t;
            var go = new GameObject("ShootingStar");
            go.transform.SetParent(transform, false);
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = _trailMat;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.numCapVertices = 2;
            tr.minVertexDistance = 1f;
            _pool.Add(tr);
            return tr;
        }

        static Gradient Fade(Color c)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c, 0.3f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.3f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        IEnumerator Fly(Vector3 from, Vector3 dir, float speed, float life, float width, float trailTime, Color c)
        {
            var tr = Get();
            tr.Clear();
            tr.time = trailTime;
            tr.widthMultiplier = width;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.colorGradient = Fade(c);
            tr.transform.position = from;
            tr.gameObject.SetActive(true);
            tr.Clear();
            float t = 0f;
            while (t < life)
            {
                t += Time.deltaTime;
                tr.transform.position += dir * speed * Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(trailTime);
            tr.gameObject.SetActive(false);
        }

        Vector3 SkyPoint(float pitchMin, float pitchMax)
        {
            return SMRHud.Dir(Random.Range(-180f, 180f), Random.Range(pitchMin, pitchMax)) * skyDistance;
        }

        IEnumerator Singles()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(singleEvery.x, singleEvery.y));
                Vector3 p = SkyPoint(5f, 60f);
                Vector3 dir = Vector3.Cross(p.normalized, Random.onUnitSphere).normalized;
                dir = (dir + Vector3.down * 0.4f).normalized;
                StartCoroutine(Fly(p, dir, Random.Range(70f, 110f), Random.Range(0.5f, 0.9f), 0.9f, 0.35f, starColor));
            }
        }

        IEnumerator Showers()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(showerEvery.x, showerEvery.y));
                Vector3 radiant = SkyPoint(25f, 55f);
                for (int i = 0; i < showerCount; i++)
                {
                    Vector3 spread = Random.insideUnitSphere * 25f;
                    Vector3 start = radiant + spread;
                    Vector3 dir = (spread.normalized + Vector3.down * 0.5f).normalized;
                    var c = Color.Lerp(starColor, new Color(1f, 0.6f, 0.9f), Random.value * 0.6f);
                    StartCoroutine(Fly(start, dir, Random.Range(60f, 100f), Random.Range(0.6f, 1.1f), 1.1f, 0.45f, c));
                    yield return new WaitForSeconds(Random.Range(0.08f, 0.35f));
                }
            }
        }

        IEnumerator Comets()
        {
            // the comet: a glowing head with a long tail, slowly crossing the sky
            var head = new GameObject("Comet");
            head.transform.SetParent(transform, false);
            var quad = SMRUtil.Prim(PrimitiveType.Quad, head.transform, _headMat, Vector3.zero, Vector3.one * 7f);
            quad.AddComponent<Billboard>();
            var r = quad.GetComponent<Renderer>();
            var m = new Material(_headMat);
            m.color = new Color(cometColor.r * 1.6f, cometColor.g * 1.6f, cometColor.b * 1.6f, 1f);
            r.sharedMaterial = m;
            var tr = head.AddComponent<TrailRenderer>();
            tr.sharedMaterial = _trailMat;
            tr.time = 9f;
            tr.widthMultiplier = 5f;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.colorGradient = Fade(cometColor);
            tr.minVertexDistance = 2f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            head.SetActive(false);

            yield return new WaitForSeconds(8f);
            while (true)
            {
                float yaw = Random.Range(-180f, 180f);
                Vector3 a = SMRHud.Dir(yaw, Random.Range(15f, 40f)) * (skyDistance * 1.1f);
                Vector3 b = SMRHud.Dir(yaw + Random.Range(70f, 110f) * (Random.value < 0.5f ? 1f : -1f), Random.Range(10f, 45f)) * (skyDistance * 1.1f);
                head.transform.position = a;
                tr.Clear();
                head.SetActive(true);
                tr.Clear();
                float t = 0f;
                while (t < cometCrossSeconds)
                {
                    t += Time.deltaTime;
                    head.transform.position = Vector3.Slerp(a, b, t / cometCrossSeconds);
                    yield return null;
                }
                yield return new WaitForSeconds(tr.time);
                head.SetActive(false);
                yield return new WaitForSeconds(Random.Range(cometPauseSeconds.x, cometPauseSeconds.y));
            }
        }
    }
}
