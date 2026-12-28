using System;
using UnityEngine;
using Gasoline.Core;
using Gasoline.FX;

namespace Gasoline.Combat
{
    /// <summary>
    /// Pulo vertical curto para escapar de uma batida. Gasta um pouco do medidor de boost e tem espera.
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
        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private BoostCombatConfig _config;
        private CarBoost _boost;
        private RaceParticipant _self;
        private CarPhysics _car;
        private CarFeelState _feel;
        private Rigidbody _body, _sphere;

        private bool _pressed;
        private float _wantedUntil = -1f, _readyAt = -1f;
        private float _t, _rise, _launchY, _lastVy, _baseY;
        private Quaternion _heading;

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
            _rise = 4f * _config.jumpHeight / _config.jumpSeconds;
            // na subida e na descida a altura vale em relação à ladeira
            _launchY = Mathf.Clamp(_sphere.linearVelocity.y, -25f, 12f);
            _lastVy = _launchY;
            _baseY = _sphere.position.y;
            _heading = _body.rotation;
            if (_feel != null) _feel.NotifyJump();
            if (Jumped != null) Jumped();
        }

        private void Fly(float dt)
        {
            if (Taken) { Stop(); return; }
            _t += dt;
            float half = _config.jumpSeconds * 0.5f;
            float fall = _rise / half;                      // gravidade que faz a altura e o tempo pedidos
            float real = _sphere.linearVelocity.y;

            if (_t > dt * 2f)
            {
                if (_t < half && real < _lastVy - 6f) _t = half;       // bateu a cabeça: começa a cair
                else if (_t > half && real > _lastVy + 5f) { Stop(); return; }   // apoiou em algo (teto de um rival)
            }
            float vy = _launchY + _rise - fall * _t;
            if ((_t > half && _car.grounded()) || _t > _config.jumpSeconds * 2.5f) { Stop(); return; }

            Vector3 v = _sphere.linearVelocity, b = _body.linearVelocity;
            v.y = b.y = _lastVy = vy;
            HoldByWalls(ref v, ref b, dt);
            _sphere.linearVelocity = v;
            _body.linearVelocity = b;

            // sem direção no ar: o carro mantém o rumo e só empina e abaixa o nariz
            _body.angularVelocity = Vector3.zero;
            float nose = Mathf.Clamp((vy - _launchY) * 0.7f, -9f, 9f);
            _body.MoveRotation(Quaternion.Slerp(_body.rotation, _heading * Quaternion.Euler(-nose, 0f, 0f), 0.2f));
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
            _readyAt = Time.time + _config.jumpCooldown;
        }
    }
}
