using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Events
{
    /// <summary>
    /// O COLOSSO.
    ///
    /// Faz uma criatura/máquina gigante entrar em cena andando por uma sequência de
    /// pontos, tremer o chão a cada passo e, ao chegar no ponto de impacto,
    /// disparar as ações do estrago (o colapso da ponte, os escombros, o desvio).
    /// Depois ela segue andando e sai do mapa.
    ///
    /// O prefab do gigante é um campo: troque por qualquer modelo (King Kong,
    /// um mech, um guindaste ambulante) sem tocar no código.
    /// </summary>
    public class GiantRampageAction : TrackAction
    {
        [Header("O gigante")]
        [Tooltip("Objeto já na cena (desativado) ou prefab instanciado na hora.")]
        public GameObject giant;
        public GameObject giantPrefab;
        public Transform spawnPoint;

        [Header("Caminho")]
        [Tooltip("Pontos por onde o gigante caminha, em ordem.")]
        public Transform[] waypoints = new Transform[0];
        [Min(0.5f)] public float walkSpeed = 9f;
        [Min(10f)] public float turnSpeed = 120f;

        [Header("Passos")]
        [Tooltip("Segundos entre passos. Cada passo sacode a câmera.")]
        [Min(0.1f)] public float stepInterval = 1.1f;
        public float stepShakeStrength = 0.55f;
        public float stepShakeDuration = 0.35f;
        public AudioSource stepSound;
        public ParticleSystem stepDust;

        [Header("Impacto")]
        [Tooltip("Índice do waypoint em que o estrago acontece.")]
        public int impactWaypointIndex = 1;

        [Tooltip("Ações disparadas no impacto: o colapso, o desvio, o aviso no HUD.")]
        public List<TrackAction> impactActions = new List<TrackAction>();

        public float impactShakeStrength = 2f;
        public float impactShakeDuration = 2.5f;

        /// <summary>eventId que libera o impacto; vazio = impacta ao chegar ao ponto.</summary>
        [Tooltip("Opcional. Se preenchido, o gigante chega ao ponto de impacto e ESPERA até um " +
                 "TrackEventTrigger publicar este eventId (ex.: um gatilho OnTrackDistance a ~2 s do " +
                 "carro-alvo). Assim a caminhada é o aviso e o impacto cai na hora certa para quem vem. " +
                 "Vazio = impacta assim que chega (comportamento antigo).")]
        public string releaseImpactOnEventId = "";

        /// <summary>Tempo máximo de espera no ponto de impacto antes de impactar sem o evento.</summary>
        [Tooltip("Segurança: se o evento de liberação não vier em tantos segundos, impacta mesmo assim.")]
        [Min(0f)] public float maxHoldSeconds = 20f;

        [Header("Saída")]
        [Tooltip("Esconde o gigante alguns segundos depois do último waypoint.")]
        public float hideAfterSeconds = 4f;

        private GameObject _instance;
        private bool _released;

        /// <summary>Libera o impacto de um gigante que está esperando (mesmo efeito do evento de liberação).</summary>
        public void ReleaseImpact() { _released = true; }

        private void OnEnable() { RaceSignals.TrackEventFired += OnTrackEvent; }
        private void OnDisable() { RaceSignals.TrackEventFired -= OnTrackEvent; }

        private void OnTrackEvent(string id, string message)
        {
            if (!string.IsNullOrEmpty(releaseImpactOnEventId) && id == releaseImpactOnEventId)
                _released = true;
        }

        protected override void Execute()
        {
            _instance = giant;

            if (_instance == null && giantPrefab != null)
            {
                Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
                Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;
                _instance = Instantiate(giantPrefab, pos, rot);
            }

            if (_instance == null)
            {
                Debug.LogWarning("[GiantRampageAction] Sem gigante configurado. Só as ações de impacto vão rodar.");
                FireImpact();
                return;
            }

            _instance.SetActive(true);

            if (spawnPoint != null)
                _instance.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            StartCoroutine(Walk());
        }

        private IEnumerator Walk()
        {
            Transform body = _instance.transform;
            float stepTimer = 0f;

            for (int i = 0; i < waypoints.Length; i++)
            {
                Transform wp = waypoints[i];
                if (wp == null) continue;

                while (true)
                {
                    Vector3 flatTarget = new Vector3(wp.position.x, body.position.y, wp.position.z);
                    Vector3 toTarget = flatTarget - body.position;

                    if (toTarget.sqrMagnitude < 4f) break;

                    Quaternion want = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                    body.rotation = Quaternion.RotateTowards(body.rotation, want, turnSpeed * Time.deltaTime);
                    body.position += body.forward * walkSpeed * Time.deltaTime;

                    // altura acompanha o waypoint (subir numa ponte, afundar no rio)
                    float targetY = Mathf.Lerp(body.position.y, wp.position.y, Time.deltaTime * 1.5f);
                    body.position = new Vector3(body.position.x, targetY, body.position.z);

                    stepTimer += Time.deltaTime;
                    if (stepTimer >= stepInterval)
                    {
                        stepTimer = 0f;
                        DoStep(body.position);
                    }

                    yield return null;
                }

                if (i == impactWaypointIndex)
                {
                    if (!string.IsNullOrEmpty(releaseImpactOnEventId))
                    {
                        // espera o gatilho do impacto (o carro-alvo chegar perto)
                        float held = 0f;
                        while (!_released && held < maxHoldSeconds)
                        {
                            held += Time.deltaTime;
                            yield return null;
                        }
                    }

                    RaceSignals.RaiseCameraShake(impactShakeStrength, impactShakeDuration);
                    FireImpact();
                    yield return new WaitForSeconds(1.2f);
                }
            }

            if (hideAfterSeconds > 0f)
            {
                yield return new WaitForSeconds(hideAfterSeconds);
                if (_instance != null) _instance.SetActive(false);
            }
        }

        private void DoStep(Vector3 position)
        {
            RaceSignals.RaiseCameraShake(stepShakeStrength, stepShakeDuration);

            if (stepSound != null) stepSound.Play();
            if (stepDust != null)
            {
                stepDust.transform.position = position;
                stepDust.Play();
            }
        }

        private void FireImpact()
        {
            for (int i = 0; i < impactActions.Count; i++)
                if (impactActions[i] != null) impactActions[i].Fire();
        }
    }
}
