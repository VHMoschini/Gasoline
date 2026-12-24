using UnityEngine;
using Gasoline.AI;
using Gasoline.Core;

namespace Gasoline.Util
{
    /// <summary>
    /// Piloto automático do carro do jogador, para demo e playtest sem as mãos.
    /// Liga um AIDriver no carro local e troca o provider de entrada do CarPhysics;
    /// desligar devolve o controle ao LocalPlayerInputProvider (teclado/joystick).
    ///
    /// Tecla F1 alterna durante a corrida. Não muda nada da corrida: o carro continua
    /// sendo o jogador para voltas, posição, HUD e eventos do mapa.
    /// </summary>
    public class DemoAutopilot : MonoBehaviour
    {
        [Tooltip("Começa a corrida com o piloto automático ligado.")]
        public bool autopilotOnStart = false;

        [Tooltip("Tecla que liga/desliga.")]
        public KeyCode toggleKey = KeyCode.F1;

        [Tooltip("Perfil da IA usada no piloto automático. Vazio = o 'normal' do RaceConfig.")]
        public AIDriverProfile profile;

        private RaceParticipant _player;
        private ScriptedInputProvider _scripted;
        private AIDriver _driver;
        private MonoBehaviour _originalProvider;
        private bool _active;

        public bool IsActive { get { return _active; } }

        private void Update()
        {
            if (_player == null)
            {
                RaceDirector director = RaceDirector.Instance;
                if (director == null || director.LocalPlayer == null) return;
                _player = director.LocalPlayer;
                if (autopilotOnStart) SetActive(true);
            }

            if (Input.GetKeyDown(toggleKey)) SetActive(!_active);
        }

        private System.Collections.IEnumerator KickDriver()
        {
            yield return null;
            yield return null;
            if (_driver != null && _driver.enabled)
                _driver.SendMessage("OnRaceStarted", SendMessageOptions.DontRequireReceiver);
        }

        public void SetActive(bool value)
        {
            if (_player == null || _player.car == null || value == _active) return;

            RaceDirector director = RaceDirector.Instance;
            CarPhysics car = _player.car;

            if (value)
            {
                if (_originalProvider == null) _originalProvider = car.inputProvider;

                if (_scripted == null)
                {
                    _scripted = _player.GetComponent<ScriptedInputProvider>();
                    if (_scripted == null) _scripted = _player.gameObject.AddComponent<ScriptedInputProvider>();
                }

                if (_driver == null)
                {
                    _driver = _player.gameObject.AddComponent<AIDriver>();
                    _driver.profile = profile != null ? profile
                                      : (director != null && director.config != null ? director.config.normalProfile : null);
                    _driver.track = director != null ? director.track : null;
                    _driver.participant = _player;
                    _driver.car = car;
                }
                _driver.enabled = true;

                _player.SetInputProvider(_scripted);
                car.inputProvider = _scripted;

                // o AIDriver só começa a dirigir no sinal de largada; se a corrida
                // já começou, ele precisa do empurrão (depois do Start dele, que o
                // coloca em espera)
                if (director != null && director.IsRacing) StartCoroutine(KickDriver());
            }
            else
            {
                if (_driver != null) _driver.enabled = false;
                if (_scripted != null) _scripted.Reset();

                IVehicleInputProvider original = _originalProvider as IVehicleInputProvider;
                if (original != null) _player.SetInputProvider(original);
                car.inputProvider = _originalProvider;

                LocalPlayerInputProvider local = _originalProvider as LocalPlayerInputProvider;
                if (local != null) local.inputEnabled = director == null || director.IsRacing;
            }

            _active = value;
            Debug.Log("[DemoAutopilot] Piloto automático " + (value ? "LIGADO" : "DESLIGADO") + " (" + toggleKey + ")");
        }
    }
}
