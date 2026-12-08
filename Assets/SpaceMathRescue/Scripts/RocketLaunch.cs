using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// A rocket that blasts off from far below, speeds up into the sky and then comes round again.
    /// Put a flame (particle system or glow) as a child; it is switched on during the burn.
    /// </summary>
    public class RocketLaunch : MonoBehaviour
    {
        public Vector3 start = new Vector3(30f, -40f, 60f);
        public Vector3 direction = new Vector3(-0.15f, 1f, 0.2f);
        public float acceleration = 3f;
        public float maxDistance = 160f;
        public Vector2 waitBetween = new Vector2(6f, 14f);
        public float spinSpeed = 40f;
        public GameObject flame;

        float _speed, _wait, _travel;
        bool _flying;

        void Start() { Restart(Random.Range(1f, 4f)); }

        void Restart(float wait)
        {
            _wait = wait;
            _flying = false;
            _speed = 0f;
            _travel = 0f;
            transform.position = start;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            SetVisible(false);
        }

        void SetVisible(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
            if (flame) flame.SetActive(on);
        }

        void Update()
        {
            if (!_flying)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f) { _flying = true; SetVisible(true); }
                return;
            }
            _speed += acceleration * Time.deltaTime;
            float step = _speed * Time.deltaTime;
            _travel += step;
            transform.position += direction.normalized * step;
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
            if (_travel > maxDistance) Restart(Random.Range(waitBetween.x, waitBetween.y));
        }
    }
}
