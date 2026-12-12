using UnityEngine;

namespace TrashHunter
{
    public sealed class WorkshopFuseBox : MonoBehaviour
    {
        [SerializeField] private Transform lid;

        private Quaternion closed;
        private Quaternion target;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            closed = target = lid.localRotation;
            enabled = false;
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            target = IsOpen ? Quaternion.AngleAxis(165f, Vector3.up) * closed : closed;
            enabled = true;
        }

        private void Update()
        {
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation, target, 420f * Time.deltaTime);
            if (lid.localRotation == target)
            {
                lid.localRotation = target;
                enabled = false;
            }
        }
    }
}
