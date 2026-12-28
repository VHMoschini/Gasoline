using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Combat
{
    /// <summary>
    /// Liga o medidor de boost e a explosão numa cena: põe um <see cref="CarBoost"/> em cada carro
    /// da corrida. Mapa sem este componente continua exatamente como era.
    ///
    /// Só offline: num multiplayer a explosão precisa ser decidida por um lado só (o host).
    /// </summary>
    public class BoostCombat : MonoBehaviour
    {
        public static BoostCombat Instance { get; private set; }

        public BoostCombatConfig config;

        /// <summary>Carros com medidor. Pode ter itens destruídos: confira null.</summary>
        public readonly List<CarBoost> Cars = new List<CarBoost>();

        private readonly List<ParticleSystem[]> _explosions = new List<ParticleSystem[]>();
        private readonly List<Transform> _explosionRoots = new List<Transform>();
        private int _nextExplosion;

        private void Awake()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[BoostCombat] Sem BoostCombatConfig. Boost desligado nesta cena.");
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            RaceSignals.ParticipantRegistered += Add;
        }

        private void OnDisable()
        {
            RaceSignals.ParticipantRegistered -= Add;
        }

        private void Start()
        {
            RaceDirector director = RaceDirector.Instance;
            if (director != null)
                for (int i = 0; i < director.Participants.Count; i++) Add(director.Participants[i]);
            BuildExplosions(3);
        }

        private void Add(RaceParticipant p)
        {
            if (p == null || p.car == null || p.GetComponent<CarBoost>() != null) return;
            CarBoost boost = p.gameObject.AddComponent<CarBoost>();
            boost.Init(this, p);
            boost.Jump = p.gameObject.AddComponent<CarJump>();
            boost.Jump.Init(config, boost, p);
            Cars.Add(boost);
        }

        public CarBoost Of(RaceParticipant p)
        {
            for (int i = 0; i < Cars.Count; i++)
                if (Cars[i] != null && Cars[i].Participant == p) return Cars[i];
            return null;
        }

        // ------------------------------------------------------------------
        // Explosão (instâncias prontas: nada é criado durante a corrida)
        // ------------------------------------------------------------------

        private void BuildExplosions(int count)
        {
            if (config.explosionPrefab == null) return;
            for (int i = 0; i < count; i++)
            {
                GameObject go = Instantiate(config.explosionPrefab, transform);
                go.name = "CarExplosion_" + i;
                go.transform.localScale = Vector3.one * config.explosionScale;
                ParticleSystem[] ps = go.GetComponentsInChildren<ParticleSystem>(true);
                for (int k = 0; k < ps.Length; k++)
                {
                    ParticleSystem.MainModule main = ps[k].main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.playOnAwake = false;
                    ps[k].Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                go.SetActive(true);
                _explosions.Add(ps);
                _explosionRoots.Add(go.transform);
            }
        }

        public void PlayExplosion(Vector3 position)
        {
            if (_explosions.Count == 0) return;
            _explosionRoots[_nextExplosion].position = position + Vector3.up * 0.5f;
            ParticleSystem[] ps = _explosions[_nextExplosion];
            for (int k = 0; k < ps.Length; k++)
            {
                ps[k].Clear(false);
                ps[k].Play(false);
            }
            _nextExplosion = (_nextExplosion + 1) % _explosions.Count;
        }

        // ------------------------------------------------------------------
        // Onde o carro volta
        // ------------------------------------------------------------------

        /// <summary>
        /// Perto de onde explodiu, no traçado ativo, com a pista livre em volta. Se estiver cheio,
        /// anda para trás no traçado: voltar nunca pode render posição.
        /// </summary>
        public void FindRespawn(CarBoost who, Vector3 where, out Vector3 position, out Quaternion rotation)
        {
            TrackDefinition track = RaceDirector.Instance != null ? RaceDirector.Instance.track : null;
            if (track == null || track.ActiveNodeCount == 0)
            {
                position = where;
                rotation = who.transform.rotation;
                return;
            }

            RaceParticipant p = who.GetComponent<RaceParticipant>();
            TrackReset.FindSpot(track, RaceDirector.Instance.Participants, p,
                TrackReset.NodeNear(track, p, where), out position, out rotation);
        }
    }
}
