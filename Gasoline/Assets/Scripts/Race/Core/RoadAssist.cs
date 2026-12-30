using UnityEngine;
using Gasoline.Track;

namespace Gasoline.Core
{
    /// <summary>
    /// Ajuda do jogador local depois de uma batida: percebe que o carro parou ou ficou virado para o lado
    /// errado (o RaceDirector devolve à pista), deixa o volante virar mesmo parado contra o muro e segura
    /// um pouco o carro na beirada da pista. Os rivais não usam.
    /// </summary>
    public class RoadAssist : MonoBehaviour
    {
        /// <summary>Andar menos que isto (m) durante o tempo da opção é estar parado.</summary>
        public const float StillRadius = 2f;
        /// <summary>Quanto o bico aponta contra a pista (cosseno): -0,3 é passar de uns 107 graus.</summary>
        public const float WrongFacing = -0.3f;
        /// <summary>Virado para o lado errado espera isto a mais (s), para dar tempo de quem já está manobrando.</summary>
        public const float WrongExtra = 0.2f;
        /// <summary>Ainda avançando mais que isto (m/s), é drift ou rodada, não sentido errado.</summary>
        public const float StillAdvancing = 4f;
        /// <summary>Volante mínimo com o carro parado e acelerando.</summary>
        public const float CrawlSteer = 0.35f;
        /// <summary>A beirada só segura quem passa desta velocidade (m/s).</summary>
        public const float EdgeFloor = 22f;
        /// <summary>De bico no muro com o volante virado: afasta (m/s) e gira (rad/s) até o carro sair andando.</summary>
        public const float PeelSpeed = 2.5f, PeelTurn = 2.4f;
        // por opção (SEM, NORMAL, FORTE): fração da velocidade acima do piso que some por segundo
        private static readonly float[] EdgeDrag = { 0f, 0.8f, 1.8f };

        private RaceParticipant _self;
        private Vector3 _anchor;
        private float _still, _wrong, _pressedAt = -1f;
        private Vector3 _pressNormal;

        /// <summary>Quanto o carro está na beirada: 0 na pista, 1 no acostamento.</summary>
        public float Edge { get; private set; }

        public static RoadAssist Of(RaceParticipant p)
        {
            RoadAssist a = p.GetComponent<RoadAssist>();
            if (a == null)
            {
                a = p.gameObject.AddComponent<RoadAssist>();
                a._self = p;
                a.Clear();
                if (p.car != null) p.car.crawlSteer = CrawlSteer;
            }
            return a;
        }

        public void Clear()
        {
            _still = _wrong = 0f;
            _anchor = transform.position;
        }

        /// <summary>Hora de devolver o carro à pista? Só conta com o jogador acelerando: freio e ré são de propósito.</summary>
        public bool WantsReset(TrackDefinition track, float dt)
        {
            if (track == null || _self.Input == null || _self.Input.Vertical < 0.1f)
            {
                Clear();
                return false;
            }

            Vector3 pos = transform.position;
            if ((pos - _anchor).sqrMagnitude > StillRadius * StillRadius)
            {
                _anchor = pos;
                _still = 0f;
            }
            else _still += dt;

            Vector3 along = track.ForwardAt(pos, _self.NodeHint);
            along.y = 0f;
            Vector3 nose = _self.bodyRigidbody.rotation * Vector3.forward;
            nose.y = 0f;
            bool wrong = Vector3.Dot(nose.normalized, along.normalized) < WrongFacing &&
                         Vector3.Dot(_self.bodyRigidbody.linearVelocity, along.normalized) < StillAdvancing &&
                         (_self.car == null || _self.car.grounded());
            _wrong = wrong ? _wrong + dt : 0f;

            float limit = GameSettings.ResetSeconds;
            return _still >= limit || _wrong >= limit + WrongExtra;
        }

        // a carroceria é o Rigidbody da raiz: os contatos dela chegam aqui
        private void OnCollisionStay(Collision collision)
        {
            if (collision.contactCount == 0) return;
            Vector3 n = collision.GetContact(0).normal;
            if (Mathf.Abs(n.y) > 0.5f) return;   // chão ou teto de outro carro
            n.y = 0f;
            _pressNormal = n.normalized;
            _pressedAt = Time.time;
        }

        /// <summary>
        /// Acelerando de bico no muro, o atrito segurava o carro e o volante não fazia nada. Com o volante
        /// virado ele descola um pouco e gira para o lado pedido.
        /// </summary>
        private void PeelOff()
        {
            if (_pressedAt < 0f || Time.time - _pressedAt > 0.12f || _self.Input == null) return;
            float steer = _self.Input.Horizontal;
            if (Mathf.Abs(steer) < 0.2f || _self.Input.Vertical < 0.1f || !_self.car.grounded()) return;
            if (Vector3.Dot(_self.bodyRigidbody.rotation * Vector3.forward, _pressNormal) > -0.35f) return;
            Vector3 v = _self.sphereRigidbody.linearVelocity;
            if (v.magnitude > 6f) return;
            Vector3 change = _pressNormal * Mathf.Max(0f, PeelSpeed - Vector3.Dot(v, _pressNormal));
            _self.sphereRigidbody.AddForce(change, ForceMode.VelocityChange);
            _self.bodyRigidbody.AddForce(change, ForceMode.VelocityChange);
            Vector3 spin = _self.bodyRigidbody.angularVelocity;
            spin.y = steer * PeelTurn;
            _self.bodyRigidbody.angularVelocity = spin;
        }

        private void FixedUpdate()
        {
            Edge = 0f;
            RaceDirector d = RaceDirector.Instance;
            if (_self == null || d == null || d.track == null || !d.IsRacing || _self.finished) return;
            if (Time.time < _self.safetyGraceUntil || _self.car == null || _self.sphereRigidbody.isKinematic) return;

            PeelOff();

            float drag = EdgeDrag[GameSettings.EdgeSlow - 1];
            Edge = d.track.EdgeAmount(transform.position, _self.NodeHint);
            if (drag <= 0f || Edge <= 0f || !_self.car.grounded()) return;

            Vector3 v = _self.sphereRigidbody.linearVelocity;
            v.y = 0f;
            float speed = v.magnitude;
            if (speed <= EdgeFloor) return;
            Vector3 change = v / speed * (-(speed - EdgeFloor) * (1f - Mathf.Exp(-drag * Edge * Time.fixedDeltaTime)));
            _self.sphereRigidbody.AddForce(change, ForceMode.VelocityChange);
            _self.bodyRigidbody.AddForce(change, ForceMode.VelocityChange);
        }
    }
}
