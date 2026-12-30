using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Tábua pendurada que sobe e desce na boca de um atalho, sempre no mesmo ritmo: passa quem acerta a hora. Antes de cair ela
    /// dá uma subidinha e treme, que é o aviso. Não tem colisor sólido: quem bate volta para trás e perde o embalo. Para os
    /// rivais ela abre sozinha, então ir colado neles também funciona. O +Z é o sentido de quem entra.
    /// </summary>
    public class DropGate : MonoBehaviour
    {
        public Transform board;
        public float raise = 9.5f, openSeconds = 1.5f, shutSeconds = 1.5f, moveSeconds = 0.35f, warnSeconds = 0.45f, halfWidth = 4f;
        private readonly SceneryHit _hit = new SceneryHit();
        private Vector3 _rest;
        private float _clock, _open = 1f;
        public int Hits { get { return _hit.Count; } }

        private void Start() { _rest = board.localPosition; }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars; bool under = false, bot = false;
            float cycle = openSeconds + shutSeconds + 2f * moveSeconds;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null || p.bodyRigidbody == null) continue;
                Vector3 l = transform.InverseTransformPoint(p.bodyRigidbody.position);
                if (Mathf.Abs(l.x) > halfWidth + 1f || l.y < -3f || l.y > 8f || l.z < -26f || l.z > 11f) continue;
                AIDriver ai = p.GetComponent<AIDriver>();
                if (ai != null && ai.enabled) { bot = true; continue; }
                if (l.z > 1.5f) { under = true; continue; }      // já passou: não fecha em cima da câmera dele
                if (_open > 0.5f || Mathf.Abs(l.z) > 3.6f || !_hit.Ready(p)) continue;
                _hit.Push(p, transform.forward * -13f + Vector3.up * 3f, 0.05f, 1f, 0.9f);
                Gasoline.FX.CarCartoon.Of(p).Kick(-7f);
            }
            if (!(under && _open > 0.9f)) _clock = Mathf.Repeat(_clock + Time.fixedDeltaTime, cycle);
            float t = _clock, want = t < openSeconds ? 1f : t < openSeconds + moveSeconds ? 1f - Square((t - openSeconds) / moveSeconds) : t < openSeconds + moveSeconds + shutSeconds ? 0f : Mathf.SmoothStep(0f, 1f, (t - openSeconds - moveSeconds - shutSeconds) / moveSeconds);
            _open = bot ? Mathf.MoveTowards(_open, 1f, Time.fixedDeltaTime * 5f) : Mathf.MoveTowards(_open, want, Time.fixedDeltaTime * 6f);
        }

        private static float Square(float k) { return k * k; }

        private void Update()
        {
            float warn = Mathf.Clamp01((_clock - openSeconds + warnSeconds) / warnSeconds) * (_clock < openSeconds ? 1f : 0f);
            float land = _clock - openSeconds - moveSeconds, bump = land > 0f && land < 0.5f && _open < 0.1f ? Mathf.Abs(Mathf.Sin(land * 15f)) * Mathf.Exp(-land * 9f) * 0.8f : 0f;
            board.localPosition = _rest + Vector3.up * (_open * raise + warn * 1.1f + bump);
            board.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 42f) * warn * 2.2f);
        }
    }
}
