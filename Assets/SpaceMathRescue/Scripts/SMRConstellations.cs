using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Real constellations drawn in your sky from star-catalogue positions (right ascension / declination):
    /// the Big Dipper (Otava), Orion and Cassiopeia. Stars twinkle, lines glow softly, names follow the
    /// chosen language. Nova can ask you to count the Big Dipper's seven stars (CountStars).
    /// Each figure keeps its true shape and size; it is just turned to face you somewhere in the sky.
    /// </summary>
    public class SMRConstellations : MonoBehaviour
    {
        [System.Serializable]
        public class Figure
        {
            public string nameKey;
            public float yaw, pitch;          // where in your sky it is shown
            public float[] raHours, decDeg;   // the stars
            public float[] magnitude;         // brightness (smaller = brighter)
            public int[] lines;               // pairs of star indices
        }

        public float distance = 110f;
        public float starSize = 2.6f;
        public Color starColor = new Color(1.4f, 1.45f, 1.7f, 1f);
        public Color lineColor = new Color(0.45f, 0.75f, 1f, 0.35f);
        public Color labelColor = new Color(0.65f, 0.85f, 1f);
        public float skyTurnDegreesPerSecond = 0.25f;

        public List<Figure> figures = new List<Figure>
        {
            new Figure
            {
                nameKey = "c_dipper", yaw = -18f, pitch = 44f,
                // Dubhe, Merak, Phecda, Megrez, Alioth, Mizar, Alkaid
                raHours = new[] { 11.062f, 11.031f, 11.897f, 12.257f, 12.900f, 13.399f, 13.792f },
                decDeg = new[] { 61.75f, 56.38f, 53.69f, 57.03f, 55.96f, 54.93f, 49.31f },
                magnitude = new[] { 1.8f, 2.3f, 2.4f, 3.3f, 1.8f, 2.2f, 1.9f },
                lines = new[] { 0, 1, 1, 2, 2, 3, 3, 0, 3, 4, 4, 5, 5, 6 }
            },
            new Figure
            {
                nameKey = "c_orion", yaw = -150f, pitch = 18f,
                // Betelgeuse, Bellatrix, Alnitak, Alnilam, Mintaka, Saiph, Rigel, Meissa
                raHours = new[] { 5.919f, 5.418f, 5.679f, 5.604f, 5.533f, 5.796f, 5.242f, 5.585f },
                decDeg = new[] { 7.41f, 6.35f, -1.94f, -1.20f, -0.30f, -9.67f, -8.20f, 9.93f },
                magnitude = new[] { 0.5f, 1.6f, 1.8f, 1.7f, 2.2f, 2.1f, 0.1f, 3.4f },
                lines = new[] { 7, 0, 7, 1, 0, 1, 0, 2, 1, 4, 2, 3, 3, 4, 2, 5, 4, 6, 5, 6 }
            },
            new Figure
            {
                nameKey = "c_cassiopeia", yaw = 150f, pitch = 38f,
                // Caph, Schedar, Gamma Cas (Navi), Ruchbah, Segin
                raHours = new[] { 0.153f, 0.675f, 0.945f, 1.430f, 1.907f },
                decDeg = new[] { 59.15f, 56.54f, 60.72f, 60.24f, 63.67f },
                magnitude = new[] { 2.3f, 2.2f, 2.4f, 2.7f, 3.4f },
                lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4 }
            },
        };

        class Built
        {
            public Figure fig;
            public Transform root;
            public List<Transform> stars = new List<Transform>();
            public List<float> sizes = new List<float>();
            public TextMeshPro label;
        }

        readonly List<Built> _built = new List<Built>();
        Transform _sky;
        Material _starMat, _lineMat;
        float _boost = 1f;

        void Start()
        {
            var art = SMRArt.I;
            if (art == null) return;
            _starMat = new Material(art.particle) { color = starColor, renderQueue = 2950 };   // behind the mission board
            _lineMat = new Material(art.beam) { renderQueue = 2950 };
            _sky = new GameObject("Sky").transform;
            _sky.SetParent(transform, false);
            foreach (var f in figures) _built.Add(Build(f, art));
            SMRLoc.Changed += Relabel;
        }

        void OnDestroy() { SMRLoc.Changed -= Relabel; }

        void Relabel()
        {
            foreach (var b in _built) if (b.label) b.label.text = SMRLoc.Get(b.fig.nameKey);
        }

        /// <summary>World position of a constellation star (for Nova to point at).</summary>
        public Vector3 StarPosition(int figure, int star)
        {
            if (figure < 0 || figure >= _built.Count || star < 0 || star >= _built[figure].stars.Count) return Vector3.up * 50f;
            return _built[figure].stars[star].position;
        }

        public Vector3 FigureCenter(int figure)
        {
            if (figure < 0 || figure >= _built.Count) return Vector3.up * 50f;
            return _built[figure].root.position;
        }

        Built Build(Figure f, SMRArt art)
        {
            var b = new Built { fig = f };
            b.root = new GameObject("Constellation_" + f.nameKey).transform;
            b.root.SetParent(_sky, false);
            b.root.position = SMRHud.Dir(f.yaw, f.pitch) * distance;
            b.root.rotation = Quaternion.LookRotation(b.root.position.normalized, Vector3.up);

            // gnomonic projection around the figure's centre keeps the real shape
            int n = f.raHours.Length;
            Vector3 c = Vector3.zero;
            var dirs = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                dirs[i] = Celestial(f.raHours[i], f.decDeg[i]);
                c += dirs[i];
            }
            c.Normalize();
            // seen from inside the sky with north up, east is on the LEFT and west on the right
            Vector3 west = Vector3.Cross(Vector3.up, c).normalized;
            Vector3 north = Vector3.Cross(c, west).normalized;
            var local = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = dirs[i] / Vector3.Dot(dirs[i], c);
                float x = Vector3.Dot(d, west);
                float y = Vector3.Dot(d, north);
                local[i] = new Vector3(x, y, 0f) * distance;
            }

            for (int i = 0; i < n; i++)
            {
                float mag = (f.magnitude != null && i < f.magnitude.Length) ? f.magnitude[i] : 2f;
                float size = starSize * Mathf.Lerp(1.5f, 0.7f, Mathf.InverseLerp(0f, 3.5f, mag));
                var s = SMRUtil.Prim(PrimitiveType.Quad, b.root, _starMat, local[i], Vector3.one * size);
                s.name = "Star" + i;
                s.transform.localRotation = Quaternion.identity;
                b.stars.Add(s.transform);
                b.sizes.Add(size);
            }

            if (f.lines != null)
            {
                for (int k = 0; k + 1 < f.lines.Length; k += 2)
                {
                    var lr = SMRFx.Line(lineColor, 0.35f);
                    if (lr == null) break;
                    lr.useWorldSpace = false;
                    lr.sharedMaterial = _lineMat;
                    lr.transform.SetParent(b.root, false);
                    lr.positionCount = 2;
                    lr.SetPosition(0, local[f.lines[k]]);
                    lr.SetPosition(1, local[f.lines[k + 1]]);
                }
            }

            float minY = float.MaxValue;
            foreach (var p in local) minY = Mathf.Min(minY, p.y);
            Vector3 mid = Vector3.zero;
            foreach (var p in local) mid += p;
            mid /= n;
            b.label = SMRUtil.Text(b.root, SMRLoc.Get(f.nameKey), 4.2f, labelColor, new Vector3(mid.x, minY - 6f, 0f), 60f);
            b.label.transform.localRotation = Quaternion.identity;
            return b;
        }

        /// <summary>Unit vector for a star at (RA, Dec) - Y is celestial north.</summary>
        static Vector3 Celestial(float raHours, float decDeg)
        {
            float ra = raHours * 15f * Mathf.Deg2Rad, dec = decDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(dec) * Mathf.Cos(ra), Mathf.Sin(dec), Mathf.Cos(dec) * Mathf.Sin(ra));
        }

        void Update()
        {
            if (_sky) _sky.Rotate(0f, skyTurnDegreesPerSecond * Time.deltaTime, 0f, Space.World);
            float t = Time.time;
            for (int f = 0; f < _built.Count; f++)
            {
                var b = _built[f];
                for (int i = 0; i < b.stars.Count; i++)
                {
                    if (b.stars[i] == null) continue;
                    float tw = 0.8f + Mathf.PerlinNoise(t * 2.2f + i * 3.1f, f * 7.7f) * 0.45f;
                    b.stars[i].localScale = Vector3.one * b.sizes[i] * tw * _boost;
                }
            }
        }

        /// <summary>Counts the Big Dipper's stars one by one with numbers and rising notes.</summary>
        public IEnumerator CountStars(int figure = 0)
        {
            if (figure >= _built.Count) yield break;
            var b = _built[figure];
            var labels = new List<GameObject>();
            for (int i = 0; i < b.stars.Count; i++)
            {
                var star = b.stars[i];
                SMRAudio.Count(i);
                SMRGuide.Point(star.position, 1.2f);
                var num = SMRUtil.Text(b.root, (i + 1).ToString(), 5f, new Color(1f, 0.9f, 0.35f), star.localPosition + new Vector3(0f, 4.5f, 0f), 10f);
                num.transform.localRotation = Quaternion.identity;
                labels.Add(num.gameObject);
                float t = 0f;
                float baseSize = b.sizes[i];
                while (t < 0.6f)
                {
                    t += Time.deltaTime;
                    b.sizes[i] = baseSize * (1f + Mathf.Sin(t / 0.6f * Mathf.PI) * 1.2f);
                    yield return null;
                }
                b.sizes[i] = baseSize;
            }
            yield return new WaitForSeconds(2.5f);
            foreach (var l in labels) if (l) Destroy(l);
        }
    }
}
