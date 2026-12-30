using System;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Proposals
{
    /// <summary>
    /// O grande acontecimento de um mapa: uma vez por corrida, quando o jogador passa de um ponto da volta escolhida.
    /// Move peças por um roteiro (iate, meteoro, tentáculo), troca o que está ligado na cena, muda o clima, solta uma onda
    /// que empurra os carros e abre uma rota nova (os bots passam a sorteá-la). Não escreve nada na tela.
    /// </summary>
    public class GrandEvent : MonoBehaviour
    {
        [Serializable]
        public class Actor
        {
            public Transform what;
            [Tooltip("Segundos desde o começo, posição e giro de cada parada.")]
            public float[] at = new float[0];
            public Vector3[] pos = new Vector3[0], euler = new Vector3[0];
            [Tooltip("Expoente do tempo entre paradas: 1 = constante, 2 = acelera, 0,5 = freia.")]
            public float[] ease = new float[0];
            public float bob, bobSpeed = 1f;
            [Tooltip("Graus por segundo enquanto se move.")]
            public Vector3 spin;
            public bool hiddenBefore, hiddenAfter;
        }

        [Serializable]
        public class Cue
        {
            public float at;
            public GameObject[] on = new GameObject[0], off = new GameObject[0];
            public ParticleSystem[] play = new ParticleSystem[0], stop = new ParticleSystem[0];
            public float shake, shakeSeconds = 0.6f;
            [Tooltip("Metros em que o tremor some. 0 = igual em toda a pista.")]
            public float shakeReach;
            [NonSerialized] public bool done;
        }

        [Header("Quando")]
        public TrackDefinition track;
        public int lap = 2;
        [Range(0f, 1f)] public float fraction = 0.5f;

        [Header("O que acontece")]
        public Actor[] actors = new Actor[0];
        public Cue[] cues = new Cue[0];
        public Tentacle tentacle;
        [Tooltip("Pose do tentáculo no tempo: 0 = armado, 1 = batendo.")]
        public AnimationCurve tentaclePose = new AnimationCurve();
        public Torrent torrent;
        public float torrentAt;

        [Header("Rota que se abre")]
        public RouteChooser chooser;
        public float routeAt;
        [Range(0f, 1f)] public float botChance = 0.6f;

        [Header("Onda que empurra")]
        public float waveAt = -1f;
        public Vector3 waveCenter;
        public float waveReach = 60f, waveSpeed = 60f, wavePush = 12f, waveLift = 5f;

        [Header("Clima (duração 0 = não muda)")]
        public float weatherAt;
        public float weatherSeconds;
        public Light sun;
        public float sunIntensity = 0.5f;
        public Color ambient = Color.gray, fog = Color.gray, skyTop = Color.gray, skyMid = Color.gray;
        public float fogDensity = 0.003f;

        [Tooltip("Quanto a pista fica molhada no fim da mudança de clima (0 a 1).")]
        [Range(0f, 1f)] public float wet;
        private static readonly int WetId = Shader.PropertyToID("_NovoWet");

        [Tooltip("Chuva e poeira que acompanham a câmera.")]
        public Transform followCamera;

        private readonly SceneryHit _hit = new SceneryHit();
        private float _t = -1f, _sun0, _fog0d;
        private Color _amb0, _fog0, _top0, _mid0;
        private Material _sky;
        private Vector3[] _spun;

        public bool Started { get { return _t >= 0f; } }
        public float Clock { get { return _t; } }
        public int Hits { get { return _hit.Count; } }

        private void Start()
        {
            _spun = new Vector3[actors.Length];
            Shader.SetGlobalFloat(WetId, 0f);
            for (int i = 0; i < actors.Length; i++)
            {
                if (actors[i].what == null) continue;
                Pose(i, 0f);
                if (actors[i].hiddenBefore) actors[i].what.gameObject.SetActive(false);
            }
        }

        private bool Due()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || !d.IsRacing) return false;
            RaceParticipant p = d.LocalPlayer != null && !d.LocalPlayer.finished ? d.LocalPlayer : d.Leader;
            return p != null && (p.lap > lap || p.Progress >= lap + fraction);
        }

        private void FixedUpdate()
        {
            if (_t < 0f)
            {
                if (!Due()) { Bob(); return; }
                Begin();
            }
            float was = _t;
            _t += Time.fixedDeltaTime;
            for (int i = 0; i < actors.Length; i++) if (actors[i].what != null) Pose(i, _t);
            for (int i = 0; i < cues.Length; i++) if (!cues[i].done && _t >= cues[i].at) Fire(cues[i]);
            if (tentacle != null) tentacle.pose = tentaclePose.Evaluate(_t);
            if (torrent != null && was < torrentAt && _t >= torrentAt) torrent.Begin();
            if (chooser != null && _t >= routeAt) chooser.botChance = botChance;
            if (waveAt >= 0f && _t >= waveAt && (_t - waveAt) * waveSpeed < waveReach) Wave((_t - waveAt) * waveSpeed);
            if (weatherSeconds > 0f && _t >= weatherAt && was - weatherAt < weatherSeconds) Weather(Mathf.SmoothStep(0f, 1f, (_t - weatherAt) / weatherSeconds));
        }

        private void LateUpdate()
        {
            Camera c = Camera.main;
            if (followCamera == null || !Started || c == null) return;
            Vector3 f = c.transform.forward; f.y = 0f;
            followCamera.position = c.transform.position + f.normalized * 16f + Vector3.up * 13f;
        }

        private void Bob()
        {
            for (int i = 0; i < actors.Length; i++) if (actors[i].bob > 0f && actors[i].what != null) Pose(i, 0f);
        }

        private void Begin()
        {
            _t = 0f;
            for (int i = 0; i < actors.Length; i++) if (actors[i].hiddenBefore && actors[i].what != null) actors[i].what.gameObject.SetActive(true);
            if (weatherSeconds <= 0f) return;
            _sun0 = sun != null ? sun.intensity : 1f; _amb0 = RenderSettings.ambientLight; _fog0 = RenderSettings.fogColor; _fog0d = RenderSettings.fogDensity;
            if (RenderSettings.skybox == null) return;
            _sky = new Material(RenderSettings.skybox); _top0 = _sky.GetColor("_Top"); _mid0 = _sky.GetColor("_Mid");
            RenderSettings.skybox = _sky;
        }

        private void OnDestroy() { Shader.SetGlobalFloat(WetId, 0f); if (_sky != null) Destroy(_sky); }

        private void Pose(int index, float t)
        {
            Actor a = actors[index];
            int n = a.at.Length;
            if (n == 0) return;
            int i = 0;
            while (i < n - 2 && t > a.at[i + 1]) i++;
            int j = Mathf.Min(i + 1, n - 1);
            float k = j == i ? 1f : Mathf.Clamp01((t - a.at[i]) / Mathf.Max(0.01f, a.at[j] - a.at[i])), e = i < a.ease.Length ? a.ease[i] : 1f;
            k = e < 0f ? Mathf.SmoothStep(0f, 1f, k) : e < 1f ? 1f - Mathf.Pow(1f - k, 1f / e) : Mathf.Pow(k, e);
            Vector3 p = Vector3.Lerp(a.pos[i], a.pos[j], k);
            Quaternion q = Quaternion.Slerp(Quaternion.Euler(a.euler[i]), Quaternion.Euler(a.euler[j]), k);
            bool over = t >= a.at[n - 1];
            if (a.bob > 0f)
            {
                float calm = 1f - Mathf.Clamp01((t - a.at[0]) / Mathf.Max(0.01f, a.at[n - 1] - a.at[0]));
                p.y += Mathf.Sin(Time.time * a.bobSpeed) * a.bob * calm;
                q *= Quaternion.Euler(Mathf.Sin(Time.time * a.bobSpeed * 0.7f) * calm, 0f, Mathf.Sin(Time.time * a.bobSpeed * 0.9f + 1f) * 1.4f * calm);
            }
            if (a.spin != Vector3.zero && !over) _spun[index] += a.spin * Time.fixedDeltaTime;
            if (_spun != null && _spun[index] != Vector3.zero) q *= Quaternion.Euler(_spun[index]);
            a.what.SetPositionAndRotation(p, q);
            if (over && a.hiddenAfter && a.what.gameObject.activeSelf && _t > 0f) a.what.gameObject.SetActive(false);
        }

        private void Fire(Cue c)
        {
            c.done = true;
            for (int i = 0; i < c.off.Length; i++) if (c.off[i] != null) c.off[i].SetActive(false);
            for (int i = 0; i < c.on.Length; i++) if (c.on[i] != null) c.on[i].SetActive(true);
            for (int i = 0; i < c.play.Length; i++) if (c.play[i] != null) c.play[i].Play(true);
            for (int i = 0; i < c.stop.Length; i++) if (c.stop[i] != null) c.stop[i].Stop(true);
            RaceDirector d = RaceDirector.Instance;
            if (c.shake <= 0f || d == null || d.LocalPlayer == null) return;
            float near = c.shakeReach <= 0f ? 1f : Mathf.Lerp(1f, 0.2f, Vector3.Distance(d.LocalPlayer.transform.position, waveCenter) / c.shakeReach);
            RaceSignals.RaiseCameraShake(c.shake * near, c.shakeSeconds);
        }

        private void Wave(float radius)
        {
            var cars = SceneryHit.Cars;
            for (int i = 0; i < cars.Count; i++)
            {
                RaceParticipant p = cars[i];
                if (p == null) continue;
                Vector3 d = p.bodyRigidbody.position - waveCenter;
                d.y = 0f;
                float far = d.magnitude;
                if (Mathf.Abs(far - radius) > 6f || !_hit.Ready(p)) continue;
                float k = Mathf.Lerp(1f, 0.35f, far / waveReach);
                _hit.Push(p, d.normalized * wavePush * k + Vector3.up * waveLift * k, 0.92f, 3f, 0.8f * k);
            }
        }

        private void Weather(float k)
        {
            Shader.SetGlobalFloat(WetId, wet * k);
            if (sun != null) sun.intensity = Mathf.Lerp(_sun0, sunIntensity, k);
            RenderSettings.ambientLight = Color.Lerp(_amb0, ambient, k);
            RenderSettings.fogColor = Color.Lerp(_fog0, fog, k);
            RenderSettings.fogDensity = Mathf.Lerp(_fog0d, fogDensity, k);
            if (_sky == null) return;
            _sky.SetColor("_Top", Color.Lerp(_top0, skyTop, k)); _sky.SetColor("_Mid", Color.Lerp(_mid0, skyMid, k)); _sky.SetColor("_Horizon", RenderSettings.fogColor);
        }
    }
}
