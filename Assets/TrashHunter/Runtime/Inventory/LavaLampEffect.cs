using System;
using UnityEngine;

namespace TrashHunter
{
    [AddComponentMenu("")]
    public sealed class LavaLampEffect : MonoBehaviour
    {
        [Serializable]
        private sealed class WaxBlob
        {
            public MeshRenderer renderer;
            public Vector3 travel;
            public float period;
            public float phase;

            private Vector3 restPosition;
            private Vector3 restScale;
            private Vector3 scaleAxis;
            private Material coldWax;

            public void RememberRestPose()
            {
                var part = renderer.transform;
                restPosition = part.localPosition;
                restScale = part.localScale;
                var up = Quaternion.Inverse(part.localRotation) * Vector3.up;
                scaleAxis = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
                coldWax = renderer.sharedMaterial;
            }

            public void Move(float seconds)
            {
                if (period <= 0f)
                    return;

                var angle = (seconds / period + phase) * (2f * Mathf.PI);
                var rise = Mathf.Sin(angle);
                var drift = Mathf.Sin(angle + .7f);
                var part = renderer.transform;
                part.localPosition = restPosition + Vector3.Scale(travel, new Vector3(drift, rise, Mathf.Cos(angle)));

                // Narrow the blob as it rises so stretching preserves its volume.
                var height = 1f + .16f * Mathf.Cos(angle);
                var width = 1f / Mathf.Sqrt(height);
                part.localScale = Vector3.Scale(restScale, Vector3.one * width + scaleAxis * (height - width));
            }

            public void Cool()
            {
                renderer.sharedMaterial = coldWax;
                var part = renderer.transform;
                part.localPosition = restPosition;
                part.localScale = restScale;
            }
        }

        [SerializeField] private WaxBlob[] wax;
        [SerializeField] private Material hotWax;

        private float seconds;

        private void Awake()
        {
            foreach (var blob in wax)
                blob.RememberRestPose();
        }

        private void OnEnable()
        {
            seconds = 0f;
            foreach (var blob in wax)
                blob.renderer.sharedMaterial = hotWax;
        }

        private void Update()
        {
            seconds += Time.deltaTime;
            foreach (var blob in wax)
                blob.Move(seconds);
        }

        private void OnDisable()
        {
            foreach (var blob in wax)
                blob.Cool();
        }
    }
}
