using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Gasoline.Combat;
using Gasoline.Core;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>Teste por toque, em Play: pausa e pula a abertura, depois aperta o botão de pulo com o joystick em uso.</summary>
    public static class IntroTouchProbe
    {
        public static readonly StringBuilder Report = new StringBuilder();
        private static int _step;
        private static float _wait, _speed0, _maxH, _meter;
        private static string _folder;
        private static PointerEventData _stick, _hop;
        private static GameObject _stickGo, _hopGo;

        public static void Run(string scene, string folder)
        {
            EditorApplication.update -= Tick;
            Report.Length = 0; _step = 0; _folder = folder; _wait = 0f;
            SceneManager.LoadScene(scene);
            EditorApplication.update += Tick;
        }

        private static PointerEventData Press(Vector2 at, int id, out GameObject took)
        {
            PointerEventData e = new PointerEventData(EventSystem.current) { position = at, pressPosition = at, pointerId = id };
            List<RaycastResult> hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            took = null;
            if (hits.Count == 0) return e;
            e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0];
            took = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, e, ExecuteEvents.pointerDownHandler);
            return e;
        }

        private static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            RaceDirector d = RaceDirector.Instance;
            if (d == null || Time.unscaledTime < _wait || Time.timeSinceLevelLoad < 0.05f) return;
            MapIntro intro = Object.FindFirstObjectByType<MapIntro>();
            RacePauseMenu pause = Object.FindFirstObjectByType<RacePauseMenu>();
            GameObject took;
            switch (_step)
            {
                case 0:
                    if (d.Phase != RacePhase.Intro || Time.timeSinceLevelLoad < 0.6f) return;
                    Report.AppendLine("cortes=" + intro.ShotCount + " atual=" + intro.ShotIndex);
                    pause.Pause();
                    Next(0.3f); break;
                case 1:
                    Press(new Vector2(Screen.width * 0.5f, Screen.height * 0.9f), 0, out took);
                    Report.AppendLine("pausado: abertura segue=" + intro.Playing + " painel=" + pause.Paused + "; toque foi para " + (took != null ? took.name : "ninguém"));
                    Report.AppendLine(TouchProbe.Tap("PausePanel/Bt_Resume"));
                    Next(0.2f); break;
                case 2:
                    Report.AppendLine("retomado: tempo=" + Time.timeScale + " abertura=" + intro.Playing);
                    Press(new Vector2(Screen.width * 0.3f, Screen.height * 0.5f), 0, out took);
                    Report.AppendLine("toque pulou=" + !intro.Playing + " em " + (took != null ? took.name : "ninguém"));
                    Next(0.4f); break;
                case 3:
                    Report.AppendLine("fase=" + d.Phase);
                    _step++; break;
                case 4:
                    if (!d.IsRacing) return;
                    // dedo esquerdo no joystick, para cima
                    _stick = Press(new Vector2(Screen.width * 0.2f, Screen.height * 0.3f), 0, out _stickGo);
                    _stick.position += new Vector2(0f, 200f);
                    ExecuteEvents.Execute(_stickGo, _stick, ExecuteEvents.dragHandler);
                    Report.AppendLine("joystick=" + _stickGo.name);
                    Next(1.6f); break;
                case 5:
                {
                    CarBoost b = BoostCombat.Instance.Of(d.LocalPlayer);
                    _meter = b.Meter; _speed0 = d.LocalPlayer.SpeedKmh; _maxH = 0f;
                    RectTransform r = (RectTransform)GameObject.Find("JumpButton").transform;
                    Vector3[] c = new Vector3[4];
                    r.GetWorldCorners(c);
                    _hop = Press((c[0] + c[2]) * 0.5f, 1, out _hopGo);
                    Report.AppendLine("pulo: toque em " + (_hopGo != null ? _hopGo.name : "ninguém"));
                    Next(0.05f); break;
                }
                case 6:
                    ExecuteEvents.Execute(_hopGo, _hop, ExecuteEvents.pointerUpHandler);
                    Next(0f); break;
                case 7:
                {
                    CarBoost b = BoostCombat.Instance.Of(d.LocalPlayer);
                    if (_maxH < 1.9f && b.Jump.Height >= 1.9f) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, "pulo_no_ar.png"));
                    _maxH = Mathf.Max(_maxH, b.Jump.Height);
                    if (b.Jump.Jumping || (_maxH <= 0f && Time.unscaledTime < _wait + 0.5f)) return;
                    Report.AppendLine("altura=" + _maxH.ToString("0.00") + " km/h " + _speed0.ToString("0") + ">" + d.LocalPlayer.SpeedKmh.ToString("0") + " medidor " + _meter.ToString("0.00") + ">" + b.Meter.ToString("0.00") + " pulos=" + b.Jump.Count);
                    ExecuteEvents.Execute(_stickGo, _stick, ExecuteEvents.pointerUpHandler);
                    Report.AppendLine("FIM");
                    EditorApplication.update -= Tick; break;
                }
            }
        }

        private static void Next(float seconds) { _step++; _wait = Time.unscaledTime + seconds; }
    }
}
