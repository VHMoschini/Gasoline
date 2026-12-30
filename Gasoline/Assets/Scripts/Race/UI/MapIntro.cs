using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Gasoline.Core;
using Gasoline.FX;
using Gasoline.Track;

namespace Gasoline.UI
{
    /// <summary>
    /// Abertura da corrida: cortes do mapa e, por último, a descida até o carro do jogador. Segura a fase
    /// Intro do RaceDirector enquanto roda. Tocar na tela pula. Quem já largou neste mapa vê só o corte
    /// do carro. Os cortes de cada mapa ficam no asset <see cref="MapIntroShots"/>; mapa sem cortes ganha
    /// dois, tirados do traçado.
    /// </summary>
    [DefaultExecutionOrder(-90)]   // depois do RaceDirector (-100), antes da órbita da contagem
    public class MapIntro : MonoBehaviour, IPointerDownHandler
    {
        public MapIntroShots shots;
        [Tooltip("Tudo o que aparece durante a abertura.")]
        public GameObject view;
        public RectTransform barTop, barBottom;
        public TextMeshProUGUI title, caption;
        [Tooltip("Partes do HUD que somem durante a abertura.")]
        public GameObject[] hideDuring = new GameObject[0];
        [Tooltip("Ignora toques no começo, para o toque da tela anterior não pular a abertura.")]
        public float skipAfter = 0.35f;

        private const int CameraPriority = 1000;
        private const float HudFade = 0.3f;

        private readonly List<MapIntroShots.Shot> _shots = new List<MapIntroShots.Shot>();
        private readonly List<CanvasGroup> _hidden = new List<CanvasGroup>();
        private RaceDirector _director;
        private CinemachineVirtualCamera _cam;
        private RaceParticipant _player;
        private bool _lens;
        private int _index = -1;
        private float _t, _total, _fade = -1f;

        public bool Playing { get; private set; }
        /// <summary>Corte atual. O último é sempre o do carro.</summary>
        public int ShotIndex { get { return _index; } }
        public int ShotCount { get { return _shots.Count + 1; } }

        private string SeenKey { get { return "gasoline.introSeen." + (_director.track != null ? _director.track.trackId : "?"); } }

        private void Awake()
        {
            _director = RaceDirector.Instance;
            view.SetActive(false);
            if (_director == null || !_director.autoStart || shots == null) return;

            if (PlayerPrefs.GetInt(SeenKey, 0) == 0) CollectShots();
            GameObject go = new GameObject("CM_MapIntro");
            _cam = go.AddComponent<CinemachineVirtualCamera>();
            _cam.Priority = CameraPriority;
            _cam.m_StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Never;

            for (int i = 0; i < hideDuring.Length; i++)
            {
                if (hideDuring[i] == null) continue;
                CanvasGroup g = hideDuring[i].GetComponent<CanvasGroup>();
                if (g == null) g = hideDuring[i].AddComponent<CanvasGroup>();
                _hidden.Add(g);
            }
            ShowHud(0f);

            Playing = true;
            _director.HoldIntro(true);
            view.SetActive(true);
            title.text = _director.track != null ? _director.track.displayName.ToUpper() : "";
        }

        private void Start()
        {
            if (!Playing) return;
            Next();
            UIMotion.Slide(title.rectTransform, new Vector2(-260f, 0f), 0.1f, 0.4f);
            UIMotion.Slide(caption.rectTransform, new Vector2(-260f, 0f), 0.2f, 0.4f);
        }

        private void OnEnable() { RaceSignals.RaceStarted += MarkSeen; }

        private void OnDisable()
        {
            RaceSignals.RaceStarted -= MarkSeen;
            if (Playing) End();
        }

        private void MarkSeen()
        {
            if (_director != null) PlayerPrefs.SetInt(SeenKey, 1);
        }

        public void OnPointerDown(PointerEventData e) { Skip(); }

        public void Skip()
        {
            if (Playing && _total >= skipAfter && Time.timeScale > 0f) End();
        }

        // ------------------------------------------------------------------

        private void Update()
        {
            if (_fade >= 0f)
            {
                _fade += Time.deltaTime;
                float u = Mathf.Clamp01(_fade / HudFade);
                ShowHud(u);
                if (u >= 1f) _fade = -1f;
            }
            if (!Playing) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) { Skip(); if (!Playing) return; }

            // o primeiro quadro depois de carregar é longo e comeria metade do corte
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _t += dt;
            _total += dt;
            if (_t >= Seconds)
            {
                if (_index >= _shots.Count) { End(); return; }
                Next();
            }
            Place();

            float bar = Mathf.SmoothStep(0f, 1f, _total / 0.35f);
            barTop.localScale = barBottom.localScale = new Vector3(1f, bar, 1f);
            title.alpha = Mathf.Clamp01(_total / 0.3f);
        }

        private bool OnCar { get { return _index >= _shots.Count; } }
        private float Seconds { get { return OnCar ? shots.carSeconds : _shots[_index].seconds; } }

        private void Next()
        {
            _index++;
            _t = 0f;
            _cam.PreviousStateIsValid = false;   // corte seco
            Place();
        }

        private void Place()
        {
            if (_player == null) _player = _director.LocalPlayer;
            if (!_lens && _player != null)
            {
                // alcance e planos de corte iguais aos da câmera do carro
                CinemachineVirtualCamera own = _player.GetComponentInChildren<CinemachineVirtualCamera>();
                if (own != null)
                {
                    _cam.m_Lens = own.m_Lens;
                    // acima também da órbita da contagem, que usa a prioridade da câmera do carro + 50
                    _cam.Priority = Mathf.Max(CameraPriority, own.Priority + 100);
                    _lens = true;
                }
            }

            float u = Mathf.Clamp01(_t / Seconds);
            Vector3 from, lookFrom, to, lookTo;
            float fov;
            if (OnCar)
            {
                CarShot(out from, out lookFrom, out to, out lookTo);
                fov = 50f;
                u = 1f - (1f - u) * (1f - u) * (1f - u);   // chega rápido e assenta no carro
            }
            else
            {
                MapIntroShots.Shot s = _shots[_index];
                from = s.from; lookFrom = s.lookFrom; to = s.to; lookTo = s.lookTo; fov = s.fov;
            }
            // "reduzir movimento": mesmo enquadramento final, com menos viagem
            u = Mathf.Lerp(1f, u, FXQuality.Motion);
            Vector3 pos = Vector3.Lerp(from, to, u);
            Vector3 dir = Vector3.Lerp(lookFrom, lookTo, u) - pos;
            if (dir.sqrMagnitude > 0.01f) _cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            _cam.m_Lens.FieldOfView = fov;
        }

        /// <summary>Desce da frente do grid até onde a órbita da contagem regressiva começa.</summary>
        private void CarShot(out Vector3 from, out Vector3 lookFrom, out Vector3 to, out Vector3 lookTo)
        {
            Vector3 car, fwd;
            if (_player != null) { car = _player.transform.position; fwd = _player.transform.forward; }
            else
            {
                Quaternion q;
                _director.track.GetGridPose(5, out car, out q);
                fwd = q * Vector3.forward;
            }
            fwd.y = 0f;
            fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 orbit = car + Vector3.up * 0.9f;
            lookTo = car - Vector3.up * 0.1f;   // a faixa de baixo é mais alta: o carro sobe no quadro
            to = orbit + Quaternion.AngleAxis(20f, Vector3.up) * fwd * 7.5f + Vector3.up * 2.4f;
            from = car + fwd * 24f + right * 4f + Vector3.up * 8f;
            lookFrom = car + fwd * 6f + Vector3.up;
        }

        // ------------------------------------------------------------------

        private void CollectShots()
        {
            TrackDefinition track = _director.track;
            if (track == null) return;
            MapIntroShots.Track own = shots.Find(track.trackId);
            if (own != null && own.shots.Count > 0) { _shots.AddRange(own.shots); return; }
            if (track.ActiveNodeCount < 8) return;
            for (int i = 0; i < 2; i++)
            {
                int n = Mathf.RoundToInt(track.ActiveNodeCount * (i == 0 ? 0.3f : 0.7f));
                TrackNode a = track.GetActiveNode(n), b = track.GetActiveNode(n + 4), c = track.GetActiveNode(n + 8);
                MapIntroShots.Shot s = new MapIntroShots.Shot();
                s.from = a.position + Vector3.up * 9f;
                s.to = b.position + Vector3.up * 6f;
                s.lookFrom = b.position + Vector3.up;
                s.lookTo = c.position + Vector3.up;
                _shots.Add(s);
            }
        }

        private void End()
        {
            Playing = false;
            if (view != null) view.SetActive(false);
            if (_cam != null)
            {
                // do carro para a órbita desliza; de um corte longe dali, corta
                CinemachineBrain brain = CinemachineCore.Instance.BrainCount > 0 ? CinemachineCore.Instance.GetActiveBrain(0) : null;
                if (brain != null)
                    brain.m_DefaultBlend = OnCar
                        ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 0.6f)
                        : new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f);
                _cam.gameObject.SetActive(false);
                Destroy(_cam.gameObject, 1f);
            }
            _fade = 0f;
            if (!isActiveAndEnabled) ShowHud(1f);
            if (_director != null) _director.HoldIntro(false);
        }

        private void ShowHud(float alpha)
        {
            for (int i = 0; i < _hidden.Count; i++)
            {
                if (_hidden[i] == null) continue;
                _hidden[i].alpha = alpha;
                _hidden[i].blocksRaycasts = alpha > 0f;
            }
        }
    }
}
