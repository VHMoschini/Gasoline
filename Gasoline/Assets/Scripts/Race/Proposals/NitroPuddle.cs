using UnityEngine;
using Gasoline.Combat;

namespace Gasoline.Proposals
{
    /// <summary>Poça de nitro vazando de um tanque: enche o medidor de boost de quem passa por cima.</summary>
    public class NitroPuddle : MonoBehaviour
    {
        public Vector2 size = new Vector2(5f, 24f);
        [Tooltip("Medidor ganho por segundo em cima da poça.")]
        public float gainPerSecond = 0.7f;

        private void FixedUpdate()
        {
            if (BoostCombat.Instance == null) return;
            var cars = BoostCombat.Instance.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] == null || cars[i].Exploded) continue;
                Vector3 p = transform.InverseTransformPoint(cars[i].Position);
                if (Mathf.Abs(p.x) < size.x * 0.5f && Mathf.Abs(p.z) < size.y * 0.5f && Mathf.Abs(p.y) < 3f)
                    cars[i].Gain(gainPerSecond * Time.fixedDeltaTime, CarBoost.Source.Energy);
            }
        }
    }
}
