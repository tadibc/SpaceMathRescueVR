using UnityEngine;

namespace SpaceMathRescue
{
    public class Spin : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 20f, 0f);
        public Space space = Space.Self;

        void Update() { transform.Rotate(degreesPerSecond * Time.deltaTime, space); }
    }
}
