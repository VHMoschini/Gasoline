using UnityEngine;

namespace Gasoline.Kaiju
{
    /// <summary>Gira devagar (roda-gigante).</summary>
    public class SlowSpin : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 0f, 6f);
        private void Update() { transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self); }
    }
}
