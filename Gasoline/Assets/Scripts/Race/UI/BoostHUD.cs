using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.UI
{
    /// <summary>
    /// Botão de boost com o medidor em volta, de onde veio o último ganho, e quem explodiu quem.
    /// </summary>
    public class BoostHUD : MonoBehaviour
    {
        public Image meterFill;
        public Image buttonFace;
        public TextMeshProUGUI buttonLabel;
        public TextMeshProUGUI gainText;
        public TextMeshProUGUI feedText;
        [Tooltip("Botão de drift: só aparece no toque (no teclado é o Espaço).")]
        public GameObject driftButton;
        [Tooltip("Pulo: o anel enche durante a espera; apagado = sem medidor.")]
        public Image jumpFill;
        public CanvasGroup jumpGroup;

        public Color emptyColor = new Color(0.55f, 0.6f, 0.7f);
        public Color readyColor = new Color(0.1f, 0.9f, 1f);
        public Color attackColor = new Color(1f, 0.3f, 0.12f);
        public float feedSeconds = 2.2f;

        private CarBoost _car;
        private CarBoost.Source _shown = CarBoost.Source.None;
        private int _mode = -1;
        private float _feedUntil = -1f;
        private TextMeshProUGUI _driftLabel;
        private bool _driftBrakes;

        private void OnEnable()
        {
            RaceSignals.ParticipantExploded += OnExploded;
        }

        private void OnDisable()
        {
            RaceSignals.ParticipantExploded -= OnExploded;
        }

        private void Start()
        {
            gainText.text = "";
            feedText.text = "";
            if (driftButton != null)
            {
                driftButton.SetActive(InputManager.Instance != null && InputManager.Instance.isMobile);
                _driftLabel = driftButton.GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }

        private void Update()
        {
            // no automático o mesmo botão freia; a opção pode mudar no meio da corrida
            if (_driftLabel != null && _driftBrakes != GameSettings.AutoThrottle)
            {
                _driftBrakes = GameSettings.AutoThrottle;
                _driftLabel.text = _driftBrakes ? "DRIFT\nFREIO" : "DRIFT";
            }

            if (_feedUntil > 0f && Time.time > _feedUntil)
            {
                _feedUntil = -1f;
                feedText.text = "";
            }

            if (_car == null)
            {
                RaceDirector d = RaceDirector.Instance;
                if (d != null && d.LocalPlayer != null && BoostCombat.Instance != null)
                    _car = BoostCombat.Instance.Of(d.LocalPlayer);
                if (_car == null) return;
            }

            meterFill.fillAmount = _car.Meter;
            if (jumpFill != null && _car.Jump != null)
            {
                float ready = _car.Jump.Ready01;
                jumpFill.fillAmount = Mathf.Min(ready, _car.Meter / Mathf.Max(0.01f, _car.Config.jumpCost));   // na largada enche junto com o medidor
                jumpGroup.alpha = _car.Jump.CanAfford && ready >= 1f ? 1f : 0.45f;
            }

            // 0 sem carga, 1 pronto, 2 boost, 3 boost com velocidade de ataque
            int mode = _car.Armed ? 3 : _car.Active ? 2 : _car.Meter >= _car.Config.minToStart ? 1 : 0;
            if (mode != _mode)
            {
                _mode = mode;
                Color c = mode == 3 ? attackColor : mode == 0 ? emptyColor : readyColor;
                meterFill.color = c;
                c.a = mode >= 2 ? 0.75f : 0.28f;
                buttonFace.color = c;
                buttonLabel.text = mode == 3 ? "ATAQUE" : "BOOST";
            }

            CarBoost.Source gain = Time.time - _car.LastGainTime < 0.8f ? _car.LastGain : CarBoost.Source.None;
            if (gain != _shown)
            {
                _shown = gain;
                gainText.text = gain == CarBoost.Source.Drift ? "DRIFT +"
                              : gain == CarBoost.Source.NearMiss ? "RASPÃO!"
                              : gain == CarBoost.Source.Draft ? "VÁCUO +"
                              : gain == CarBoost.Source.Takedown ? "EXPLOSÃO!"
                              : gain == CarBoost.Source.Energy ? "ENERGIA +" : "";
            }
        }

        private void OnExploded(RaceParticipant victim, RaceParticipant by, string cause)
        {
            string text;
            if (victim.IsLocalPlayer)
                text = by != null ? by.displayName.ToUpper() + " TE EXPLODIU!" : "VOCÊ EXPLODIU!";
            else if (by != null && by.IsLocalPlayer)
                text = "VOCÊ EXPLODIU " + victim.displayName.ToUpper() + "!";
            else return;   // rival contra rival não enche a tela

            feedText.text = text;
            _feedUntil = Time.time + feedSeconds;
        }
    }
}
