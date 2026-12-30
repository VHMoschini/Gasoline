using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gasoline.FX;

namespace Gasoline.UI
{
    /// <summary>
    /// Opções do jogo, abertas pelo menu e pela pausa. Cada toque já vale e já fica salvo.
    /// Montado por MobileFlowSetup.BuildSettingsPanel, num prefab só para todas as cenas.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        public Image autoFace, manualFace;
        public TextMeshProUGUI autoLabel, manualLabel;
        public TextMeshProUGUI throttleHint;
        [Tooltip("Ligado e desligado.")]
        public Image[] blurFaces;
        public TextMeshProUGUI[] blurLabels;
        public TextMeshProUGUI blurHint;
        [Tooltip("Um por nível de sensibilidade, do mais suave ao original.")]
        public Image[] steps;
        public TextMeshProUGUI steeringHint;
        [Tooltip("Baixo, normal e alto.")]
        public Image[] jumpFaces;
        public TextMeshProUGUI[] jumpLabels;
        public TextMeshProUGUI jumpHint;
        [Tooltip("Sem impulso, normal e forte.")]
        public Image[] pushFaces;
        public TextMeshProUGUI[] pushLabels;
        public TextMeshProUGUI pushHint;

        [Tooltip("0,6, 1 e 2 segundos.")]
        public Image[] resetFaces;
        public TextMeshProUGUI[] resetLabels;
        public TextMeshProUGUI resetHint;
        [Tooltip("Sem, normal e forte.")]
        public Image[] edgeFaces;
        public TextMeshProUGUI[] edgeLabels;
        public TextMeshProUGUI edgeHint;

        [Tooltip("Automática, baixa, média e alta.")]
        public Image[] qualityFaces;
        public TextMeshProUGUI[] qualityLabels;
        public TextMeshProUGUI qualityHint;
        public Image fpsFace;
        public TextMeshProUGUI fpsLabel;

        public Color on = Color.white, off = Color.gray, dark = Color.black;

        private static int _openCount, _closedFrame = -1;

        /// <summary>O voltar do Android está fechando as opções: quem está atrás não pode reagir junto.</summary>
        public static bool TakesBackKey { get { return _openCount > 0 || _closedFrame == Time.frameCount; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { _openCount = 0; _closedFrame = -1; }

        private void OnEnable()
        {
            _openCount++;
            Show();
        }

        private void OnDisable()
        {
            _openCount--;
            _closedFrame = Time.frameCount;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Open() { UIMotion.OpenPanel(gameObject); }
        public void Close() { UIMotion.ClosePanel(gameObject); }

        public void SetAuto() { GameSettings.AutoThrottle = true; Show(); }
        public void SetManual() { GameSettings.AutoThrottle = false; Show(); }
        public void SetBlur(int choice) { GameSettings.MotionBlur = choice == 1; Show(); }
        public void Softer() { GameSettings.Steering--; Show(); }
        public void Sharper() { GameSettings.Steering++; Show(); }
        public void SetJump(int level) { GameSettings.JumpPower = level; Show(); }

        public void SetPush(int level) { GameSettings.JumpPush = level; Show(); }

        public void SetReset(int level) { GameSettings.AutoReset = level; Show(); }
        public void SetEdge(int level) { GameSettings.EdgeSlow = level; Show(); }

        public void SetQuality(int choice) { GameSettings.Quality = choice; GraphicsTuner.Apply(); Show(); }
        public void ToggleFps() { GameSettings.ShowFps = !GameSettings.ShowFps; Show(); }

        private void Pick(Image[] faces, TextMeshProUGUI[] labels, int level)
        {
            for (int i = 0; i < faces.Length; i++)
            {
                faces[i].color = i == level - 1 ? on : off;
                labels[i].color = i == level - 1 ? dark : on;
            }
        }

        private void Show()
        {
            bool auto = GameSettings.AutoThrottle;
            autoFace.color = auto ? on : off;
            manualFace.color = auto ? off : on;
            autoLabel.color = auto ? dark : on;
            manualLabel.color = auto ? on : dark;
            throttleHint.text = auto ? "O carro acelera sozinho. Segurar DRIFT freia."
                                     : "Direcional para cima acelera, para baixo freia.";

            Pick(blurFaces, blurLabels, GameSettings.MotionBlur ? 1 : 2);
            blurHint.text = GameSettings.MotionBlur ? "A pista borra com a velocidade." : "Imagem sempre nítida.";

            int level = GameSettings.Steering;
            for (int i = 0; i < steps.Length; i++) steps[i].color = i < level ? on : off;
            steeringHint.text = level == GameSettings.MaxSteering ? "Máxima: volante cheio em qualquer toque."
                              : level == GameSettings.DefaultSteering ? "Padrão: mais suave em alta velocidade."
                              : level < GameSettings.DefaultSteering ? "Mais suave: o carro vira aos poucos."
                              : "Mais rápida: o carro responde logo.";

            int jump = GameSettings.JumpPower;
            Pick(jumpFaces, jumpLabels, jump);
            jumpHint.text = jump == 1 ? "Baixo: volta logo ao chão."
                          : jump == 2 ? "Normal: passa por cima de um carro com folga."
                          : "Alto: voa mais e demora mais para descer.";

            int push = GameSettings.JumpPush;
            Pick(pushFaces, pushLabels, push);
            pushHint.text = push == 1 ? "Sem: o pulo só sobe."
                          : push == 2 ? "Normal: o pulo joga o carro para a frente."
                          : "Forte: o pulo vira uma arrancada.";

            int reset = GameSettings.AutoReset;
            Pick(resetFaces, resetLabels, reset);
            resetHint.text = "Parado ou virado para trás: volta em " + GameSettings.ResetSeconds.ToString("0.#").Replace('.', ',') + " s.";

            int edge = GameSettings.EdgeSlow;
            Pick(edgeFaces, edgeLabels, edge);
            edgeHint.text = edge == 1 ? "Sem: a beirada não segura o carro."
                          : edge == 2 ? "Normal: segura um pouco antes do muro."
                          : "Forte: chega bem mais devagar no muro.";

            int quality = GameSettings.Quality;
            Pick(qualityFaces, qualityLabels, quality);
            qualityHint.text = quality == GameSettings.AutoQuality ? "Ajusta ao aparelho. Agora: " + GraphicsTuner.Describe() + "."
                             : quality == 2 ? "Baixa: mais fluida, com menos efeitos."
                             : quality == 3 ? "Média: brilho e efeitos leves."
                             : "Alta: sombras e imagem cheia. Pesa mais.";
            fpsFace.color = GameSettings.ShowFps ? on : off;
            fpsLabel.color = GameSettings.ShowFps ? dark : on;
        }
    }
}
