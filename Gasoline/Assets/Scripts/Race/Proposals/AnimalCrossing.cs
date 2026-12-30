using System;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Fila de bichos que atravessa a pista de um lado ao outro, sem pressa (capivaras). Quem é atropelado sai voando,
    /// cai em pé e volta para a fila; os outros correm e liberam a pista. O jogador que atropela volta para antes da
    /// travessia, com a placa de aviso na tela; os rivais só perdem embalo.
    /// O eixo X deste objeto atravessa a pista.
    /// </summary>
    public class AnimalCrossing : MonoBehaviour
    {
        [Serializable]
        public class Beast { public Transform body, head; public Transform[] legs = new Transform[0]; public float size = 1f; }

        public Beast[] animals = new Beast[0];
        [Tooltip("De onde até onde andam, em metros a partir do meio da pista.")]
        public float reach = 19f;
        public float walkSpeed = 4.5f, runSpeed = 17f, spacing = 3.6f, restSeconds = 5f;
        public float touch = 2.3f, keepSpeed = 0.62f, flyHeight = 9f, flySeconds = 1.7f;
        [Tooltip("Placa que aparece quando o jogador atropela.")]
        public WarningSign sign;
        [Tooltip("Quantos nós antes da travessia o jogador volta.")]
        public int nodesBack = 8;
        public float respawnDelay = 0.28f;

        private readonly SceneryHit _hit = new SceneryHit();
        private float _head, _rest, _hurry, _back = -1f, _step;
        private RaceParticipant _guilty;
        private int _dir = 1;
        private float[] _fly;
        private Vector3[] _from, _throw;
        public int Hits { get { return _hit.Count; } }
        /// <summary>Quantas vezes o jogador voltou por atropelar (para os testes).</summary>
        public int Returns { get; private set; }

        private void Start()
        {
            _fly = new float[animals.Length];
            _from = new Vector3[animals.Length];
            _throw = new Vector3[animals.Length];
            for (int i = 0; i < _fly.Length; i++) _fly[i] = -1f;
            _head = -reach;
            Place();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_hurry > 0f) _hurry -= dt;
            float speed = _hurry > 0f ? runSpeed : walkSpeed;
            _step += dt * (_hurry > 0f ? 19f : 7f);
            if (_rest > 0f) _rest -= dt;
            else _head += speed * dt;
            // a fila inteira chegou: descansa e volta
            if (_head - (animals.Length - 1) * spacing > reach) { _head = -reach; _dir = -_dir; _rest = restSeconds; _hurry = 0f; }
            Place();

            if (_back < 0f) return;
            _back -= dt;
            if (_back < 0f) SendBack();
        }

        private void SendBack()
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant p = _guilty; _guilty = null;
            if (d == null || p == null || d.track == null) return;
            Vector3 seen = p.lastTrackPosition;
            p.lastTrackPosition = d.track.GetActiveNode(d.track.ClosestActiveNodeFull(transform.position) - nodesBack).position;
            if (d.ResetToTrack(p)) Returns++;
            else p.lastTrackPosition = seen;
        }

        private void Place()
        {
            for (int i = 0; i < animals.Length; i++)
            {
                Beast b = animals[i];
                float x = Mathf.Clamp(_head - i * spacing, -reach, reach), phase = _step + i * 1.7f;
                bool walking = _rest <= 0f && x > -reach && x < reach, run = walking && _hurry > 0f;
                Vector3 local = new Vector3(x * _dir, walking ? Mathf.Abs(Mathf.Sin(phase)) * (run ? 0.5f : 0.10f) : 0f, (Mathf.Abs(x) >= reach ? 1f : 0f) * (i - animals.Length * 0.5f) * 1.6f);
                Vector3 pos = transform.TransformPoint(local);
                Quaternion rot = transform.rotation * Quaternion.Euler(run ? Mathf.Sin(phase) * 9f : 0f, 90f * _dir, walking ? Mathf.Sin(phase) * 3f : 0f);
                bool flying = false;
                if (_fly[i] >= 0f)
                {
                    _fly[i] += Time.deltaTime / flySeconds;
                    float t = _fly[i];
                    if (t >= 1.5f) _fly[i] = -1f;
                    else if (t >= 1f) pos = Vector3.Lerp(_from[i] + _throw[i], pos, Mathf.SmoothStep(0f, 1f, (t - 1f) * 2f));
                    else
                    {
                        flying = true;
                        pos = _from[i] + _throw[i] * t + Vector3.up * (4f * t * (1f - t) * flyHeight);
                        rot = rot * Quaternion.Euler(t * 720f, t * 360f, 0f);
                    }
                }
                b.body.SetPositionAndRotation(pos, rot);
                // trote: as patas em diagonal andam juntas; no ar, pedala
                for (int l = 0; l < b.legs.Length; l++)
                    b.legs[l].localRotation = Quaternion.Euler(walking || flying ? Mathf.Sin((flying ? Time.time * 24f : phase) + (l == 0 || l == 3 ? 0f : Mathf.PI)) * (run || flying ? 46f : 27f) : 0f, 0f, 0f);
                if (b.head != null)
                    b.head.localRotation = walking ? Quaternion.Euler(Mathf.Sin(phase * 2f) * 4f, 0f, 0f)
                        : Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(Time.time * 0.5f + i * 2f)) * 24f, Mathf.Sin(Time.time * 0.7f + i * 3f) * 22f, 0f);
            }
        }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null || (p.bodyRigidbody.position - transform.position).sqrMagnitude > 900f || !_hit.Ready(p)) continue;
                for (int i = 0; i < animals.Length; i++)
                {
                    if (_fly[i] >= 0f) continue;
                    Vector3 d = animals[i].body.position - p.bodyRigidbody.position;
                    if (Mathf.Abs(d.y) > 2f) continue;   // pulou por cima
                    d.y = 0f;
                    if (d.sqrMagnitude > touch * touch) continue;
                    Vector3 v = p.sphereRigidbody.linearVelocity;
                    v.y = 0f;
                    _fly[i] = 0f;
                    _from[i] = animals[i].body.position;
                    _throw[i] = Vector3.ClampMagnitude(v * 0.7f, 26f);
                    _hurry = 6f;
                    bool mine = p.IsLocalPlayer;
                    _hit.Push(p, Vector3.zero, mine ? 0.35f : keepSpeed, mine ? 2.5f : 0.5f, 0.9f);
                    if (mine && _guilty == null)
                    {
                        _guilty = p; _back = respawnDelay;
                        if (sign != null) sign.Show();
                    }
                    break;
                }
            }
        }
    }
}
