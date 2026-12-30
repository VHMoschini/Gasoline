using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.FX
{
    /// <summary>
    /// "Momentos de câmera" ligados aos efeitos da corrida. Extensão do Cinemachine 2
    /// na vcam do carro (CM vcam1), ao lado do SpeedCameraFX (que cuida do FOV pela
    /// velocidade, do damping e do offset lateral do drift).
    ///
    ///  1. Contagem regressiva: vcam de apresentação orbitando o carro; no "GO" volta
    ///     para a câmera de corrida com blend curto e um zoom-in rápido.
    ///  2. Boost: dolly para trás e para baixo (o FOV kick fica no SpeedCameraFX).
    ///  3. Drift longo: dutch (roll) leve para o lado da curva.
    ///  4. Aterrissagem e batida forte: "punch" de mola na posição e no FOV
    ///     (o trauma do tremor continua no SpeedCameraFX/CameraShaker).
    ///  5. Evento grande: look-at assist. TelegraphAction chama FocusDanger() e a câmera
    ///     vira alguns graus para o perigo, sem tirar o controle do jogador.
    ///  6. Ultrapassagem: micro-zoom e "pop" do texto de posição do HUD.
    ///  7. Chegada: órbita de vitória lenta em volta do carro.
    ///
    /// Tudo é só no cliente: não toca em Time.timeScale, física nem lógica da corrida.
    /// Gatilhos vêm só do CarFeelState e dos RaceSignals (leitura). Tudo é multiplicado
    /// por FXQuality.Motion (opção "reduzir movimento").
    /// </summary>
    [AddComponentMenu("")] // adicionado pelo GasolineFXSetup
    [DefaultExecutionOrder(-120)]
    public class CameraMoments : CinemachineExtension
    {
        public CarFeelState state;

        [Header("1. Apresentação (contagem regressiva)")]
        public bool introOrbit = true;
        public float introRadius = 7.5f;
        public float introHeight = 2.4f;
        [Tooltip("Graus por segundo.")]
        public float introSpeed = 38f;
        public float introBlendSeconds = 0.9f;
        [Tooltip("Zoom-in no GO (graus de FOV a menos, volta em 0.5 s).")]
        public float goZoom = 7f;

        [Header("2. Boost")]
        public float boostDollyBack = 1.3f;
        public float boostDollyDown = 0.3f;
        public float boostIn = 0.18f;
        public float boostOut = 0.9f;

        [Header("3. Drift")]
        public float driftDutch = 3.5f;
        [Tooltip("Drift só conta como 'longo' depois disso (s).")]
        public float driftDelay = 0.45f;

        [Header("4. Punch (aterrissagem/batida)")]
        public float punchPerMS = 0.045f;
        public float punchMax = 0.7f;
        public float punchStiffness = 220f;
        public float punchDamping = 16f;

        [Header("5. Look-at de evento")]
        [Tooltip("Graus máximos de giro para o perigo.")]
        public float assistMaxDeg = 14f;
        [Tooltip("Só vira se o perigo estiver dentro deste ângulo da frente da câmera.")]
        public float assistMaxAngle = 80f;
        public float assistMaxDistance = 450f;

        [Header("6. Ultrapassagem")]
        public float overtakeZoom = 3.5f;
        public float hudPop = 0.35f;

        [Header("7. Vitória")]
        public bool victoryOrbit = true;
        public float victoryRadius = 9f;
        public float victoryHeight = 3f;
        public float victorySpeed = 22f;

        // ------------------------------------------------------------------

        private static readonly List<CameraMoments> Active = new List<CameraMoments>();

        private CinemachineVirtualCamera _vcam;
        private CinemachineVirtualCamera _orbit;
        private float _orbitAngle;
        private float _orbitRadius, _orbitHeight, _orbitSpeed;
        private bool _intro, _victory;

        private float _boostT = -1f, _boost;
        private float _dutch, _dutchVel;
        private float _punch, _punchVel;
        private float _zoom, _zoomVel;           // FOV negativo de GO/ultrapassagem
        private float _assistW, _assistUntil = -1f;
        private Vector3 _assistPoint;
        private int _lastPlace = -1;
        private RectTransform _hudPos;
        private float _hudPopT = -1f;

        // ------------------------------------------------------------------
        // API para eventos
        // ------------------------------------------------------------------

        /// <summary>Pede ao jogador local para "olhar" para um perigo por alguns segundos.</summary>
        public static void FocusDanger(Vector3 point, float seconds)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                CameraMoments m = Active[i];
                if (m == null || !m.isActiveAndEnabled) continue;
                m._assistPoint = point;
                m._assistUntil = Time.time + seconds;
            }
        }

        // ------------------------------------------------------------------

        protected override void Awake()
        {
            base.Awake();
            _vcam = GetComponent<CinemachineVirtualCamera>();
            if (state == null) state = GetComponentInParent<CarFeelState>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Active.Contains(this)) Active.Add(this);
            RaceSignals.RaceStarted += OnRaceStarted;
            RaceSignals.ParticipantFinished += OnFinished;
            if (state != null)
            {
                state.BoostStarted += OnBoost;
                state.Landed += OnLanded;
                state.Impact += OnImpact;
            }
        }

        private void OnDisable()
        {
            Active.Remove(this);
            RaceSignals.RaceStarted -= OnRaceStarted;
            RaceSignals.ParticipantFinished -= OnFinished;
            if (state != null)
            {
                state.BoostStarted -= OnBoost;
                state.Landed -= OnLanded;
                state.Impact -= OnImpact;
            }
            if (_orbit != null) _orbit.gameObject.SetActive(false);
        }

        protected override void OnDestroy()
        {
            if (_orbit != null) Destroy(_orbit.gameObject);
            base.OnDestroy();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            RaceDirector d = RaceDirector.Instance;
            if (introOrbit && d != null && !d.IsRacing && state != null)
                StartOrbit(introRadius, introHeight, introSpeed, false);
        }

        // ------------------------------------------------------------------
        // Gatilhos
        // ------------------------------------------------------------------

        private void OnRaceStarted()
        {
            if (!_intro) return;
            EndOrbit(introBlendSeconds);
            _zoom = goZoom * Motion;
            _zoomVel = 0f;
        }

        private void OnFinished(RaceParticipant p, int place)
        {
            if (!victoryOrbit || p == null || !p.IsLocalPlayer) return;
            if (state != null && state.Participant != p) return;
            StartOrbit(victoryRadius, victoryHeight, victorySpeed, true);
        }

        private void OnBoost() { _boostT = 0f; }

        private void OnLanded(float vy)
        {
            if (vy < 4f) return;
            Kick(vy * punchPerMS);
        }

        private void OnImpact(Vector3 point, Vector3 normal, float dv)
        {
            if (dv < 6f) return;
            Kick(dv * punchPerMS * 0.8f);
        }

        private void Kick(float amount)
        {
            _punchVel -= Mathf.Min(amount, punchMax) * punchStiffness * 0.12f * Motion;
        }

        private static float Motion { get { return FXQuality.Motion; } }

        // ------------------------------------------------------------------
        // Órbita (apresentação e vitória) com uma vcam extra de prioridade maior
        // ------------------------------------------------------------------

        private void StartOrbit(float radius, float height, float speed, bool victory)
        {
            if (_vcam == null || state == null) return;
            if (_orbit == null)
            {
                GameObject go = new GameObject("CM_Moments_Orbit");
                _orbit = go.AddComponent<CinemachineVirtualCamera>();
                _orbit.m_Lens = _vcam.m_Lens;
                _orbit.m_StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
            }
            _orbitRadius = radius;
            _orbitHeight = height;
            _orbitSpeed = speed * Mathf.Lerp(0.4f, 1f, Motion);
            _intro = !victory;
            _victory = victory;
            _orbit.Priority = _vcam.Priority + 50;
            // começa de frente (apresentação) ou atrás (vitória) e gira
            _orbitAngle = victory ? 180f : 20f;
            PlaceOrbit(0f);
            _orbit.gameObject.SetActive(true);
            SetBlend(victory ? 1.2f : 0f);
        }

        private void EndOrbit(float blend)
        {
            _intro = false;
            _victory = false;
            if (_orbit == null) return;
            SetBlend(blend);
            _orbit.gameObject.SetActive(false);
        }

        private static void SetBlend(float seconds)
        {
            CinemachineBrain brain = CinemachineCore.Instance.BrainCount > 0 ? CinemachineCore.Instance.GetActiveBrain(0) : null;
            if (brain == null) return;
            brain.m_DefaultBlend = seconds <= 0f
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0f)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, seconds);
        }

        private void PlaceOrbit(float dt)
        {
            Transform car = state.transform;
            _orbitAngle += _orbitSpeed * dt;
            Vector3 fwd = Vector3.ProjectOnPlane(car.forward, Vector3.up);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 dir = Quaternion.AngleAxis(_orbitAngle, Vector3.up) * fwd;
            Vector3 target = car.position + Vector3.up * 0.9f;
            Vector3 pos = target + dir * _orbitRadius + Vector3.up * _orbitHeight;
            _orbit.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
        }

        // ------------------------------------------------------------------

        private void LateUpdate()
        {
            if (!Application.isPlaying || state == null) return;
            float dt = Time.deltaTime;

            if ((_intro || _victory) && _orbit != null) PlaceOrbit(dt);

            // boost: envelope de entrada rápida e saída lenta
            if (_boostT >= 0f)
            {
                _boostT += dt;
                if (_boostT < boostIn) { float u = _boostT / boostIn; _boost = u * u * (3f - 2f * u); }
                else
                {
                    float u = Mathf.Clamp01((_boostT - boostIn) / boostOut);
                    _boost = state.IsBoosting && u < 0.35f ? 1f : (1f - u) * (1f - u);
                    if (u >= 1f) _boostT = -1f;
                }
            }
            else _boost = 0f;

            // dutch no drift longo, para o lado da curva
            float dTarget = 0f;
            if (state.DriftTime > driftDelay)
                dTarget = -Mathf.Sign(state.SlipAngleDeg) * state.Drift01 * driftDutch;
            _dutch = Mathf.SmoothDamp(_dutch, dTarget, ref _dutchVel, 0.4f, Mathf.Infinity, dt);

            // mola do punch
            // em passos curtos: com quadro longo (abaixo de ~12 fps) a mola explode e a câmera sai do mapa para sempre
            for (float left = Mathf.Min(dt, 0.25f); left > 0f; left -= 0.02f)
            {
                float h = Mathf.Min(left, 0.02f);
                _punchVel += (-punchStiffness * _punch - punchDamping * _punchVel) * h;
                _punch += _punchVel * h;
            }
            _punch = Mathf.Clamp(_punch, -2f, 2f);

            // zoom de GO/ultrapassagem volta a zero
            _zoom = Mathf.SmoothDamp(_zoom, 0f, ref _zoomVel, 0.22f, Mathf.Infinity, dt);

            // look-at assist
            float wTarget = Time.time < _assistUntil ? 1f : 0f;
            _assistW = Mathf.MoveTowards(_assistW, wTarget, dt / (wTarget > _assistW ? 0.5f : 0.8f));

            // ultrapassagem: posição do jogador melhorou
            RaceParticipant p = state.Participant;
            if (p != null && !_intro && !_victory)
            {
                RaceDirector d = RaceDirector.Instance;
                if (d != null && d.IsRacing)
                {
                    if (_lastPlace > 0 && p.racePosition < _lastPlace)
                    {
                        _zoom = Mathf.Max(_zoom, overtakeZoom * Motion);
                        _hudPopT = 0f;
                    }
                    _lastPlace = p.racePosition;
                }
            }
            UpdateHudPop(dt);
        }

        private void UpdateHudPop(float dt)
        {
            if (_hudPopT < 0f) return;
            if (_hudPos == null)
            {
                Gasoline.UI.RaceHUD hud = FindFirstObjectByType<Gasoline.UI.RaceHUD>();
                if (hud != null && hud.positionText != null) _hudPos = hud.positionText.rectTransform;
                if (_hudPos == null) { _hudPopT = -1f; return; }
            }
            _hudPopT += dt;
            const float dur = 0.45f;
            float u = Mathf.Clamp01(_hudPopT / dur);
            // sobe rápido e volta com um leve overshoot
            float s = u < 0.25f ? Mathf.Sin(u / 0.25f * Mathf.PI * 0.5f) : Mathf.Cos((u - 0.25f) / 0.75f * Mathf.PI * 0.5f);
            _hudPos.localScale = Vector3.one * (1f + hudPop * s);
            if (u >= 1f) { _hudPos.localScale = Vector3.one; _hudPopT = -1f; }
        }

        // ------------------------------------------------------------------
        // Pipeline do Cinemachine
        // ------------------------------------------------------------------

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState camState, float deltaTime)
        {
            if (!Application.isPlaying) return;
            float m = Motion;

            if (stage == CinemachineCore.Stage.Body)
            {
                // recua na linha da mira: assim o boost e o pouso não mexem no ângulo da câmera
                Vector3 view = camState.HasLookAt ? (camState.ReferenceLookAt - camState.RawPosition).normalized
                                                  : camState.RawOrientation * Vector3.forward;
                camState.PositionCorrection += (view * (-boostDollyBack * _boost + _punch) + Vector3.down * (boostDollyDown * 0.3f * _boost)) * m;
            }
            else if (stage == CinemachineCore.Stage.Aim)
            {
                if (_assistW > 0.001f)
                {
                    Vector3 camPos = camState.CorrectedPosition;
                    Quaternion camRot = camState.CorrectedOrientation;
                    Vector3 to = _assistPoint - camPos;
                    float dist = to.magnitude;
                    Vector3 fwd = camRot * Vector3.forward;
                    if (dist > 1f && dist < assistMaxDistance)
                    {
                        float ang = Vector3.Angle(fwd, to);
                        if (ang < assistMaxAngle)
                        {
                            // peso cai com a distância e o giro nunca passa de assistMaxDeg
                            float w = _assistW * m * Mathf.Lerp(1f, 0.4f, dist / assistMaxDistance);
                            float deg = Mathf.Min(ang, assistMaxDeg) * w;
                            Quaternion look = Quaternion.LookRotation(to, Vector3.up);
                            Quaternion target = Quaternion.RotateTowards(camRot, look, deg);
                            camState.OrientationCorrection = camState.OrientationCorrection *
                                (Quaternion.Inverse(camRot) * target);
                        }
                    }
                }
            }
            else if (stage == CinemachineCore.Stage.Noise)
            {
                LensSettings lens = camState.Lens;
                lens.Dutch += _dutch * m;
                lens.FieldOfView = Mathf.Clamp(lens.FieldOfView - _zoom + _punch * 6f * m, 20f, 120f);
                camState.Lens = lens;
            }
        }
    }
}
