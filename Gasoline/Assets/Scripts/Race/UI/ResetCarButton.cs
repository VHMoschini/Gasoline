using UnityEngine;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Botão "voltar à pista" (tecla R no PC). Fica discreto e só chama atenção quando o carro do
    /// jogador está quase parado há um tempo, isto é, quando ele provavelmente ficou preso.
    /// </summary>
    public class ResetCarButton : MonoBehaviour
    {
        public CanvasGroup group;
        public GameObject label;
        public float cooldown = 3f;
        public float idleAlpha = 0.55f;
        [Tooltip("Abaixo desta velocidade (km/h), por 'callSeconds', o botão chama atenção.")]
        public float slowKmh = 12f;
        public float callSeconds = 1.2f;

        private float _slow, _readyAt;

        private void Update()
        {
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant p = d != null ? d.LocalPlayer : null;
            bool racing = d != null && d.IsRacing && p != null && !p.finished;
            // logo após largar todo mundo está devagar: só conta depois de a corrida andar
            _slow = racing && d.RaceTime > 3f && p.SpeedKmh < slowKmh ? _slow + Time.deltaTime : 0f;
            bool calling = _slow > callSeconds;
            bool ready = Time.time >= _readyAt;

            if (label != null && label.activeSelf != calling) label.SetActive(calling);
            group.alpha = !racing ? 0f : !ready ? 0.2f : calling ? 1f : idleAlpha;
            group.blocksRaycasts = racing;
            float s = calling ? 1.12f + Mathf.Sin(Time.time * 7f) * 0.06f * Gasoline.FX.FXQuality.Motion : 1f;
            group.transform.localScale = new Vector3(s, s, 1f);

            if (Input.GetKeyDown(KeyCode.R)) Press();
        }

        public void Press()
        {
            RaceDirector d = RaceDirector.Instance;
            if (d == null || Time.timeScale == 0f || Time.time < _readyAt) return;
            if (!d.ResetToTrack(d.LocalPlayer)) return;
            _readyAt = Time.time + cooldown;
            _slow = 0f;
        }
    }
}
