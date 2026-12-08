using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Gentle floating motion.</summary>
    public class Bob : MonoBehaviour
    {
        public float amplitude = 0.05f;
        public float speed = 1.5f;
        Vector3 _base;
        float _phase;
        bool _started;

        void Start() { Rebase(); _phase = Random.value * 10f; }

        void Update()
        {
            transform.localPosition = _base + Vector3.up * Mathf.Sin((Time.time + _phase) * speed) * amplitude;
        }

        public void Rebase() { _base = transform.localPosition; _started = true; }

        public bool Started { get { return _started; } }
    }
}
