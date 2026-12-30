using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// Carro escorregando em gelo ou óleo: passa o escorregão para o CarPhysics e mostra o que está acontecendo, com
    /// respingos da cor do chão saindo das rodas. O piso só tira atrito, nada empurra o carro. Os rivais escorregam menos, para a corrida não parar em cada mancha.
    /// </summary>
    public class CarSlip : MonoBehaviour
    {
        public const float BotShare = 0.4f;
        /// <summary>Tempo (s) com o pneu ainda liso depois de sair da mancha.</summary>
        public const float Linger = 0.85f;
        public static readonly Color Ice = new Color(0.86f, 0.96f, 1f, 0.9f), Oil = new Color(0.16f, 0.12f, 0.20f, 0.95f), Water = new Color(0.62f, 0.90f, 1f, 0.9f), Grease = new Color(1f, 0.84f, 0.36f, 0.95f), Coffee = new Color(0.36f, 0.20f, 0.12f, 0.95f);

        private CarPhysics _car;
        private bool _local;
        private ParticleSystem _spray;
        private bool _playing;

        public static void On(RaceParticipant p, float amount, Color color, float linger = Linger)
        {
            if (p == null || p.car == null || p.finished || amount <= 0.01f || !p.car.enabled) return;
            CarSlip s = p.car.GetComponent<CarSlip>();
            if (s == null) { s = p.car.gameObject.AddComponent<CarSlip>(); s._car = p.car; s._local = p.IsLocalPlayer; s.Build(); }
            p.car.Slick(amount * (s._local ? 1f : BotShare), linger);
            if (s._spray != null) { ParticleSystem.MainModule m = s._spray.main; m.startColor = color; }
        }

        /// <summary>Cor do respingo pelo nome da mancha.</summary>
        public static Color ColorOf(string name)
        {
            if (name.Contains("Water")) return Water;
            if (name.Contains("Grease")) return Grease;
            if (name.Contains("Coffee")) return Coffee;
            return name.Contains("Ice") ? Ice : Oil;
        }

        private void Build()
        {
            SkidMarks tire = GetComponentInChildren<SkidMarks>(true);
            ParticleSystemRenderer look = tire != null ? tire.GetComponent<ParticleSystemRenderer>() : null;
            if (look == null || look.sharedMaterial == null) return;
            GameObject go = new GameObject("SlipSpray");
            go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0f, 0.15f, -1.2f); go.transform.localRotation = Quaternion.Euler(-40f, 180f, 0f);
            _spray = go.AddComponent<ParticleSystem>(); _spray.Stop();
            ParticleSystem.MainModule m = _spray.main; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1.6f;
            m.maxParticles = _local ? 60 : 18; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f); m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 10f); m.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            ParticleSystem.EmissionModule e = _spray.emission; e.rateOverTime = _local ? 70f : 20f; e.enabled = false;
            ParticleSystem.ShapeModule s = _spray.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 32f; s.radius = 1f;
            ParticleSystem.SizeOverLifetimeModule z = _spray.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = look.sharedMaterial;
            _spray.Play();
        }

        private void Update()
        {
            if (_spray == null) return;
            bool on = _car.Slipperiness > 0.12f && _car.carVelocity.sqrMagnitude > 60f;
            if (on == _playing) return;
            _playing = on; ParticleSystem.EmissionModule e = _spray.emission; e.enabled = on;
        }
    }
}
