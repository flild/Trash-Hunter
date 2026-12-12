using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class WorkshopCameraPan : MonoBehaviour
    {
        private const float SweepDegrees = 40f;
        private const float CycleSeconds = 10f;

        private Rigidbody head;
        private Quaternion centre;
        private float elapsed;

        private void Awake()
        {
            head = GetComponent<Rigidbody>();
            centre = head.rotation;
        }

        private void FixedUpdate()
        {
            elapsed = (elapsed + Time.fixedDeltaTime) % CycleSeconds;
            var yaw = SweepDegrees * Mathf.Sin(elapsed * (2f * Mathf.PI / CycleSeconds));
            head.MoveRotation(Quaternion.AngleAxis(yaw, Vector3.up) * centre);
        }
    }
}
