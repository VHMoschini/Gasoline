using System.Collections;
using UnityEngine;
using Gasoline.Core;
using Gasoline.Track;

namespace Gasoline.Events
{
    /// <summary>
    /// Move/gira um objeto ao longo do tempo. Ponte levadiça subindo, portão
    /// fechando, contêiner descendo do guindaste.
    /// </summary>
    public class MoveObjectAction : TrackAction
    {
        [Header("Alvo")]
        public Transform target;

        [Header("Movimento (local)")]
        public Vector3 positionOffset = Vector3.zero;
        public Vector3 rotationOffset = Vector3.zero;

        [Min(0.05f)] public float duration = 2f;
        public AnimationCurve easing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Extras")]
        public AudioSource sound;
        public float shakeStrength = 0f;

        private Vector3 _startPos;
        private Quaternion _startRot;
        private Coroutine _routine;

        protected override void Execute()
        {
            if (target == null) target = transform;

            _startPos = target.localPosition;
            _startRot = target.localRotation;

            if (sound != null) sound.Play();
            if (shakeStrength > 0f) RaceSignals.RaiseCameraShake(shakeStrength, duration * 0.5f);

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate(_startPos + positionOffset,
                                              _startRot * Quaternion.Euler(rotationOffset)));
        }

        public override void Revert()
        {
            if (target == null) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate(_startPos, _startRot));
        }

        private IEnumerator Animate(Vector3 endPos, Quaternion endRot)
        {
            Vector3 fromPos = target.localPosition;
            Quaternion fromRot = target.localRotation;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float e = easing.Evaluate(Mathf.Clamp01(t));
                target.localPosition = Vector3.LerpUnclamped(fromPos, endPos, e);
                target.localRotation = Quaternion.SlerpUnclamped(fromRot, endRot, e);
                yield return null;
            }

            target.localPosition = endPos;
            target.localRotation = endRot;
            _routine = null;
        }
    }
}
