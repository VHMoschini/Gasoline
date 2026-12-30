using System;
using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Polvo gigante: segue o líder com a cabeça e os olhos e bate os tentáculos na pista, um de cada vez. Antes
    /// de cada batida o tentáculo sobe e a marca dele acende no chão, enchendo do pé até a ponta: cheia, ele bate. Sobra sempre uma faixa livre por fora.
    /// </summary>
    public class OctopusBoss : MonoBehaviour
    {
        [Serializable]
        public class Arm
        {
            [Tooltip("Raiz: o +Z aponta para a pista.")]
            public Transform root;
            public Tentacle tentacle;
            [Tooltip("Marca no chão embaixo do tentáculo. Vazio = só balança.")]
            public Transform mark;
            [Tooltip("Contorno, miolo que enche do pé até a ponta e cortina de luz.")]
            public WarnSign sign = new WarnSign();
            [Tooltip("Do pé até a ponta, deitado (m).")]
            public float length = 38f;
            [NonSerialized] public bool hot;
        }

        public Transform head, pupils;
        public float pupilTravel = 0.9f, headTurn = 160f;
        public Arm[] arms = new Arm[0];
        public float every = 3.4f, warnSeconds = 2.5f, slamSeconds = 0.24f, downSeconds = 1.3f, liftSeconds = 0.9f;
        public float halfWidth = 2.4f;

        private readonly SceneryHit _hit = new SceneryHit();
        private Quaternion _headRest;
        private Vector3 _pupilRest;
        public int Hits { get { return _hit.Count; } }

        private void Awake()
        {
            if (head != null) _headRest = head.rotation;
            if (pupils != null) _pupilRest = pupils.localPosition;
        }

        private void FixedUpdate()
        {
            Look();
            RaceDirector d = RaceDirector.Instance;
            bool racing = d != null && d.IsRacing;
            int slammers = 0;
            for (int i = 0; i < arms.Length; i++) if (arms[i].mark != null) slammers++;
            float cycle = Mathf.Max(1, slammers) * every, now = racing ? d.RaceTime : 0f;
            int k = 0;
            for (int i = 0; i < arms.Length; i++)
            {
                Arm a = arms[i];
                float idle = 0.32f + 0.12f * Mathf.Sin(Time.time * 0.9f + i * 1.7f);
                a.hot = false;
                float target = idle, show = 0f, tense = 0f;
                if (a.mark != null)
                {
                    float t = Mathf.Repeat(now - 3f - k * every, cycle);
                    k++;
                    bool live = racing && now > 3f;
                    float t1 = warnSeconds, t2 = t1 + slamSeconds, t3 = t2 + downSeconds, t4 = t3 + liftSeconds;
                    if (live && t < t4)
                    {
                        if (t < t1) { target = Mathf.SmoothStep(idle, 0f, t / t1 * 1.4f); tense = Mathf.SmoothStep(0f, 1f, t / t1 * 1.6f); show = 1f; }
                        else if (t < t2) { target = (t - t1) / slamSeconds; show = 1f; }
                        else if (t < t3) { target = 1f; show = 1f; a.hot = true; }
                        else target = Mathf.SmoothStep(1f, idle, (t - t3) / liftSeconds);
                        if (t >= t2 && t - Time.fixedDeltaTime < t2) Shake(a);
                    }
                    bool on = show > 0.02f;
                    if (a.mark.gameObject.activeSelf != on) a.mark.gameObject.SetActive(on);
                    if (on) a.sign.Show(t, t1);
                }
                if (a.tentacle != null) { a.tentacle.pose = target; a.tentacle.tense = tense; }
                if (a.hot) Strike(a);
            }
        }

        private void Strike(Arm a)
        {
            var cars = SceneryHit.Cars;
            for (int c = 0; c < cars.Count; c++)
            {
                RaceParticipant p = cars[c];
                if (p == null) continue;
                Vector3 l = a.root.InverseTransformPoint(p.bodyRigidbody.position);
                if (l.z < 0f || l.z > a.length || Mathf.Abs(l.x) > halfWidth + 1.4f || l.y > 3.5f || l.y < -4f || !_hit.Ready(p)) continue;
                // joga por cima do tentáculo, para o lado livre
                Vector3 ahead = p.sphereRigidbody.linearVelocity;
                ahead.y = 0f;
                _hit.Push(p, Vector3.up * 13f + a.root.forward * 5f, ahead.magnitude < 12f ? 1.3f : 0.72f, 1.2f, 0.9f);
            }
        }

        private void Shake(Arm a)
        {
            RaceParticipant me = RaceDirector.Instance.LocalPlayer;
            if (me == null) return;
            float far = Vector3.Distance(me.transform.position, a.mark.position);
            if (far < 90f) RaceSignals.RaiseCameraShake(Mathf.Lerp(0.9f, 0.15f, far / 90f), 0.35f);
        }

        private void Look()
        {
            if (head == null) return;
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant who = d == null ? null : d.LocalPlayer != null ? d.LocalPlayer : d.Leader;
            Quaternion want = _headRest * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.8f) * 4f);
            if (who != null)
            {
                Vector3 to = Quaternion.Inverse(_headRest) * (who.transform.position - head.position);
                want = _headRest * Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -headTurn, headTurn), Mathf.Sin(Time.time * 0.8f) * 4f);
            }
            head.rotation = Quaternion.Slerp(head.rotation, want, 1f - Mathf.Exp(-2.2f * Time.fixedDeltaTime));
            if (pupils == null) return;
            float lead = Mathf.DeltaAngle(0f, (Quaternion.Inverse(head.rotation) * want).eulerAngles.y);
            pupils.localPosition = Vector3.Lerp(pupils.localPosition, _pupilRest + Vector3.right * Mathf.Clamp(lead / 25f, -1f, 1f) * pupilTravel, 8f * Time.fixedDeltaTime);
        }
    }
}
