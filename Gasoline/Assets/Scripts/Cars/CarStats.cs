using System;
using UnityEngine;

namespace Gasoline.Cars
{
    /// <summary>
    /// Atributos em pontos percentuais sobre o carro base (0 = igual ao base). Todo carro e toda
    /// peça somam zero: o que ganha num lado perde no outro. O quanto cada ponto vale na pista está
    /// em ApplyTo, calibrado com o CarBalanceProbe (mesmo piloto, sem batidas).
    /// </summary>
    [Serializable]
    public struct CarStats
    {
        public const float Cap = 8f;

        public float speed, accel, drift, weight;

        public CarStats(float speed, float accel, float drift, float weight)
        {
            this.speed = speed; this.accel = accel; this.drift = drift; this.weight = weight;
        }

        public float Sum { get { return speed + accel + drift + weight; } }

        public float this[int i]
        {
            get { return i == 0 ? speed : i == 1 ? accel : i == 2 ? drift : weight; }
        }

        public static CarStats operator +(CarStats a, CarStats b)
        {
            return new CarStats(a.speed + b.speed, a.accel + b.accel, a.drift + b.drift, a.weight + b.weight);
        }

        public CarStats Clamped()
        {
            return new CarStats(Mathf.Clamp(speed, -Cap, Cap), Mathf.Clamp(accel, -Cap, Cap),
                                Mathf.Clamp(drift, -Cap, Cap), Mathf.Clamp(weight, -Cap, Cap));
        }

        /// <summary>
        /// Escreve no carro já criado. Chamar uma vez por carro, antes da largada.
        /// O peso só muda quem empurra quem na batida: o volante é compensado para não ficar lento.
        /// </summary>
        public void ApplyTo(CarPhysics car)
        {
            if (car == null) return;
            CarStats s = Clamped();
            car.MaxSpeed *= 1f + s.speed * 0.006f;
            car.accelaration *= 1f + s.accel * 0.02f;
            car.driftGripRate *= 1f - s.drift * 0.015f;
            car.driftSteer *= 1f + s.drift * 0.01f;
            car.driftSpeed *= 1f + s.drift * 0.01f;
            // quem derrapa melhor também enche o boost mais rápido derrapando
            CarModel model = car.GetComponentInParent<CarModel>();
            if (model != null) model.DriftBoost = 1f + s.drift * 0.04f;
            float mass = 1f + s.weight * 0.04f;
            if (car.rb != null) car.rb.mass *= mass;
            if (car.carBody != null && car.carBody != car.rb) car.carBody.mass *= mass;
            car.turn *= mass;
        }
    }
}
