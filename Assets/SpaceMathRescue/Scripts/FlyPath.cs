using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Flies a ship around a big oval loop (around the player), nose first, banking into the turn.
    /// modelYaw turns the model so its nose points along the path (Kenney ships need 180).
    /// </summary>
    public class FlyPath : MonoBehaviour
    {
        public Vector3 center = new Vector3(0f, 6f, 0f);
        public float radiusX = 45f;
        public float radiusZ = 30f;
        public float heightWave = 4f;
        [Tooltip("Degrees around the loop per second (negative = other way round)")]
        public float speed = 8f;
        public float phase;
        public float bank = 25f;
        public float modelYaw = 180f;
        [Tooltip("Tilt of the whole loop (degrees around X then Z)")]
        public Vector2 loopTilt = new Vector2(8f, 0f);

        float _angle;

        void Start() { Snap(); }

        /// <summary>Puts the ship at its starting point on the loop (also used by the scene builder).</summary>
        public void Snap() { _angle = phase; Place(0f); }

        void Update()
        {
            _angle += speed * Time.deltaTime;
            Place(Time.deltaTime);
        }

        Vector3 Point(float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(r) * radiusX, Mathf.Sin(r * 2f) * heightWave, Mathf.Sin(r) * radiusZ);
            return center + Quaternion.Euler(loopTilt.x, 0f, loopTilt.y) * p;
        }

        void Place(float dt)
        {
            Vector3 p = Point(_angle);
            Vector3 ahead = Point(_angle + Mathf.Sign(speed) * 2f);
            transform.position = p;
            Vector3 dir = ahead - p;
            if (dir.sqrMagnitude < 1e-6f) return;
            float turn = -Mathf.Sign(speed) * bank;
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, modelYaw, turn);
        }
    }
}
