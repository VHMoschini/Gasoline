using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Vida da cozinha: o gato segue o líder com a cabeça e os olhos, o rabo e as bandeiras balançam e as
    /// torradas pulam quando a torradeira arremessa alguém. Só visual, um componente para tudo.
    /// </summary>
    public class KitchenLife : MonoBehaviour
    {
        public Transform catHead, catPupils, catTail;
        public float headTurn = 75f, headSpeed = 2.2f;
        [Tooltip("Quanto a pupila anda dentro do olho (m).")]
        public float pupilTravel = 1.5f;
        public Transform[] flags = new Transform[0];
        public Transform[] toasts = new Transform[0];
        public float popHeight = 9f;

        private Quaternion _headRest, _tailRest;
        private Vector3 _pupilRest;
        private Quaternion[] _flagRest;
        private Vector3[] _toastRest;
        private float _pop = -10f, _nextPop = 4f, _nap;

        private void Awake()
        {
            if (catHead != null) _headRest = catHead.rotation;
            if (catPupils != null) _pupilRest = catPupils.localPosition;
            if (catTail != null) _tailRest = catTail.localRotation;
            _flagRest = new Quaternion[flags.Length];
            for (int i = 0; i < flags.Length; i++) _flagRest[i] = flags[i].localRotation;
            _toastRest = new Vector3[toasts.Length];
            for (int i = 0; i < toasts.Length; i++) _toastRest[i] = toasts[i].position;
        }

        private void OnEnable() { RaceSignals.TrackEventFired += OnEvent; }
        private void OnDisable() { RaceSignals.TrackEventFired -= OnEvent; }
        private void OnEvent(string id, string message) { if (id == "roof_jump") _pop = Time.time; }

        private void Update()
        {
            float t = Time.time;
            RaceDirector d = RaceDirector.Instance;
            RaceParticipant who = d == null ? null : d.Leader != null ? d.Leader : d.LocalPlayer;
            if (catHead != null)
            {
                float yaw = Mathf.Sin(t * 0.4f) * 25f, pitch = 6f;
                if (who != null)
                {
                    Vector3 to = Quaternion.Inverse(_headRest) * (who.transform.position - catHead.position);
                    if (to.z > -20f || Mathf.Abs(to.x) > 40f)
                    {
                        yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -headTurn, headTurn);
                        pitch = Mathf.Clamp(Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -10f, 34f);
                    }
                }
                Quaternion want = _headRest * Quaternion.Euler(pitch, yaw, Mathf.Sin(t * 0.7f) * 4f);
                catHead.rotation = Quaternion.Slerp(catHead.rotation, want, 1f - Mathf.Exp(-headSpeed * Time.deltaTime));
                if (catPupils != null)
                {
                    float lead = Mathf.DeltaAngle(0f, (Quaternion.Inverse(catHead.rotation) * want).eulerAngles.y);
                    Vector3 look = _pupilRest + Vector3.right * Mathf.Clamp(lead / 25f, -1f, 1f) * pupilTravel;
                    catPupils.localPosition = Vector3.Lerp(catPupils.localPosition, look, 10f * Time.deltaTime);
                    // pisca devagar, como gato
                    float blink = Mathf.Repeat(t, 5.3f); catPupils.localScale = new Vector3(1f, blink < 0.22f ? 0.12f : 1f, 1f);
                }
            }
            if (catTail != null) catTail.localRotation = _tailRest * Quaternion.Euler(0f, Mathf.Sin(t * 1.4f) * 16f, 0f);
            for (int i = 0; i < flags.Length; i++) flags[i].localRotation = _flagRest[i] * Quaternion.Euler(0f, Mathf.Sin(t * 9f + i) * 14f, Mathf.Sin(t * 6f + i * 2f) * 24f);

            if (t > _nextPop) { _nextPop = t + 9f; _pop = t; }
            for (int i = 0; i < toasts.Length; i++)
            {
                float k = (t - _pop - i * 0.09f) / 1.15f;
                float y = k > 0f && k < 1f ? 4f * k * (1f - k) * popHeight : 0f;
                toasts[i].position = _toastRest[i] + Vector3.up * y;
            }
        }
    }
}
