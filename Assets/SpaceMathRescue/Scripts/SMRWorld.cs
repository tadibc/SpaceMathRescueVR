using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// The space around you: destination planets, the escort rescue rocket, drifting asteroids,
    /// the star field and the warp effect.
    /// </summary>
    public class SMRWorld : MonoBehaviour
    {
        public static SMRWorld I;

        [Header("Planets (one per mission, in order)")]
        public Transform[] planets;
        public string[] planetNames = { "Mars", "Jupiter", "Saturn" };
        [Tooltip("Language keys for the names (SMRLoc). Leave empty to use planetNames as they are.")]
        public string[] planetKeys = { "p_mars", "p_jupiter", "p_saturn" };
        [Tooltip("Where the next planet waits before the warp (direction x distance)")]
        public Vector3 farDirection = new Vector3(-0.8f, 0.35f, 1f);
        public float farDistance = 320f;
        public float farSize = 28f;
        [Tooltip("Where the planet is after the warp")]
        public Vector3 nearDirection = new Vector3(-0.15f, 0.12f, 1f);
        public float nearDistance = 75f;
        public float nearSize = 60f;

        [Header("Escort rocket (pods are beamed into it)")]
        public Transform escortShip;
        public Vector3 escortPosition = new Vector3(9f, -1.8f, 6.5f);

        [Header("Galaxy sky (equirectangular / HDRI skyboxes)")]
        public Material titleSky;
        [Tooltip("One sky per mission - each planet sits in a different part of the galaxy")]
        public Material[] missionSkies;
        public float skyTurnDegreesPerSecond = 0.25f;

        [Header("Sun and the victory eclipse")]
        public Transform sun;
        public Transform sunHalo;
        public Transform eclipseMoon;

        [Header("Effects")]
        public ParticleSystem warpStreaks;
        public Transform starField;
        public int decorAsteroids = 10;

        readonly List<Transform> _decor = new List<Transform>();
        readonly List<Vector3> _decorDrift = new List<Vector3>();
        int _current = -1;
        float _warpFactor;
        Material _skyInstance;
        float _skyRotation;

        public int PlanetCount { get { return planets != null ? planets.Length : 0; } }

        public Vector3 BeamTarget
        {
            get { return escortShip != null ? escortShip.position + Vector3.up * 0.4f : escortPosition; }
        }

        public Vector3 CannonLeft { get { return new Vector3(-0.95f, -0.62f, 1.5f); } }
        public Vector3 CannonRight { get { return new Vector3(0.95f, -0.62f, 1.5f); } }

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            if (planets != null)
                foreach (var p in planets) if (p) p.gameObject.SetActive(false);
            if (warpStreaks) warpStreaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SpawnDecor();
            if (eclipseMoon) eclipseMoon.gameObject.SetActive(false);
            SetSky(-1);
        }

        /// <summary>-1 = title sky, otherwise the sky of that mission.</summary>
        public void SetSky(int mission)
        {
            Material src = titleSky;
            if (mission >= 0 && missionSkies != null && missionSkies.Length > 0)
                src = missionSkies[mission % missionSkies.Length];
            if (src == null) return;
            if (_skyInstance != null) Destroy(_skyInstance);
            _skyInstance = new Material(src);   // a copy, so turning it never changes the asset
            RenderSettings.skybox = _skyInstance;
            var cam = SMRUtil.Cam ? SMRUtil.Cam.GetComponent<Camera>() : null;
            if (cam) cam.clearFlags = CameraClearFlags.Skybox;
        }

        public string PlanetName(int i)
        {
            if (planetKeys != null && i >= 0 && i < planetKeys.Length && !string.IsNullOrEmpty(planetKeys[i])) return SMRLoc.Get(planetKeys[i]);
            if (planetNames != null && i >= 0 && i < planetNames.Length) return planetNames[i];
            return SMRLoc.F("planet_x", i + 1);
        }

        // ------------------------------------------------------------------ planets

        public void ShowPlanet(int index, bool near)
        {
            if (planets == null) return;
            for (int i = 0; i < planets.Length; i++)
                if (planets[i]) planets[i].gameObject.SetActive(i == index);
            _current = index;
            if (!near) SetSky(index);
            if (index < 0 || index >= planets.Length || planets[index] == null) return;
            PlacePlanet(planets[index], near ? 1f : 0f);
        }

        void PlacePlanet(Transform p, float k)
        {
            Vector3 far = farDirection.normalized * farDistance;
            Vector3 near = nearDirection.normalized * nearDistance;
            p.position = Vector3.Lerp(far, near, k);
            p.localScale = Vector3.one * Mathf.Lerp(farSize, nearSize, k);
        }

        // ------------------------------------------------------------------ warp

        public IEnumerator Warp()
        {
            SMRAudio.Warp();
            if (warpStreaks) warpStreaks.Play();
            Transform planet = (_current >= 0 && planets != null && _current < planets.Length) ? planets[_current] : null;
            StartCoroutine(SMRFx.Fade(new Color(0.05f, 0.05f, 0.2f), 0.55f, 0.6f));
            float t = 0f, dur = 2.6f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float eased = k * k * (3f - 2f * k);
                _warpFactor = Mathf.Sin(k * Mathf.PI);
                if (planet) PlacePlanet(planet, eased);
                if (escortShip) escortShip.position = escortPosition + Vector3.forward * Mathf.Sin(k * Mathf.PI) * 1.5f;
                yield return null;
            }
            _warpFactor = 0f;
            if (warpStreaks) warpStreaks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (planet) PlacePlanet(planet, 1f);
            ScatterDecor();
            yield return SMRFx.Fade(new Color(0.05f, 0.05f, 0.2f), 0f, 0.6f);
        }

        // ------------------------------------------------------------------ decor asteroids

        void SpawnDecor()
        {
            var art = SMRArt.I;
            if (art == null) return;
            for (int i = 0; i < decorAsteroids; i++)
            {
                var root = new GameObject("DecorAsteroid").transform;
                root.SetParent(transform, false);
                if (art.asteroidModels != null && art.asteroidModels.Length > 0 && art.asteroidModels[i % art.asteroidModels.Length] != null)
                    SMRUtil.Model(art.asteroidModels[i % art.asteroidModels.Length], root, 1f);
                else
                    SMRUtil.Prim(PrimitiveType.Sphere, root, art.rock, Vector3.zero, new Vector3(1f, 0.75f, 0.9f));
                var spin = root.gameObject.AddComponent<Spin>();
                spin.degreesPerSecond = Random.insideUnitSphere * 25f;
                _decor.Add(root);
                _decorDrift.Add(Vector3.zero);
            }
            ScatterDecor();
        }

        void ScatterDecor()
        {
            for (int i = 0; i < _decor.Count; i++)
            {
                float yaw = Random.Range(-170f, 170f);
                float pitch = Random.Range(-35f, 35f);
                float dist = Random.Range(35f, 80f);
                _decor[i].position = SMRHud.Dir(yaw, pitch) * dist;
                _decor[i].localScale = Vector3.one * Random.Range(2f, 6f);
                _decorDrift[i] = Random.insideUnitSphere * 0.4f;
            }
        }

        void Update()
        {
            for (int i = 0; i < _decor.Count; i++)
            {
                var d = _decor[i];
                if (!d) continue;
                d.position += (_decorDrift[i] + Vector3.back * (_warpFactor * 60f)) * Time.deltaTime;
            }
            if (escortShip && _warpFactor <= 0f)
            {
                escortShip.position = escortPosition + new Vector3(0f, Mathf.Sin(Time.time * 0.8f) * 0.25f, 0f);
                escortShip.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.6f) * 4f);
            }
            if (starField) starField.Rotate(0f, 0.3f * Time.deltaTime, 0f, Space.World);
            if (_skyInstance != null && _skyInstance.HasProperty("_Rotation"))
            {
                _skyRotation = Mathf.Repeat(_skyRotation - skyTurnDegreesPerSecond * Time.deltaTime, 360f);
                _skyInstance.SetFloat("_Rotation", _skyRotation);
            }
        }

        // ------------------------------------------------------------------ eclipse (a rare sky event for the victory)

        public Vector3 SunPosition { get { return sun ? sun.position : SMRHud.Dir(55f, 30f) * 300f; } }

        Vector3 _haloSize;
        Color _ambientSky;
        bool _eclipsing;

        /// <summary>Puts the sky back to normal if an eclipse is stopped half way.</summary>
        public void EndEclipse()
        {
            if (!_eclipsing) return;
            _eclipsing = false;
            if (sunHalo) sunHalo.localScale = _haloSize;
            RenderSettings.ambientSkyColor = _ambientSky;
            if (eclipseMoon) eclipseMoon.gameObject.SetActive(false);
        }

        public IEnumerator Eclipse(float seconds = 9f)
        {
            if (!sun || !eclipseMoon) yield break;
            EndEclipse();
            Vector3 sunPos = sun.position;
            float r = sun.lossyScale.x * 1.15f;
            Vector3 toSun = sunPos.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toSun).normalized;
            Vector3 up = Vector3.Cross(toSun, side).normalized;
            // the moon passes just in front of the sun, a little closer to us
            Vector3 center = sunPos * 0.85f;
            float moonSize = sun.lossyScale.x * 0.85f * 1.03f;
            eclipseMoon.localScale = Vector3.one * moonSize;
            eclipseMoon.gameObject.SetActive(true);
            Vector3 haloSize = sunHalo ? sunHalo.localScale : Vector3.one;
            Color ambientSky = RenderSettings.ambientSkyColor;
            _haloSize = haloSize;
            _ambientSky = ambientSky;
            _eclipsing = true;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = t / seconds;
                float x = Mathf.Lerp(-2.4f, 2.4f, k);
                eclipseMoon.position = center + side * x * r + up * x * 0.12f * r;
                float cover = Mathf.Clamp01(1f - Mathf.Abs(x) / 1.9f);
                if (sunHalo) sunHalo.localScale = haloSize * (1f + cover * 0.9f);
                RenderSettings.ambientSkyColor = Color.Lerp(ambientSky, ambientSky * 0.45f, cover);
                yield return null;
            }
            EndEclipse();
        }
    }
}
