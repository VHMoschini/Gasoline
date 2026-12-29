using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.Combat
{
    /// <summary>
    /// Medidor de boost, ataque e explosão de UM carro. Igual para jogador e IA: quem aperta o
    /// botão é o IBoostInputProvider. O BoostCombat adiciona este componente em cada carro.
    ///
    /// Escreve só em CarPhysics.nitroMultiplier, que ninguém mais usa, e devolve para 1 sempre que
    /// o boost acaba, o carro explode, a corrida termina ou o componente desliga.
    /// </summary>
    [DisallowMultipleComponent]
    public class CarBoost : MonoBehaviour
    {
        public enum Source { None, Drift, NearMiss, Draft, Takedown, Energy }

        [SerializeField, Range(0f, 1f)] private float meter;

        private BoostCombat _combat;
        private RaceParticipant _self;
        private CarPhysics _car;
        private CarFeelState _feel;
        private Rigidbody _body, _sphere;

        private float _driftTime;
        private Gasoline.Cars.CarModel _model;
        private float _protectUntil = -1f;
        private bool _mustRelease;
        private readonly Dictionary<CarBoost, float> _lastSide = new Dictionary<CarBoost, float>();
        private readonly Dictionary<CarBoost, float> _nextMiss = new Dictionary<CarBoost, float>();
        private readonly List<Renderer> _hidden = new List<Renderer>();

        public BoostCombatConfig Config { get { return _combat.config; } }
        public CarJump Jump { get; internal set; }
        public RaceParticipant Participant { get { return _self; } }
        public float Meter { get { return meter; } }
        /// <summary>Boost do medidor ligado agora.</summary>
        public bool Active { get; private set; }
        /// <summary>Boost ligado e velocidade suficiente: encostar num rival por trás explode ele.</summary>
        public bool Armed { get { return Active && Velocity.magnitude >= Config.hitMinSpeed; } }
        public bool Exploded { get; private set; }
        public bool Protected { get { return Time.time < _protectUntil; } }
        public bool CanBeHit { get { return !Exploded && !Protected && !_self.finished; } }
        public bool AIMayBoost { get { return !Exploded && Config.rivalsUseBoost; } }

        /// <summary>De onde veio o último ganho, e quando. Só para o HUD.</summary>
        public Source LastGain { get; private set; }
        public float LastGainTime { get; private set; }

        public Vector3 Position { get { return _body.position; } }
        public Vector3 Velocity { get { return _body.linearVelocity; } }

        public void Init(BoostCombat combat, RaceParticipant participant)
        {
            _combat = combat;
            _self = participant;
            _car = participant.car;
            _body = participant.bodyRigidbody;
            _sphere = participant.sphereRigidbody;
            _feel = GetComponentInChildren<CarFeelState>();
            _model = participant.GetComponent<Gasoline.Cars.CarModel>();
            meter = Config.startMeter;
            LastGainTime = -10f;
        }

        private void OnDisable()
        {
            Active = false;
            if (_self != null) _self.airBoosting = false;
            if (_car != null) _car.nitroMultiplier = 1f;
        }

        // ------------------------------------------------------------------

        private void FixedUpdate()
        {
            if (_combat == null || _car == null) return;
            float dt = Time.fixedDeltaTime;

            RaceDirector director = RaceDirector.Instance;
            bool running = director != null && director.IsRacing && !_self.finished && !Exploded && _car.canMove;

            if (running) Fill(dt);
            UpdateBoost(dt, running);
            AirThrust(dt);
            if (running && Armed) TryHit(dt);
        }

        private void UpdateBoost(float dt, bool running)
        {
            IBoostInputProvider input = _car.inputProvider as IBoostInputProvider;
            bool pressed = input != null && input.Boost;
            if (!pressed) _mustRelease = false;

            if (!running || !pressed) Active = false;
            else if (!Active && !_mustRelease && meter >= Config.minToStart) Active = true;

            if (Active)
            {
                meter -= dt / Config.fullBurnSeconds;
                if (meter <= 0f)
                {
                    // esvaziou: precisa soltar e apertar de novo, senão o boost "engasga"
                    meter = 0f;
                    Active = false;
                    _mustRelease = true;
                }
            }

            float target = Active ? Config.speedMultiplier : 1f;
            float seconds = Mathf.Max(0.02f, Active ? Config.blendIn : Config.blendOut);
            float step = (Config.speedMultiplier - 1f) / seconds * dt;
            _car.nitroMultiplier = Exploded ? 1f : Mathf.MoveTowards(_car.nitroMultiplier, target, step);
        }

        /// <summary>
        /// Turbo fora do chão: empurra para onde o carro aponta e deixa a queda mais lenta. Só o jogador:
        /// o rival não sabe pousar e passaria do ponto nas rampas. Com gravidade 0 o RoofJump está com o carro.
        /// Escreve a velocidade direto (AddForce só valeria depois), para o CarJump ainda segurar nos muros.
        /// </summary>
        private void AirThrust(float dt)
        {
            bool flying = Active && _self.IsLocalPlayer && _car.enabled && _car.gravity > 0.01f && !_sphere.isKinematic && !_car.grounded();
            _self.airBoosting = flying;
            if (!flying) return;

            Vector3 dir = _body.rotation * Vector3.forward, v = _sphere.linearVelocity;
            Vector3 push = dir * Mathf.Clamp(_car.EffectiveMaxSpeed - Vector3.Dot(v, dir), 0f, Config.airThrust * dt);
            // no pulo quem cuida da altura é o CarJump; numa rampa, segura parte da gravidade do CarPhysics
            if (Jump == null || !Jump.Jumping)
                if (v.y < 0f) push.y += (1f - Config.airFall) * _car.gravity * _car.gravity * dt;
            _sphere.linearVelocity += push;
            _body.linearVelocity += push;
        }

        /// <summary>Gasto avulso do medidor (pulo).</summary>
        public void Spend(float amount) { meter = Mathf.Clamp01(meter - amount); }

        public void Gain(float amount, Source source)
        {
            if (!_self.IsLocalPlayer) amount *= Config.aiGainScale;
            meter = Mathf.Clamp01(meter + amount);
            // o que é contínuo (drift, vácuo) não apaga o aviso de um raspão que acabou de sair
            bool burst = source == Source.NearMiss || source == Source.Takedown;
            bool showingBurst = (LastGain == Source.NearMiss || LastGain == Source.Takedown) && Time.time - LastGainTime < 0.8f;
            if (!burst && showingBurst) return;
            LastGain = source;
            LastGainTime = Time.time;
        }

        // ------------------------------------------------------------------
        // Encher
        // ------------------------------------------------------------------

        private void Fill(float dt)
        {
            BoostCombatConfig c = Config;
            Vector3 vel = Velocity;
            float speed = vel.magnitude;

            // drift: precisa estar de lado de verdade, não só com o volante virado
            bool sliding = _car.IsDrifting && _feel != null && _feel.IsGrounded && _feel.Drift01 > 0.25f;
            _driftTime = sliding ? _driftTime + dt : 0f;
            if (!Active && _driftTime > c.driftDelay)
            {
                float u = Mathf.InverseLerp(c.driftDelay, c.driftRampSeconds, _driftTime);
                Gain(Mathf.Lerp(c.driftGain, c.driftGainLong, u) * dt * (_model != null ? _model.DriftBoost : 1f), Source.Drift);
            }

            if (speed < 15f) return;
            Vector3 dir = vel / speed;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            bool drafting = false;

            List<CarBoost> all = _combat.Cars;
            for (int i = 0; i < all.Count; i++)
            {
                CarBoost o = all[i];
                if (o == this || o == null || o.Exploded) { continue; }

                Vector3 d = o.Position - Position;
                float along = Vector3.Dot(d, dir);
                float lateral = Mathf.Abs(Vector3.Dot(d, side));
                bool near = Mathf.Abs(d.y) < 3f && Mathf.Abs(along) < 30f;

                float before;
                bool had = _lastSide.TryGetValue(o, out before);
                _lastSide[o] = near ? along : 0f;
                if (!near) continue;

                float relative = Vector3.Dot(vel - o.Velocity, dir);

                // raspão: o outro estava à frente e ficou para trás
                float next;
                _nextMiss.TryGetValue(o, out next);
                if (had && before > 0f && along <= 0f && Time.time >= next &&
                    lateral >= c.nearMissLateral.x && lateral <= c.nearMissLateral.y &&
                    relative >= c.nearMissMinSpeed)
                {
                    _nextMiss[o] = Time.time + c.nearMissCooldown;
                    Gain(c.nearMissGain, Source.NearMiss);
                }

                if (along >= c.draftDistance.x && along <= c.draftDistance.y && lateral <= c.draftLateral &&
                    speed >= c.draftMinSpeed && Vector3.Dot(o.Velocity, dir) >= c.draftMinSpeed * 0.8f)
                    drafting = true;
            }

            if (drafting && !Active) Gain(c.draftGain * dt, Source.Draft);
        }

        // ------------------------------------------------------------------
        // Atacar
        // ------------------------------------------------------------------

        /// <summary>
        /// Procura o rival um instante antes do contato. Pela colisão não daria: a física já
        /// teria freado o atacante, e um golpe certo passaria a sensação de bater num muro.
        /// </summary>
        private void TryHit(float dt)
        {
            BoostCombatConfig c = Config;
            Vector3 vel = Velocity;
            Vector3 dir = vel.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);

            List<CarBoost> all = _combat.Cars;
            for (int i = 0; i < all.Count; i++)
            {
                CarBoost o = all[i];
                if (o == this || o == null || !o.CanBeHit) continue;

                Vector3 d = o.Position - Position;
                bool hop = (Jump != null && Jump.Jumping) || (o.Jump != null && o.Jump.Jumping);
                if (Mathf.Abs(d.y) > (hop ? c.jumpDodgeHeight : 2f)) continue;
                float along = Vector3.Dot(d, dir);
                float closing = Vector3.Dot(vel - o.Velocity, dir);
                if (closing < c.hitMinClosing) continue;
                if (along <= 0f || along > c.hitReach + closing * dt * 1.5f) continue;
                if (Mathf.Abs(Vector3.Dot(d, side)) > c.hitLateral) continue;

                o.Explode(_self, "batida");
                Gain(c.hitReward, Source.Takedown);
                if (_self.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.8f, 0.5f);
            }
        }

        // ------------------------------------------------------------------
        // Explodir e voltar
        // ------------------------------------------------------------------

        /// <summary>Explode este carro. <paramref name="by"/> pode ser null. Devolve false se estava protegido.</summary>
        public bool Explode(RaceParticipant by, string cause)
        {
            if (!CanBeHit || !isActiveAndEnabled) return false;
            Exploded = true;
            Active = false;
            _driftTime = 0f;
            _car.nitroMultiplier = 1f;
            StartCoroutine(ExplodeRoutine());
            RaceSignals.RaiseParticipantExploded(_self, by, cause);
            return true;
        }

        private IEnumerator ExplodeRoutine()
        {
            Vector3 where = Position;
            _self.safetyGraceUntil = Time.time + Config.respawnSeconds + 1f;
            _self.SetMovementEnabled(false);
            _combat.PlayExplosion(where);
            if (_self.IsLocalPlayer) RaceSignals.RaiseCameraShake(1.2f, 0.8f);

            _hidden.Clear();
            Renderer[] all = GetComponentsInChildren<Renderer>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].enabled && all[i] is MeshRenderer) _hidden.Add(all[i]);
            Show(false);
            SetSolid(false);

            yield return new WaitForSeconds(Config.respawnSeconds);

            SetSolid(true);
            Vector3 pos;
            Quaternion rot;
            _combat.FindRespawn(this, where, out pos, out rot);
            _self.PlaceAt(pos, rot);

            TrailRenderer[] trails = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++) trails[i].Clear();

            Vector3 roll = rot * Vector3.forward * Config.respawnSpeed;
            _body.linearVelocity = roll;
            _sphere.linearVelocity = roll;

            Exploded = false;
            _protectUntil = Time.time + Config.protectSeconds;
            RaceDirector director = RaceDirector.Instance;
            if (director != null && director.IsRacing && !_self.finished) _self.SetMovementEnabled(true);

            // pisca enquanto está protegido
            bool on = true;
            while (Protected)
            {
                Show(on);
                on = !on;
                yield return new WaitForSeconds(on ? 0.06f : 0.12f);
            }
            Show(true);
        }

        private void Show(bool visible)
        {
            for (int i = 0; i < _hidden.Count; i++)
                if (_hidden[i] != null) _hidden[i].enabled = visible;
        }

        private void SetSolid(bool solid)
        {
            SetSolid(_body, solid);
            SetSolid(_sphere, solid);
            if (_car.engineSound != null) _car.engineSound.mute = !solid;
        }

        private static void SetSolid(Rigidbody rb, bool solid)
        {
            if (rb == null) return;
            if (!solid && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.isKinematic = !solid;
            Collider[] cols = rb.GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = solid;
        }
    }
}
