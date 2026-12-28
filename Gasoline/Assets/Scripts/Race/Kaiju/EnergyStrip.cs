using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.Kaiju
{
    /// <summary>
    /// Faixa que o raio do Kaiju deixa no asfalto: enche o medidor de boost de quem passa por cima.
    /// Fica apagada até o raio passar.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class EnergyStrip : MonoBehaviour
    {
        [Tooltip("Pedaços, na ordem em que o raio passa.")]
        public Renderer[] pieces = new Renderer[0];
        [Tooltip("Medidor ganho por segundo em cima da faixa.")]
        public float gainPerSecond = 0.9f;

        private BoxCollider _box;

        private void Awake()
        {
            _box = GetComponent<BoxCollider>();
            _box.isTrigger = true;
            Reveal(0f);
        }

        public void Reveal(float amount)
        {
            int on = Mathf.CeilToInt(amount * pieces.Length);
            for (int i = 0; i < pieces.Length; i++) if (pieces[i] != null) pieces[i].enabled = i < on;
            _box.enabled = amount >= 1f;
        }

        private void FixedUpdate()
        {
            if (!_box.enabled || BoostCombat.Instance == null) return;
            // por posição, não por colisor: o carro tem dois corpos e ganharia em dobro
            var cars = BoostCombat.Instance.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] == null || cars[i].Exploded) continue;
                Vector3 p = transform.InverseTransformPoint(cars[i].Position) - _box.center;
                Vector3 h = _box.size * 0.5f;
                if (Mathf.Abs(p.x) < h.x && Mathf.Abs(p.y) < h.y && Mathf.Abs(p.z) < h.z)
                    cars[i].Gain(gainPerSecond * Time.fixedDeltaTime, CarBoost.Source.Energy);
            }
        }
    }
}
