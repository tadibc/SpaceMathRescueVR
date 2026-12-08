using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>Keeps text / labels turned towards the player.</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate() { SMRUtil.Face(transform); }
    }
}
