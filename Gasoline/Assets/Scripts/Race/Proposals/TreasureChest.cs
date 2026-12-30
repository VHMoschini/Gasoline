using UnityEngine;
using Gasoline.Combat;
using Gasoline.Core;

namespace Gasoline.Proposals
{
    /// <summary>
    /// Baús parados na beira da pista. Quem encosta leva um tranco leve e a recompensa: a tampa escancara, as moedas
    /// voam e o medidor enche um pouco. O baú não sai do lugar; depois de alguns segundos fecha e vale de novo.
    /// </summary>
    public class TreasureChest : MonoBehaviour
    {
        [Tooltip("Corpo de cada baú e a tampa (gira no X local).")]
        public Transform[] chests = new Transform[0], lids = new Transform[0];
        public ParticleSystem coins;
        [Tooltip("Brilho que sai de dentro enquanto está aberto.")]
        public GameObject[] glow = new GameObject[0];
        public float reach = 2.7f, shut = 14f, open = 112f, stay = 5f, gain = 0.10f;

        private readonly SceneryHit _hit = new SceneryHit();
        private float[] _t;
        private Quaternion[] _rest;
        public int Hits { get { return _hit.Count; } }

        private void Awake()
        {
            _t = new float[chests.Length]; _rest = new Quaternion[chests.Length];
            for (int i = 0; i < chests.Length; i++) { _t[i] = -1f; _rest[i] = chests[i].localRotation; Pose(i, 0f); }
        }

        private void Pose(int i, float k)
        {
            lids[i].localRotation = Quaternion.Euler(-Mathf.LerpUnclamped(shut, open, k), 0f, 0f);
            if (glow[i].activeSelf != k > 0.2f) glow[i].SetActive(k > 0.2f);
        }

        private void FixedUpdate()
        {
            var cars = SceneryHit.Cars;
            for (int i = 0; i < chests.Length; i++)
            {
                if (_t[i] >= 0f)
                {
                    float t = _t[i] += Time.fixedDeltaTime;
                    // abre num estalo, balança no fim do curso e fecha devagar
                    float k = t < stay ? 1f - Mathf.Exp(-9f * t) * Mathf.Cos(t * 19f) : Mathf.SmoothStep(1f, 0f, (t - stay) / 0.7f);
                    Pose(i, k);
                    float shake = Mathf.Exp(-6f * t);
                    chests[i].localRotation = _rest[i] * Quaternion.Euler(Mathf.Sin(t * 38f) * 7f * shake, 0f, Mathf.Sin(t * 31f) * 9f * shake);
                    if (t > stay + 0.7f) { _t[i] = -1f; chests[i].localRotation = _rest[i]; }
                    if (t < stay + 0.7f) continue;
                }
                for (int c = 0; c < cars.Count; c++)
                {
                    RaceParticipant p = cars[c];
                    if (p == null) continue;
                    Vector3 d = p.bodyRigidbody.position - chests[i].position;
                    if (Mathf.Abs(d.y) > 3f) continue;
                    d.y = 0f;
                    if (d.sqrMagnitude > reach * reach || !_hit.Ready(p)) continue;
                    _t[i] = 0f;
                    _hit.Push(p, d.normalized * 3f + Vector3.up * 1.5f, 0.92f, 0.8f, 0.35f);
                    if (coins != null) { coins.transform.position = chests[i].position + Vector3.up * 1.4f; coins.Emit(26); }
                    CarBoost b = BoostCombat.Instance != null ? BoostCombat.Instance.Of(p) : null;
                    if (b != null) b.Gain(gain, CarBoost.Source.Energy);
                    break;
                }
            }
        }
    }
}
