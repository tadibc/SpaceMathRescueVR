using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Moves this object in a circle around a centre point (moons, satellites, little ships).</summary>
    public class Orbit : MonoBehaviour
    {
        public Transform around;
        public Vector3 centerOffset;
        public float radius = 10f;
        public float degreesPerSecond = 10f;
        public float startAngle;
        public Vector3 axisTilt = new Vector3(15f, 0f, 0f);
        public bool faceTravel = true;
        public float modelYaw;

        float _a;

        void Start() { Snap(); }

        /// <summary>Puts the object at its starting point on the orbit (also used by the scene builder).</summary>
        public void Snap() { _a = startAngle; Place(); }

        void Update() { _a += degreesPerSecond * Time.deltaTime; Place(); }

        void Place()
        {
            Vector3 c = (around ? around.position : Vector3.zero) + centerOffset;
            Quaternion tilt = Quaternion.Euler(axisTilt);
            float r = _a * Mathf.Deg2Rad;
            Vector3 p = tilt * new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)) * radius;
            transform.position = c + p;
            if (faceTravel)
            {
                Vector3 vel = tilt * new Vector3(-Mathf.Sin(r), 0f, Mathf.Cos(r)) * Mathf.Sign(degreesPerSecond);
                transform.rotation = Quaternion.LookRotation(vel, tilt * Vector3.up) * Quaternion.Euler(0f, modelYaw, 0f);
            }
        }
    }
}
