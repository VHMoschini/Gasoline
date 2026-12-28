using System;
using UnityEngine;

namespace Gasoline.Cars
{
    [Serializable]
    public struct CarPart
    {
        public string id;
        public Mesh mesh;
    }

    /// <summary>
    /// Um carro: carroceria, peças que servem nele e medidas. As peças novas têm a mesma lista de
    /// ids em todos os carros (cada malha já vem moldada na lataria daquele carro).
    /// </summary>
    [CreateAssetMenu(menuName = "Gasoline/Car Model", fileName = "Car_")]
    public class CarModelData : ScriptableObject
    {
        public string id;
        public string displayName;
        public Mesh body;
        public CarPart[] parts = new CarPart[0];
        public Mesh stockWheel;
        public Material wheelMaterial;
        [Tooltip("Pintura de fábrica, quando o jogador ainda não escolheu cor.")]
        public Material defaultPaint;
        public CarStats stats;

        [Header("Medidas (m), com a origem no chão entre as rodas")]
        public float wheelRadius = 0.355f;
        public float wheelBase = 2.2f, track = 0.885f, tyreWidth = 0.27f, halfWidth = 0.98f;
        public float nose = 1.86f, tail = -1.86f, roof = 1.85f, hood = 1f;
        public float spoilerZ = -1.12f, spoilerY = 1.75f;

        public Mesh Part(string partId)
        {
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].id == partId) return parts[i].mesh;
            return null;
        }
    }
}
