using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using Gasoline.Core;
using Gasoline.UI;

namespace Gasoline.EditorTools
{
    /// <summary>
    /// Teste por toque, em Play, das opções de direção: aceleração automática, drift/freio,
    /// sensibilidade e troca pela pausa. Rode com a corrida já carregada; devolve as opções do jogador no fim.
    /// </summary>
    public static class DriveOptionsProbe
    {
        public static readonly StringBuilder Report = new StringBuilder();
        public static bool Done;

        private static PointerEventData _finger;
        private static GameObject _stick;
        private static Vector3 _startPos;
        private static Quaternion _startRot;

        public static void Run(string folder)
        {
            Report.Length = 0;
            Done = false;
            RaceDirector.Instance.StartCoroutine(Steps(folder));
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

        /// <summary>Põe o dedo esquerdo na tela (se preciso) e o arrasta, em unidades do Canvas.</summary>
        private static void Drag(float x, float y)
        {
            Vector2 at = new Vector2(Screen.width * 0.2f, Screen.height * 0.35f);
            if (_finger == null) _finger = Press(at, 0, out _stick);
            _finger.position = at + new Vector2(x, y) * _stick.GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            ExecuteEvents.Execute(_stick, _finger, ExecuteEvents.dragHandler);
        }

        private static void Lift()
        {
            if (_finger != null) ExecuteEvents.Execute(_stick, _finger, ExecuteEvents.pointerUpHandler);
            _finger = null;
        }

        private static Vector2 Center(string path)
        {
            Vector3[] c = new Vector3[4];
            ((RectTransform)GameObject.Find(path).transform).GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }

        private static void Line(string s) { Report.AppendLine(s); }

        private static IEnumerator Fresh(RaceDirector d, float run)
        {
            // sempre da largada: a reta é a mesma para todas as medidas
            Lift();
            RaceParticipant p = d.LocalPlayer;
            p.PlaceAt(_startPos, _startRot);
            p.bodyRigidbody.linearVelocity = p.sphereRigidbody.linearVelocity = Vector3.zero;
            p.bodyRigidbody.angularVelocity = p.sphereRigidbody.angularVelocity = Vector3.zero;
            yield return new WaitForSeconds(run);
        }

        private static IEnumerator Steps(string folder)
        {
            bool auto0 = GameSettings.AutoThrottle;
            int steer0 = GameSettings.Steering;
            RaceDirector d = RaceDirector.Instance;
            MapIntro intro = Object.FindFirstObjectByType<MapIntro>();
            GameSettings.AutoThrottle = true;
            GameSettings.Steering = GameSettings.DefaultSteering;
            while (!d.IsRacing)
            {
                if (intro != null && intro.Playing) TouchProbe.TapAt(new Vector2(Screen.width * 0.3f, Screen.height * 0.5f));
                yield return null;
            }
            RaceParticipant p = d.LocalPlayer;
            CarPhysics car = p.car;
            GameObject took;
            _startPos = p.transform.position;
            _startRot = p.transform.rotation;

            yield return new WaitForSeconds(1.8f);
            Line("automático sem tocar em nada, 1,8 s: " + p.SpeedKmh.ToString("0") + " km/h");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "hud_auto.png"));

            // o mesmo toque curto para o lado, em cada sensibilidade
            foreach (int level in new[] { 5, 3, 1 })
                foreach (float x in new[] { 60f, 130f })
                {
                    GameSettings.Steering = level;
                    yield return Fresh(d, 1.7f);
                    float yaw = car.carBody.rotation.eulerAngles.y, kmh = p.SpeedKmh, t = 0f, peak = 0f, slow = 999f;
                    bool drift = false;
                    Drag(0f, 0f);
                    Drag(x, 0f);
                    while (t < 0.4f)
                    {
                        yield return null;
                        t += Time.deltaTime;
                        peak = Mathf.Max(peak, Mathf.Abs(p.Input.Horizontal));
                        drift |= car.IsDrifting;
                        slow = Mathf.Min(slow, car.carVelocity.magnitude * 3.6f);
                    }
                    Line("sens " + level + ", dedo " + x + " por 0,4 s a " + kmh.ToString("0") + " km/h: volante " + peak.ToString("0.00") +
                         ", virou " + Mathf.DeltaAngle(yaw, car.carBody.rotation.eulerAngles.y).ToString("0.0") + "°, drift=" + drift + ", mínima " + slow.ToString("0") + " km/h");
                }

            GameSettings.Steering = GameSettings.DefaultSteering;

            // toque no drift enquanto vira
            yield return Fresh(d, 1.7f);
            Drag(0f, 0f);
            Drag(110f, 0f);
            yield return new WaitForSeconds(0.1f);
            bool before = car.IsDrifting;
            PointerEventData hold = Press(Center("DriftButton"), 1, out took);
            yield return new WaitForSeconds(0.12f);
            ExecuteEvents.Execute(took, hold, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(0.1f);
            Line("toque em " + took.name + ": drift " + before + " > " + car.IsDrifting + ", acelerador " + p.Input.Vertical.ToString("0"));
            Lift();
            yield return new WaitForSeconds(0.4f);
            Line("soltou o volante: drift=" + car.IsDrifting);

            // toque reto não pode frear; segurar freia e depois dá ré
            yield return Fresh(d, 1.7f);
            float v0 = p.SpeedKmh;
            hold = Press(Center("DriftButton"), 1, out took);
            yield return new WaitForSeconds(0.15f);
            ExecuteEvents.Execute(took, hold, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(0.1f);
            Line("toque reto: " + v0.ToString("0") + " > " + p.SpeedKmh.ToString("0") + " km/h");
            hold = Press(Center("DriftButton"), 1, out took);
            float start = Time.time;
            while (car.carVelocity.z > 1f && Time.time - start < 4f) yield return null;
            Line("segurando: parou em " + (Time.time - start).ToString("0.00") + " s");
            yield return new WaitForSeconds(0.8f);
            Line("continua segurando: " + (car.carVelocity.z * 3.6f).ToString("0") + " km/h (ré)");
            ExecuteEvents.Execute(took, hold, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(1.2f);
            Line("soltou: " + (car.carVelocity.z * 3.6f).ToString("0") + " km/h");

            // troca para manual pela pausa
            Object.FindFirstObjectByType<RacePauseMenu>().Pause();
            yield return new WaitForSecondsRealtime(0.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "pausa.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Line(TouchProbe.Tap("PausePanel/Bt_Options"));
            yield return new WaitForSecondsRealtime(0.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "opcoes.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Line(TouchProbe.Tap("SettingsPanel/Bt_Manual"));
            Line(TouchProbe.Tap("SettingsPanel/Bt_Softer"));
            Line("auto=" + GameSettings.AutoThrottle + " sens=" + GameSettings.Steering + " salvo=" +
                 PlayerPrefs.GetInt("gasoline.autoThrottle", -1) + "/" + PlayerPrefs.GetInt("gasoline.steering", -1));
            Line(TouchProbe.Tap("SettingsPanel/Bt_Sharper"));
            Line(TouchProbe.Tap("SettingsPanel/Bt_Close"));
            yield return null;
            Line(TouchProbe.Tap("PausePanel/Bt_Resume"));
            yield return Fresh(d, 1.5f);
            Line("manual sem tocar: " + p.SpeedKmh.ToString("0") + " km/h, acelerador " + p.Input.Vertical.ToString("0"));
            Drag(0f, 0f);
            Drag(0f, 60f);
            yield return new WaitForSeconds(1.5f);
            Line("manual com o dedo para cima: " + p.SpeedKmh.ToString("0") + " km/h");
            Drag(130f, 40f);
            yield return new WaitForSeconds(0.1f);
            Line("manual virando: acelerador " + p.Input.Vertical.ToString("0") + ", volante " + p.Input.Horizontal.ToString("0.00"));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "hud_manual.png"));
            yield return null;
            Lift();

            GameSettings.AutoThrottle = auto0;
            GameSettings.Steering = steer0;
            Line("FIM");
            Done = true;
        }
    }
}
