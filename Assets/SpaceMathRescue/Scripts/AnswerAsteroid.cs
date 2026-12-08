using System.Collections;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// A numbered asteroid flying towards the ship. Look at it and TAP (InteractMode.Press).
    /// The number label always faces you and grows with distance so it stays readable on a phone.
    /// </summary>
    public class AnswerAsteroid : Interactive
    {
        public int value;
        public AsteroidStorm storm;
        public Vector3 velocity;
        public bool Dying { get; private set; }

        Transform _model;
        Transform _label;
        TextMeshPro _text;
        GameObject _halo;
        Vector3 _spinAxis;
        float _spinSpeed;
        float _wobble;
        float _baseScale = 1f;
        float _size = 2f;

        public static AnswerAsteroid Create(AsteroidStorm storm, int value, Vector3 position, Vector3 velocity, float size, string labelText = null)
        {
            var art = SMRArt.I;
            var go = new GameObject("Asteroid_" + value);
            go.transform.position = position;
            var a = go.AddComponent<AnswerAsteroid>();
            a.interactModeOverride = InteractMode.Press;
            a.storm = storm;
            a.value = value;
            a.velocity = velocity;

            var model = new GameObject("Model").transform;
            model.SetParent(go.transform, false);
            if (art.asteroidModels != null && art.asteroidModels.Length > 0)
            {
                var prefab = art.asteroidModels[Random.Range(0, art.asteroidModels.Length)];
                if (prefab != null) SMRUtil.Model(prefab, model, size);
                else SMRUtil.Prim(PrimitiveType.Sphere, model, art.rock, Vector3.zero, new Vector3(size, size * 0.8f, size * 0.9f));
            }
            else SMRUtil.Prim(PrimitiveType.Sphere, model, art.rock, Vector3.zero, new Vector3(size, size * 0.8f, size * 0.9f));
            a._model = model;

            // generous collider = easier to aim at for small heads
            var col = go.AddComponent<SphereCollider>();
            col.radius = size * 0.75f;

            var label = new GameObject("Label").transform;
            label.SetParent(go.transform, false);
            a._label = label;
            string shown = labelText ?? value.ToString();
            a._text = SMRUtil.Text(label, shown, shown.Length > 5 ? 0.75f : shown.Length > 3 ? 0.88f : 1f, Color.white, Vector3.zero, 4.5f);
            label.gameObject.AddComponent<Billboard>();

            a._size = size;
            a._spinAxis = Random.onUnitSphere;
            a._spinSpeed = Random.Range(15f, 45f);
            a._wobble = Random.value * 10f;
            return a;
        }

        void Update()
        {
            if (!Dying)
            {
                Vector3 side = Vector3.Cross(velocity.normalized, Vector3.up) * Mathf.Sin(Time.time * 0.9f + _wobble) * 0.25f;
                // fly in quickly, then drift slowly when close so there is time to read and think
                float shield = storm != null ? storm.shieldRadius : 3f;
                float slow = Mathf.Clamp((transform.position.magnitude - shield) / 6f, 0.3f, 1f);
                transform.position += (velocity + side) * (slow * Time.deltaTime);
                if (storm != null && transform.position.magnitude < storm.shieldRadius) storm.OnShieldHit(this);
            }
            if (_model) _model.Rotate(_spinAxis, _spinSpeed * Time.deltaTime, Space.World);
        }

        void LateUpdate()
        {
            var cam = SMRUtil.Cam;
            if (cam == null || _label == null) return;
            Vector3 toCam = cam.position - transform.position;
            float dist = toCam.magnitude;
            // keep the number in front of the rock, and roughly the same apparent size
            float offset = Mathf.Min(_size * 0.8f + 0.2f, dist * 0.6f);
            _label.position = transform.position + toCam.normalized * offset;
            float h = Mathf.Clamp((dist - offset) * 0.085f, 0.3f, 1.4f) * _baseScale;
            _label.localScale = Vector3.one * h;
        }

        public new void Interact()
        {
            if (Dying || storm == null) return;
            storm.OnChosen(this);
        }

        public void ShowHint()
        {
            if (_halo != null || SMRArt.I == null) return;
            _halo = SMRUtil.Prim(PrimitiveType.Sphere, transform, null, Vector3.zero, Vector3.one * 2.8f);
            _halo.name = "HintHalo";
            var m = new Material(SMRArt.I.halo);
            m.color = new Color(1f, 0.85f, 0.2f, 0.28f);
            _halo.GetComponent<Renderer>().sharedMaterial = m;
            StartCoroutine(PulseHalo());
            if (_text) _text.color = new Color(1f, 0.9f, 0.3f);
        }

        IEnumerator PulseHalo()
        {
            while (_halo != null)
            {
                float s = 2.6f + Mathf.Sin(Time.time * 5f) * 0.35f;
                _halo.transform.localScale = Vector3.one * s;
                yield return null;
            }
        }

        void Die()
        {
            Dying = true;
            var col = GetComponent<Collider>();
            if (col) col.enabled = false;
        }

        public void Explode()
        {
            Die();
            SMRFx.Explosion(transform.position, new Color(1f, 0.6f, 0.15f), 1.6f, 50);
            SMRFx.Explosion(transform.position, new Color(0.4f, 0.9f, 1f), 1.0f, 20);
            SMRAudio.Boom();
            Destroy(gameObject);
        }

        /// <summary>Wrong answer: shake, go red, drift away.</summary>
        public void Reject()
        {
            Die();
            StartCoroutine(RejectCo());
        }

        IEnumerator RejectCo()
        {
            if (_text) _text.color = new Color(1f, 0.35f, 0.3f);
            Vector3 start = transform.position;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                transform.position = start + Random.insideUnitSphere * 0.18f;
                yield return null;
            }
            yield return FlyAwayCo(1.4f);
        }

        public void FlyAway()
        {
            if (Dying) return;
            Die();
            StartCoroutine(FlyAwayCo(1.2f));
        }

        IEnumerator FlyAwayCo(float time)
        {
            Vector3 away = transform.position.normalized * 9f + Random.insideUnitSphere * 2f;
            Vector3 startScale = transform.localScale;
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                transform.position += away * Time.deltaTime;
                transform.localScale = startScale * (1f - k);
                yield return null;
            }
            Destroy(gameObject);
        }

        /// <summary>Asteroid bounced off the shield - send it back out to try again.</summary>
        public void Respawn(Vector3 position, Vector3 newVelocity)
        {
            transform.position = position;
            velocity = newVelocity;
        }
    }
}
