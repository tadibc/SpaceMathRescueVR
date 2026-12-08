using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Blinking navigation light (scales the glow on and off).</summary>
    public class Blink : MonoBehaviour
    {
        public float period = 1.4f;
        [Range(0.05f, 0.95f)] public float onFraction = 0.25f;
        public float phase;
        Vector3 _size;

        void Start() { _size = transform.localScale; if (phase == 0f) phase = Random.value * period; }

        void Update()
        {
            float k = Mathf.Repeat(Time.time + phase, period) / period;
            transform.localScale = k < onFraction ? _size : _size * 0.25f;
        }
    }
}
