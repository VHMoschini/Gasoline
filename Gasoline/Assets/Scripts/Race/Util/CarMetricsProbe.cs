using System.Collections;
using System.Text;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Util
{
    /// <summary>
    /// Ferramenta de level design: mede as métricas reais de um carro (CarPhysics)
    /// num plano plano, dirigindo por um ScriptedInputProvider. Não é usada em jogo.
    ///
    /// Uso (play mode): crie um GameObject, adicione este componente, preencha
    /// carPrefab e chame Run(). O relatório sai no Console e em <see cref="Report"/>.
    /// </summary>
    public class CarMetricsProbe : MonoBehaviour
    {
        public GameObject carPrefab;
        public Vector3 labOrigin = new Vector3(6000f, 300f, 6000f);
        public bool sweepOnly;
        public bool running;
        public bool done;

        public string Report { get { return _sb.ToString(); } }

        private readonly StringBuilder _sb = new StringBuilder();
        private GameObject _car;
        private CarPhysics _phys;
        private ScriptedInputProvider _input;
        private Rigidbody _body;

        public void Run()
        {
            if (running) return;
            StartCoroutine(RunAll());
        }

        private float Speed { get { Vector3 v = _body.linearVelocity; v.y = 0f; return v.magnitude; } }

        private Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private IEnumerator RunAll()
        {
            running = true;
            done = false;
            _sb.Length = 0;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "MetricsLab_Ground";
            ground.transform.position = labOrigin;
            ground.transform.localScale = new Vector3(400f, 1f, 400f); // 4 km x 4 km

            _car = Instantiate(carPrefab, labOrigin + Vector3.up * 1f, Quaternion.identity);
            _car.name = "MetricsLab_Car";
            foreach (Camera c in _car.GetComponentsInChildren<Camera>(true)) c.gameObject.SetActive(false);
            foreach (MonoBehaviour mb in _car.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb.GetType().Name.StartsWith("Cinemachine")) mb.gameObject.SetActive(false);

            _phys = _car.GetComponentInChildren<CarPhysics>();
            _input = _car.AddComponent<ScriptedInputProvider>();
            _phys.inputProvider = _input;
            _phys.canMove = true;
            _body = _phys.carBody;

            _sb.AppendLine("Carro: " + carPrefab.name + "  MaxSpeed=" + _phys.MaxSpeed + " accelaration=" + _phys.accelaration +
                           " turn=" + _phys.turn + " modo=" + _phys.movementMode + " groundCheck=" + _phys.GroundCheck);

            yield return Settle();
            float vtop = 85f;
            if (sweepOnly) goto Sweep;

            // 1) Aceleração em reta
            float t = 0f, dist = 0f, t50 = -1, t90 = -1, d90 = -1, t95 = -1, d95 = -1, vmax = 0f;
            Vector3 last = _body.position;
            float[] samples = new float[16];
            while (t < 15f)
            {
                _input.Set(0f, 1f, 0f);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                dist += Flat(_body.position - last).magnitude; last = _body.position;
                vmax = Mathf.Max(vmax, Speed);
                int s = Mathf.FloorToInt(t);
                if (s < samples.Length) samples[s] = Speed;
            }
            vtop = Speed;
            // segunda passada para tempos relativos à velocidade final
            _sb.AppendLine(string.Format("Vel. final em reta (15 s): {0:F1} m/s = {1:F0} km/h (pico {2:F1} m/s)", vtop, vtop * 3.6f, vmax));
            _sb.Append("Curva de aceleração (m/s por segundo): ");
            for (int i = 0; i < samples.Length; i++) _sb.Append(i).Append("s=").Append(samples[i].ToString("F1")).Append(" ");
            _sb.AppendLine();

            yield return Settle();
            t = 0f; dist = 0f; last = _body.position;
            while (t < 15f && (t90 < 0 || t95 < 0 || t50 < 0))
            {
                _input.Set(0f, 1f, 0f);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                dist += Flat(_body.position - last).magnitude; last = _body.position;
                float v = Speed;
                if (t50 < 0 && v >= vtop * 0.5f) t50 = t;
                if (t90 < 0 && v >= vtop * 0.9f) { t90 = t; d90 = dist; }
                if (t95 < 0 && v >= vtop * 0.95f) { t95 = t; d95 = dist; }
            }
            _sb.AppendLine(string.Format("0 -> 50%: {0:F2} s | 0 -> 90%: {1:F2} s em {2:F0} m | 0 -> 95%: {3:F2} s em {4:F0} m", t50, t90, d90, t95, d95));

            // 2) Frenagem (ré cheia) e rolagem (sem input) a partir da velocidade máxima
            yield return Accelerate(vtop * 0.97f, 15f);
            float v0 = Speed; t = 0f; dist = 0f; last = _body.position;
            while (Speed > 1f && t < 15f)
            {
                _input.Set(0f, -1f, 0f);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                dist += Flat(_body.position - last).magnitude; last = _body.position;
            }
            _sb.AppendLine(string.Format("Frenagem (ré cheia) de {0:F1} m/s até parar: {1:F0} m em {2:F2} s", v0, dist, t));

            yield return Accelerate(vtop * 0.97f, 15f);
            v0 = Speed; t = 0f; dist = 0f; last = _body.position;
            while (Speed > v0 * 0.5f && t < 20f)
            {
                _input.Set(0f, 0f, 0f);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                dist += Flat(_body.position - last).magnitude; last = _body.position;
            }
            _sb.AppendLine(string.Format("Soltar acelerador: de {0:F1} a {1:F1} m/s em {2:F2} s / {3:F0} m", v0, Speed, t, dist));

            // 3) Raio de curva com volante cheio, acelerador cheio, em várias velocidades de entrada
            foreach (float frac in new float[] { 0.3f, 0.5f, 0.75f, 1f })
            {
                yield return Settle();
                yield return Accelerate(vtop * frac * (frac >= 1f ? 0.97f : 1f), 15f, frac < 1f);
                yield return MeasureTurn("Curva volante cheio, acelerador " + (frac < 1f ? "modulado" : "cheio") +
                                         " a " + Mathf.RoundToInt(frac * 100) + "%", vtop * frac, 1f, 0f, frac < 1f, 4f);
            }

            // Meia esterçada a 100% (curva longa típica)
            yield return Settle();
            yield return Accelerate(vtop * 0.97f, 15f);
            yield return MeasureTurn("Curva meio volante a 100%", vtop, 0.5f, 0f, false, 4f);

            Sweep:
            // Varredura de volante parcial com acelerador cheio: raio em regime (depois de 3 s)
            foreach (float st in new float[] { 0.15f, 0.25f, 0.35f, 0.5f, 0.7f })
            {
                yield return Settle();
                yield return Accelerate(vtop * 0.97f, 15f);
                for (float w = 0f; w < 3f; w += Time.fixedDeltaTime)
                {
                    _input.Set(st, 1f, 0f);
                    yield return new WaitForFixedUpdate();
                }
                yield return MeasureTurn("Regime volante " + st.ToString("F2") + " acelerador cheio", vtop, st, 0f, false, 3f);
            }

            if (sweepOnly) goto End;
            // 4) Drift com freio de mão a partir da velocidade máxima
            yield return Settle();
            yield return Accelerate(vtop * 0.97f, 15f);
            yield return MeasureTurn("Drift (volante cheio + freio de mão + acelerador) a 100%", vtop, 1f, 1f, false, 3f, 1f);
            yield return Settle();
            yield return Accelerate(vtop * 0.97f, 15f);
            yield return MeasureTurn("Drift (volante cheio + freio de mão, sem acelerador) a 100%", vtop, 1f, 1f, false, 3f, 0f);
            yield return Settle();
            yield return Accelerate(vtop * 0.6f, 15f, true);
            yield return MeasureTurn("Drift (volante cheio + freio de mão + acelerador) a 60%", vtop * 0.6f, 1f, 1f, false, 3f, 1f);

            End:
            _input.Set(0f, 0f, 0f);
            Debug.Log("[CarMetricsProbe]\n" + _sb);
            Destroy(_car);
            Destroy(ground);
            running = false;
            done = true;
        }

        private IEnumerator Settle()
        {
            _input.Set(0f, 0f, 0f);
            Rigidbody sphere = _phys.rb;
            Vector3 p = labOrigin + Vector3.up * 1.2f;
            sphere.linearVelocity = Vector3.zero; sphere.angularVelocity = Vector3.zero;
            _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero;
            sphere.position = p; _body.position = p; _body.rotation = Quaternion.identity;
            _car.transform.SetPositionAndRotation(p, Quaternion.identity);
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
        }

        private IEnumerator Accelerate(float target, float timeout, bool hold = false)
        {
            float t = 0f;
            while (Speed < target && t < timeout)
            {
                _input.Set(0f, 1f, 0f);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            if (hold)
            {
                // segura a velocidade por 1 s para estabilizar
                for (float h = 0f; h < 1f; h += Time.fixedDeltaTime)
                {
                    _input.Set(0f, Speed < target ? 1f : 0f, 0f);
                    yield return new WaitForFixedUpdate();
                }
            }
        }

        private IEnumerator MeasureTurn(string label, float holdSpeed, float steer, float handbrake, bool modulate,
                                        float seconds, float throttle = 1f)
        {
            float t = 0f;
            float v0 = Speed;
            float yaw0 = _body.rotation.eulerAngles.y;
            float yawAccum = 0f;
            float prevYaw = yaw0;
            float pathLen = 0f;
            Vector3 last = _body.position;
            float slipSum = 0f; int slipN = 0; float slipMax = 0f;
            float speedSum = 0f;
            float t90 = -1f, t180 = -1f;
            Vector3 minP = _body.position, maxP = _body.position;
            // ignora o primeiro 0,6 s (transiente) no raio em regime
            float steadyYaw = 0f, steadyLen = 0f, steadyT = 0f;
            float vEnd = 0f;

            while (t < seconds)
            {
                float thr = modulate ? (Speed < holdSpeed ? 1f : 0f) : throttle;
                _input.Set(steer, thr, handbrake);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;

                float yaw = _body.rotation.eulerAngles.y;
                float dy = Mathf.DeltaAngle(prevYaw, yaw); prevYaw = yaw;
                yawAccum += dy;
                Vector3 step = Flat(_body.position - last); last = _body.position;
                pathLen += step.magnitude;
                speedSum += Speed * Time.fixedDeltaTime;

                Vector3 vel = Flat(_body.linearVelocity);
                if (vel.magnitude > 2f)
                {
                    float slip = Vector3.Angle(Flat(_body.transform.forward), vel);
                    slipSum += slip; slipN++; slipMax = Mathf.Max(slipMax, slip);
                }

                if (t > 0.6f)
                {
                    // raio da trajetória: comprimento / variação do rumo da velocidade
                    steadyLen += step.magnitude; steadyT += Time.fixedDeltaTime;
                }
                minP = Vector3.Min(minP, _body.position); maxP = Vector3.Max(maxP, _body.position);
                if (t90 < 0 && Mathf.Abs(yawAccum) >= 90f) t90 = t;
                if (t180 < 0 && Mathf.Abs(yawAccum) >= 180f) t180 = t;
                vEnd = Speed;
            }

            // Raio pelo diâmetro do envelope quando a volta fecha mais de 180°, senão por v/omega
            float omega = Mathf.Abs(yawAccum) * Mathf.Deg2Rad / seconds;
            float avgSpeed = speedSum / seconds;
            float rOmega = omega > 0.01f ? avgSpeed / omega : 9999f;
            Vector3 ext = maxP - minP;
            float rEnvelope = Mathf.Abs(yawAccum) >= 180f ? Mathf.Max(ext.x, ext.z) * 0.5f : -1f;

            _sb.AppendLine(string.Format(
                "{0}: v entrada {1:F1} m/s, v média {2:F1}, v final {3:F1}; giro {4:F0}° em {5:F1} s (90° em {6:F2} s, 180° em {7:F2} s); " +
                "raio ≈ {8:F1} m (v/ω){9}; deriva média {10:F0}°, máx {11:F0}°",
                label, v0, avgSpeed, vEnd, yawAccum, seconds, t90, t180, rOmega,
                rEnvelope > 0f ? string.Format(" / {0:F1} m (envelope)", rEnvelope) : "",
                slipN > 0 ? slipSum / slipN : 0f, slipMax));
        }
    }
}
