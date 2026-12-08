using System.Collections;
using TMPro;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// A floating fuel crystal with a number on it. It uses the package's <see cref="Grabbable"/>
    /// (tap to grab - it follows your gaze - tap again to let go). This component sits next to it,
    /// mirrors the grab state (both receive the same SendMessage("Interact")) and floats the crystal
    /// back to its spot when you let go somewhere else.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class NumberCrystal : MonoBehaviour
    {
        public static NumberCrystal Held;

        public int value;
        public Vector3 home;
        public bool Absorbed { get; private set; }

        Rigidbody _rb;
        Grabbable _grab;
        Transform _gem;
        TextMeshPro _text;
        Collider _col;

        public static NumberCrystal Create(Transform parent, int value, Vector3 home, Material mat, string labelText = null)
        {
            var go = new GameObject("Crystal_" + value);
            go.transform.SetParent(parent, false);
            go.transform.position = home;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.linearDamping = 4f;
            rb.angularDamping = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation;

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.3f;

            // the package's grab interaction - Press mode = tap to grab / tap to drop
            var g = go.AddComponent<Grabbable>();
            g.useGravity = false;
            g.interactModeOverride = InteractMode.Press;

            var c = go.AddComponent<NumberCrystal>();
            c.value = value;
            c.home = home;
            c._rb = rb;
            c._grab = g;
            c._col = col;

            var gem = SMRUtil.Prim(PrimitiveType.Cube, go.transform, mat, Vector3.zero, Vector3.one * 0.26f);
            gem.name = "Gem";
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            c._gem = gem.transform;
            var gem2 = SMRUtil.Prim(PrimitiveType.Cube, gem.transform, mat, Vector3.zero, Vector3.one * 0.8f);
            gem2.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var label = new GameObject("Label").transform;
            label.SetParent(go.transform, false);
            c._text = SMRUtil.Text(label, labelText ?? value.ToString(), 0.22f, Color.white, Vector3.zero, 1.1f);
            label.gameObject.AddComponent<Billboard>();
            c.StartCoroutine(c.FollowLabel(label));
            return c;
        }

        IEnumerator FollowLabel(Transform label)
        {
            while (label != null)
            {
                var cam = SMRUtil.Cam;
                if (cam != null)
                {
                    Vector3 toCam = (cam.position - transform.position).normalized;
                    label.position = transform.position + toCam * 0.28f + Vector3.up * 0.02f;
                }
                yield return null;
            }
        }

        // Called by TriggerInteract (SendMessage) together with Grabbable.Interact - mirror its toggle.
        public void Interact()
        {
            if (Absorbed) return;
            if (Held != this)
            {
                Held = this;
                SMRAudio.Grab();
            }
            else
            {
                Held = null;
                SMRAudio.Pop();
            }
        }

        void Update()
        {
            if (_gem) _gem.Rotate(0f, (Held == this ? 180f : 40f) * Time.deltaTime, 0f, Space.World);
            if (_text) _text.color = Held == this ? new Color(1f, 0.95f, 0.4f) : Color.white;
        }

        void FixedUpdate()
        {
            if (Absorbed || Held == this || _rb == null) return;
            // gentle spring back home when not held
            Vector3 to = home - _rb.position;
            _rb.AddForce(to * 8f, ForceMode.Acceleration);
        }

        /// <summary>Releases the package's grab state cleanly (Grabbable.Interact toggles it off).</summary>
        public void ForceRelease()
        {
            if (Held == this)
            {
                if (_grab != null) _grab.Interact();
                Held = null;
            }
        }

        public void Absorb(Vector3 into, System.Action done)
        {
            ForceRelease();
            Absorbed = true;
            if (_col) _col.enabled = false;
            if (_rb) { _rb.linearVelocity = Vector3.zero; _rb.isKinematic = true; }
            StartCoroutine(AbsorbCo(into, done));
        }

        IEnumerator AbsorbCo(Vector3 into, System.Action done)
        {
            Vector3 start = transform.position;
            Vector3 startScale = transform.localScale;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                transform.position = Vector3.Lerp(start, into, k * k);
                transform.localScale = startScale * (1f - k * 0.9f);
                yield return null;
            }
            transform.localScale = startScale;
            if (done != null) done();
            gameObject.SetActive(false);
        }

        /// <summary>Pops back out of the tank to its home spot.</summary>
        public void Eject(Vector3 from)
        {
            Absorbed = false;
            transform.position = from;
            gameObject.SetActive(true);
            if (_rb) { _rb.isKinematic = false; _rb.position = from; _rb.linearVelocity = (home - from) * 2.5f; }
            if (_col) _col.enabled = true;
            StartCoroutine(FollowLabel(_text != null ? _text.transform.parent : null));
        }
    }
}
