using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// A slowly turning ring of tumbling rocks around the whole scene, drawn as one particle system
    /// (one draw call, a few thousand low-poly triangles - fine for phones).
    /// The builder assigns the rock mesh and material to the ParticleSystemRenderer.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class AsteroidBelt : MonoBehaviour
    {
        public int count = 380;
        public float radius = 85f;
        public float width = 14f;
        public float thickness = 3f;
        public Vector2 sizeRange = new Vector2(0.6f, 3.2f);
        public float turnDegreesPerSecond = 1.2f;
        public Color colorA = new Color(0.62f, 0.55f, 0.5f);
        public Color colorB = new Color(0.55f, 0.48f, 0.7f);
        [Tooltip("Leave a gap in front of the player so asteroids never hide the mission board (degrees either side of forward)")]
        public float frontGap = 0f;

        ParticleSystem _ps;

        void Start()
        {
            _ps = GetComponent<ParticleSystem>();
            var main = _ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 1e6f;
            main.startSpeed = 0f;
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startRotation3D = true;
            var em = _ps.emission;
            em.enabled = false;
            var rot = _ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            rot.y = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

            var rng = new System.Random(1234);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                if (frontGap > 0f)
                {
                    float deg = Mathf.DeltaAngle(0f, 90f - a * Mathf.Rad2Deg);
                    if (Mathf.Abs(deg) < frontGap) continue;
                }
                float r = radius + ((float)rng.NextDouble() - 0.5f) * width;
                float y = ((float)rng.NextDouble() - 0.5f) * thickness;
                var ep = new ParticleSystem.EmitParams
                {
                    position = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r),
                    rotation3D = new Vector3((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f),
                    startSize = Mathf.Lerp(sizeRange.x, sizeRange.y, Mathf.Pow((float)rng.NextDouble(), 2.2f)),
                    startColor = Color.Lerp(colorA, colorB, (float)rng.NextDouble()),
                    startLifetime = 1e6f,
                    velocity = Vector3.zero,
                    applyShapeToPosition = false
                };
                _ps.Emit(ep, 1);
            }
        }

        void Update()
        {
            transform.Rotate(0f, turnDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
