using System;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;
using Gasoline.FX;

namespace Gasoline.Combat
{
    /// <summary>
    /// Pulo vertical para escapar de uma batida ou passar por cima de um rival. Gasta um pouco do medidor de boost e tem espera.
    /// O BoostCombat adiciona junto com o <see cref="CarBoost"/>; quem aperta é o IJumpInputProvider.
    ///
    /// A altura é calculada, não é um empurrão: a gravidade do CarPhysics no ar é forte e desigual entre
    /// a esfera e a carroceria. Só o eixo vertical é comandado, a velocidade para a frente continua a do
    /// carro. Qualquer outra coisa que assuma o carro (ímã, bola de neve, voo da torradeira, explosão,
    /// reset) encerra o pulo.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]   // depois do CarPhysics
    public class CarJump : MonoBehaviour
    {
        private const float Buffer = 0.12f;
        /// <summary>Acima do centro da esfera: cerca de 2,2 m acima do asfalto.</summary>
        private const float ClearHeight = 1.6f;
        private const float CarLength = 5f, RoofHeight = 1.2f;
        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private BoostCombatConfig _config;
        private CarBoost _boost;
        private RaceParticipant _self;
        private CarPhysics _car;
        private CarFeelState _feel;
        private Rigidbody _body, _sphere;

        private bool _pressed;
        private float _wantedUntil = -1f, _readyAt = -1f;
        private float _t, _seconds, _fall, _climb, _launchY, _lastVy, _baseY;
        private Quaternion _heading;
        private RaceParticipant _over;
        private float _overSpeed, _push;
        // rival que está sendo pulado: sem colisão até sair de cima dele, senão o para-choque engancha e leva o rival junto
        private RaceParticipant _ghost;
        private float _ghostUntil;
        private readonly List<Collider> _mine = new List<Collider>(), _theirs = new List<Collider>();

        /// <summary>No ar por causa do pulo (rampa não conta).</summary>
        public bool Jumping { get; private set; }
        /// <summary>Metros acima de onde saiu.</summary>
        public float Height { get { return Jumping ? _sphere.position.y - _baseY : 0f; } }
        /// <summary>Quantos pulos já deu (para os testes).</summary>
        public int Count { get; private set; }
        /// <summary>0 = acabou de pular, 1 = pronto.</summary>
        public float Ready01 { get { return Jumping ? 0f : 1f - Mathf.Clamp01((_readyAt - Time.time) / Mathf.Max(0.01f, _config.jumpCooldown)); } }
        public bool CanAfford { get { return _boost.Meter >= _config.jumpCost; } }

        public event Action Jumped;

        public void Init(BoostCombatConfig config, CarBoost boost, RaceParticipant p)
        {
            _config = config;
            _boost = boost;
            _self = p;
            _car = p.car;
            _body = p.bodyRigidbody;
            _sphere = p.sphereRigidbody;
            _feel = GetComponentInChildren<CarFeelState>();
        }

        private void OnEnable() { RaceSignals.ParticipantRespawned += OnRespawned; }

        private void OnDisable()
        {
            RaceSignals.ParticipantRespawned -= OnRespawned;
            Jumping = false;
        }

        private void OnRespawned(RaceParticipant p) { if (p == _self) Stop(); }

        // o toque é lido no Update: um toque de um quadro só pode cair entre dois FixedUpdate
        private void Update()
        {
            if (_car == null) return;
            IJumpInputProvider input = _car.inputProvider as IJumpInputProvider;
            bool down = input != null && input.Jump;
            if (down && !_pressed) _wantedUntil = Time.time + Buffer;
            _pressed = down;
        }

        private void FixedUpdate()
        {
            if (_car == null) return;
            if (_ghost != null && !Jumping)
            {
                Vector3 apart = _ghost.bodyRigidbody.position - _body.position;
                if (apart.magnitude > CarLength || Time.time > _ghostUntil) Ghost(null);
            }
            if (Jumping) Fly(Time.fixedDeltaTime);
            else if (Time.time <= _wantedUntil) TryJump();
        }

        /// <summary>Outro sistema está com o carro: preso (cinemático), ou voando na parábola do RoofJump (gravidade 0).</summary>
        private bool Taken { get { return _sphere.isKinematic || !_car.enabled || _car.gravity < 0.01f || _boost.Exploded; } }

        private void TryJump()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || !d.IsRacing || _self.finished || !_car.canMove || Taken) return;
            if (Time.time < _readyAt || !CanAfford || !_car.grounded()) return;

            _wantedUntil = -1f;
            _boost.Spend(_config.jumpCost);
            Count++;
            Jumping = true;
            _t = 0f;
            // mesma gravidade em todas as opções de altura: mais alto também fica mais tempo no ar
            float level = _self.IsLocalPlayer ? _config.jumpLevels[GameSettings.JumpPower - 1] : 1f;
            _seconds = _config.jumpSeconds * Mathf.Sqrt(level) * Gasoline.Proposals.WorldGravity.JumpTime;   // Lua: mais alto e mais demorado
            _climb = 4f * _config.jumpHeight * level * Gasoline.Proposals.WorldGravity.JumpHeight / _seconds;
            _fall = 2f * _climb / _seconds;
            // na subida e na descida a altura vale em relação à ladeira
            _launchY = Mathf.Clamp(_sphere.linearVelocity.y, -25f, 12f);
            _lastVy = _launchY;
            _baseY = _sphere.position.y;
            _heading = _body.rotation;
            AimOver();
            _push = _self.IsLocalPlayer ? _config.jumpPush[GameSettings.JumpPush - 1] : 0f;
            if (_feel != null) _feel.NotifyJump();
            if (Jumped != null) Jumped();
        }

        private void Fly(float dt)
        {
            if (Taken) { Stop(); return; }
            _t += dt;
            float real = _sphere.linearVelocity.y;

            if (_t > dt * 2f)
            {
                if (_climb > 0f && real < _lastVy - 6f) _climb = 0f;       // bateu a cabeça: começa a cair
                else if (_climb < 0f && real > _lastVy + 5f && !Bounce()) { Stop(); return; }   // apoiou em algo
            }
            _climb -= _fall * (_climb < 0f && _boost.Active ? _config.airFall : 1f) * dt;   // turbo na descida: plana
            float vy = _launchY + _climb;
            if (_climb < 0f && OnGhost()) Bounce();
            else if (_climb < 0f && _car.grounded() && !Bounce()) { Stop(); return; }
            if (_t > _seconds * 2.5f) { Stop(); return; }
            vy = _launchY + _climb;

            Vector3 v = _sphere.linearVelocity, b = _body.linearVelocity;
            v.y = b.y = _lastVy = vy;
            if (_push > 0f && (_over == null || _sphere.position.y - _baseY > RoofHeight))
            {
                // impulso para a frente espalhado em 0,2 s: um tranco só faria a câmera pular
                float part = Mathf.Min(_push, _config.jumpPush[GameSettings.JumpPush - 1] * dt / 0.2f);
                _push -= part;
                Vector3 ahead = _heading * Vector3.forward * part;
                ahead.y = 0f;
                v += ahead;
                b += ahead;
            }
            CarryOver(ref v, ref b, dt);
            HoldByWalls(ref v, ref b, dt);
            _sphere.linearVelocity = v;
            _body.linearVelocity = b;

            // sem direção no ar: o carro mantém o rumo e só empina e abaixa o nariz
            _body.angularVelocity = Vector3.zero;
            float nose = Mathf.Clamp((vy - _launchY) * 0.7f, -9f, 9f);
            _body.MoveRotation(Quaternion.Slerp(_body.rotation, _heading * Quaternion.Euler(-nose, 0f, 0f), 0.2f));
        }

        /// <summary>
        /// Pulo colado na traseira de um rival: sozinho ele subia e descia no mesmo lugar, porque a batida iguala as
        /// velocidades e não há motor no ar. Só o jogador ganha esta ajuda, e só com um rival logo à frente.
        /// </summary>
        private void AimOver()
        {
            _over = null;
            if (!_self.IsLocalPlayer) return;
            float nearest = _config.jumpOverRange;
            foreach (RaceParticipant p in RaceDirector.Instance.Participants)
            {
                if (p == null || p == _self) continue;
                Vector3 to = p.bodyRigidbody.position - _body.position;
                float along = Vector3.Dot(to, _heading * Vector3.forward);
                if (along < 0f || along > nearest || Mathf.Abs(to.y) > 2f || Mathf.Abs(Vector3.Dot(to, _heading * Vector3.right)) > 2.2f) continue;
                nearest = along;
                _over = p;
                // sair daqui e pousar um carro à frente, no tempo em que o pulo está acima do teto dele
                _overSpeed = (along + CarLength) / (_seconds * 0.75f);
            }
            if (_over != null) Ghost(_over);
            if (GameSettings.JumpPush == 1) _over = null;   // sem impulso: só não engancha no rival
        }

        /// <summary>Descendo em cima do rival sem colisão: o teto dele não segura, então o quique sai daqui.</summary>
        private bool OnGhost()
        {
            if (_ghost == null) return false;
            Vector3 to = _ghost.bodyRigidbody.position - _body.position;
            return to.y < -0.8f && to.y > -1.7f && Mathf.Abs(Vector3.Dot(to, _heading * Vector3.forward)) < 4.2f;
        }

        /// <summary>Caiu no teto de um rival: quica e sai pela frente. Parado lá em cima os dois ficavam presos.</summary>
        private bool Bounce()
        {
            Vector3 dir = _heading * Vector3.forward;
            foreach (RaceParticipant p in RaceDirector.Instance.Participants)
            {
                if (p == null || p == _self) continue;
                Vector3 to = p.bodyRigidbody.position - _body.position;
                float along = Vector3.Dot(to, dir);
                if (to.y > -0.8f || to.y < -2.6f || Mathf.Abs(along) > 4.6f || Mathf.Abs(Vector3.Dot(to, _heading * Vector3.right)) > 2.2f) continue;
                _climb = _config.roofBounce;
                _launchY = Mathf.Max(0f, p.sphereRigidbody.linearVelocity.y);
                _t = 0f;
                _baseY = _sphere.position.y - RoofHeight - 0.1f;
                _over = p;
                _overSpeed = Mathf.Min(16f, (along + CarLength) / (2f * _config.roofBounce / _fall));
                Ghost(p);
                return true;
            }
            return false;
        }

        private void Ghost(RaceParticipant rival)
        {
            if (_ghost != null) Collide(_ghost, true);
            _ghost = rival;
            if (rival != null) Collide(rival, false);
        }

        private void Collide(RaceParticipant rival, bool on)
        {
            CollidersOf(_self, _mine);
            CollidersOf(rival, _theirs);
            foreach (Collider a in _mine)
                foreach (Collider b in _theirs)
                    Physics.IgnoreCollision(a, b, !on);
        }

        private static void CollidersOf(RaceParticipant p, List<Collider> all)
        {
            p.GetComponentsInChildren(true, all);
            foreach (Rigidbody r in new[] { p.bodyRigidbody, p.sphereRigidbody })
                foreach (Collider c in r.GetComponentsInChildren<Collider>(true))
                    if (!all.Contains(c)) all.Add(c);
        }

        private void CarryOver(ref Vector3 v, ref Vector3 b, float dt)
        {
            if (_over == null || _sphere.position.y - _baseY < RoofHeight) return;
            Vector3 dir = _heading * Vector3.forward;
            dir.y = 0f;
            dir.Normalize();
            if (Vector3.Dot(_body.position - _over.bodyRigidbody.position, dir) > CarLength) { _over = null; return; }   // passou
            float missing = Vector3.Dot(_over.bodyRigidbody.linearVelocity, dir) + _overSpeed - Vector3.Dot(v, dir);
            Vector3 push = dir * Mathf.Clamp(missing, 0f, 90f * dt);
            v += push;
            b += push;
        }

        /// <summary>
        /// Muro mais alto que o pulo segura o carro como se não tivesse topo: sem isto o para-choque passava por
        /// cima dos muros de 2,6 m e o pulo virava atalho. Obstáculo baixo (até ClearHeight) continua pulável.
        /// </summary>
        private void HoldByWalls(ref Vector3 v, ref Vector3 b, float dt)
        {
            Vector3 origin = _sphere.position;
            origin.y = _baseY + _launchY * _t + ClearHeight;
            Vector3 flat = new Vector3(v.x, 0f, v.z), right = _heading * Vector3.right;
            right.y = 0f;
            right.Normalize();
            float speed = flat.magnitude;
            if (speed > 0.5f) Block(origin, flat / speed, 2.2f + speed * dt * 2f, ref v, ref b);
            Block(origin, right, 1.4f, ref v, ref b);
            Block(origin, -right, 1.4f, ref v, ref b);
        }

        private void Block(Vector3 origin, Vector3 dir, float reach, ref Vector3 v, ref Vector3 b)
        {
            int n = Physics.RaycastNonAlloc(origin, dir, Hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Vector3 normal = Hits[i].normal;
                if (Hits[i].rigidbody != null || Mathf.Abs(normal.y) > 0.5f) continue;   // carros e rampas
                normal.y = 0f;
                normal.Normalize();
                v -= normal * Mathf.Min(0f, Vector3.Dot(v, normal));
                b -= normal * Mathf.Min(0f, Vector3.Dot(b, normal));
            }
        }

        private void Stop()
        {
            if (!Jumping) return;
            Jumping = false;
            _ghostUntil = Time.time + 0.6f;
            _readyAt = Time.time + _config.jumpCooldown;
        }
    }
}
