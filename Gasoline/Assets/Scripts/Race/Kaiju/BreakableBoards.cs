using UnityEngine;
using Gasoline.Core;

namespace Gasoline.Kaiju
{
    /// <summary>Tapume que voa quando um carro passa. Não tem colisor: não rouba velocidade.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class BreakableBoards : MonoBehaviour
    {
        public Transform[] boards = new Transform[0];
        public float force = 26f;
        public float cleanAfter = 4f;

        private Vector3[] _vel, _spin;
        private float _time = -1f;

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; }

        private void OnTriggerEnter(Collider other)
        {
            if (_time >= 0f) return;
            RaceParticipant p = other.GetComponentInParent<RaceParticipant>();
            if (p == null) return;
            _time = 0f;
            _vel = new Vector3[boards.Length];
            _spin = new Vector3[boards.Length];
            Vector3 at = transform.InverseTransformPoint(p.transform.position);
            for (int i = 0; i < boards.Length; i++)
            {
                float side = transform.InverseTransformPoint(boards[i].position).x - at.x;
                _vel[i] = transform.forward * force * Random.Range(0.7f, 1.2f) + transform.right * side * 1.6f + Vector3.up * Random.Range(8f, 15f);
                _spin[i] = Random.insideUnitSphere * 420f;
            }
            if (p.IsLocalPlayer) RaceSignals.RaiseCameraShake(0.7f, 0.35f);
        }

        private void Update()
        {
            if (_time < 0f) return;
            _time += Time.deltaTime;
            for (int i = 0; i < boards.Length; i++)
            {
                _vel[i] += Vector3.down * 22f * Time.deltaTime;
                boards[i].position += _vel[i] * Time.deltaTime;
                boards[i].Rotate(_spin[i] * Time.deltaTime, Space.World);
            }
            if (_time > cleanAfter) gameObject.SetActive(false);
        }
    }
}
