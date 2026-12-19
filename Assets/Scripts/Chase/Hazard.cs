using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Put on anything the bike can hit. The object also needs a Collider.</summary>
    public class Hazard : MonoBehaviour
    {
        [Tooltip("How much speed a hit removes. 0.45 = 45%.")]
        [Range(0f, 0.9f)] public float speedLoss = 0.45f;
    }
}
