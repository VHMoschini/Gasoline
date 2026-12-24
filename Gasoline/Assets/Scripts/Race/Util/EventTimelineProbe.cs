using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Events;
using Gasoline.Track;

namespace Gasoline.Util
{
    /// <summary>
    /// Ferramenta de level design (não vai para o jogo): registra a linha do tempo dos
    /// eventos de pista e ONDE estavam o jogador e o líder em cada momento.
    ///
    /// Para cada ação (<see cref="TrackAction"/>) que executa, cada TrackEventFired e cada
    /// troca de fase do mapa, escreve no Console uma linha <c>[EventProbe]</c> com: tempo de
    /// corrida, volta e velocidade do jogador e do líder, e para cada ponto observado
    /// (<see cref="watchPoints"/>): distância em linha reta do jogador e do líder, distância
    /// ao longo do traçado, e se o ponto está dentro do frustum da câmera principal
    /// (e se há linha de visão livre).
    ///
    /// Também tira screenshots automáticos quando uma ação com nome listado em
    /// <see cref="shots"/> executa (com atraso opcional).
    ///
    /// Uso: em play mode, adicione num GameObject qualquer e preencha os nomes dos objetos
    /// do evento (ex.: "WP_0_IMPACT", "BlastEpicenter"). Ver EVENTOS_DE_PISTA.md, "Como medir".
    /// </summary>
    public class EventTimelineProbe : MonoBehaviour
    {
        /// <summary>Screenshot automático ligado a uma ação.</summary>
        [System.Serializable]
        public class ShotRule
        {
            [Tooltip("Nome do GameObject da ação (ex.: Action_ViaductTelegraph).")]
            public string actionName;
            [Tooltip("Arquivo PNG (caminho relativo ao projeto).")]
            public string file;
            [Tooltip("Segundos depois da execução da ação.")]
            public float offset;
            [HideInInspector] public bool done;
        }

        [Tooltip("Nomes de GameObjects que marcam o ponto de cada evento.")]
        public string[] watchPoints = new string[0];

        [Tooltip("Screenshots automáticos.")]
        public List<ShotRule> shots = new List<ShotRule>();

        [Tooltip("Também registra uma amostra a cada N segundos (0 = não).")]
        public float sampleEvery = 0f;

        private readonly Dictionary<TrackAction, bool> _seen = new Dictionary<TrackAction, bool>();
        private readonly List<KeyValuePair<float, string>> _pending = new List<KeyValuePair<float, string>>();
        private readonly List<KeyValuePair<float, ShotRule>> _pendingShots = new List<KeyValuePair<float, ShotRule>>();
        private Transform[] _points;
        private float _nextSample;

        private void OnEnable()
        {
            RaceSignals.TrackEventFired += OnTrackEvent;
            RaceSignals.MapPhaseChanged += OnPhase;
        }

        private void OnDisable()
        {
            RaceSignals.TrackEventFired -= OnTrackEvent;
            RaceSignals.MapPhaseChanged -= OnPhase;
        }

        private void Start()
        {
            ResolvePoints();
            TrackAction[] all = FindObjectsByType<TrackAction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++) _seen[all[i]] = all[i].HasExecuted;
        }

        /// <summary>Procura de novo os objetos de <see cref="watchPoints"/> (inclusive inativos).</summary>
        public void ResolvePoints()
        {
            _points = new Transform[watchPoints.Length];
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int w = 0; w < watchPoints.Length; w++)
                for (int i = 0; i < all.Length; i++)
                    if (all[i].name == watchPoints[w]) { _points[w] = all[i]; break; }
        }

        private void Update()
        {
            List<TrackAction> keys = new List<TrackAction>(_seen.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                TrackAction a = keys[i];
                if (a == null || _seen[a] || !a.HasExecuted) continue;
                _seen[a] = true;
                float due = Time.time + a.delay;
                _pending.Add(new KeyValuePair<float, string>(due, "ACTION " + a.name + (a.delay > 0f ? " (delay " + a.delay.ToString("0.0", CultureInfo.InvariantCulture) + ")" : "")));
                for (int s = 0; s < shots.Count; s++)
                    if (!shots[s].done && shots[s].actionName == a.name)
                    {
                        shots[s].done = true;
                        _pendingShots.Add(new KeyValuePair<float, ShotRule>(due + shots[s].offset, shots[s]));
                    }
            }

            for (int i = _pending.Count - 1; i >= 0; i--)
                if (Time.time >= _pending[i].Key) { Log(_pending[i].Value); _pending.RemoveAt(i); }

            for (int i = _pendingShots.Count - 1; i >= 0; i--)
                if (Time.time >= _pendingShots[i].Key)
                {
                    ShotRule r = _pendingShots[i].Value;
                    ScreenCapture.CaptureScreenshot(r.file);
                    Log("SHOT " + r.file);
                    _pendingShots.RemoveAt(i);
                }

            if (sampleEvery > 0f && Time.time >= _nextSample)
            {
                _nextSample = Time.time + sampleEvery;
                RaceDirector d = RaceDirector.Instance;
                if (d != null && d.IsRacing) Log("SAMPLE");
            }
        }

        private void OnTrackEvent(string id, string msg) { Log("EVENT " + id + (string.IsNullOrEmpty(msg) ? "" : " \"" + msg + "\"")); }
        private void OnPhase(string id) { Log("PHASE " + id); }

        private void Log(string what)
        {
            RaceDirector d = RaceDirector.Instance;
            StringBuilder sb = new StringBuilder();
            sb.Append("[EventProbe] t=").Append(d != null ? d.RaceTime.ToString("0.0", CultureInfo.InvariantCulture) : "-");
            sb.Append(" ").Append(what);
            if (d == null) { Debug.Log(sb.ToString()); return; }

            RaceParticipant player = d.LocalPlayer;
            RaceParticipant leader = d.Leader;
            AppendCar(sb, "player", player);
            if (leader != player) AppendCar(sb, "leader", leader);
            else sb.Append(" | leader=player");

            Camera cam = Camera.main;
            if (_points == null) ResolvePoints();
            for (int w = 0; w < _points.Length; w++)
            {
                Transform t = _points[w];
                if (t == null) continue;
                Vector3 p = t.position;
                sb.Append(" || ").Append(watchPoints[w]).Append(':');
                if (player != null) sb.Append(" dP=").Append(F(Vector3.Distance(player.transform.position, p))).Append(" trkP=").Append(F(TrackAhead(d.track, player, p)));
                if (leader != null && leader != player) sb.Append(" dL=").Append(F(Vector3.Distance(leader.transform.position, p))).Append(" trkL=").Append(F(TrackAhead(d.track, leader, p)));
                if (cam != null)
                {
                    Vector3 v = cam.WorldToViewportPoint(p);
                    bool inside = v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f;
                    sb.Append(" frustum=").Append(inside ? "SIM" : "NAO");
                    sb.Append(" vp=(").Append(v.x.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                      .Append(v.y.ToString("0.00", CultureInfo.InvariantCulture)).Append(')');
                    Vector3 dir = Vector3.ProjectOnPlane(p - cam.transform.position, Vector3.up);
                    Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
                    sb.Append(" ang=").Append(F(Vector3.SignedAngle(fwd, dir, Vector3.up)));
                    RaycastHit hit;
                    // começa 12 m à frente da câmera para não bater no próprio carro
                    Vector3 to = p + Vector3.up * 4f - cam.transform.position;
                    Vector3 start = cam.transform.position + to.normalized * 12f;
                    bool blocked = Physics.Linecast(start, p + Vector3.up * 4f, out hit, ~0, QueryTriggerInteraction.Ignore)
                                   && hit.distance < to.magnitude - 12f - 25f;
                    sb.Append(" LOS=").Append(blocked ? "bloq(" + hit.collider.name + ")" : "livre");
                }
            }
            Debug.Log(sb.ToString());
        }

        private static void AppendCar(StringBuilder sb, string label, RaceParticipant p)
        {
            if (p == null) return;
            Rigidbody r = p.bodyRigidbody != null ? p.bodyRigidbody : p.sphereRigidbody;
            float v = r != null ? r.linearVelocity.magnitude : 0f;
            sb.Append(" | ").Append(label).Append('=').Append(p.displayName)
              .Append(" lap=").Append(p.lap).Append(" prog=").Append(p.Progress.ToString("0.000", CultureInfo.InvariantCulture))
              .Append(" v=").Append(F(v)).Append("m/s pos=(").Append(F(p.transform.position.x)).Append(',').Append(F(p.transform.position.z)).Append(')')
              .Append(" P").Append(p.racePosition);
        }

        private static float TrackAhead(TrackDefinition track, RaceParticipant p, Vector3 point)
        {
            if (track == null || track.ActiveNodeCount == 0) return -1f;
            int node = track.ClosestActiveNodeFull(point);
            float f = p.Progress - Mathf.Floor(p.Progress);
            return track.DistanceAhead(f, track.ActiveNodeFraction(node));
        }

        private static string F(float x) { return x.ToString("0", CultureInfo.InvariantCulture); }
    }
}
