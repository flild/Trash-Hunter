using UnityEngine;

namespace TrashHunter
{
    public sealed class FridgeDoors : MonoBehaviour
    {
        [SerializeField] private Transform freezer;
        [SerializeField] private Transform cooler;
        [SerializeField] private float dividerHeight;

        private Quaternion freezerClosed;
        private Quaternion coolerClosed;
        private bool freezerOpen;
        private bool coolerOpen;

        private void Awake()
        {
            freezerClosed = freezer.localRotation;
            coolerClosed = cooler.localRotation;
            enabled = false;
        }

        // Aim at the compartment even after its door has swung out of the way.
        internal string Interact(Vector3 point, bool toggle)
        {
            var upper = transform.InverseTransformPoint(point).y >= dividerHeight;
            if (toggle)
            {
                if (upper) freezerOpen = !freezerOpen;
                else coolerOpen = !coolerOpen;
                enabled = true;
            }
            if (upper)
                return freezerOpen ? "fridge.closeFreezer" : "fridge.openFreezer";
            return coolerOpen ? "fridge.closeCooler" : "fridge.openCooler";
        }

        internal void CloseForPickup()
        {
            freezerOpen = coolerOpen = false;
            freezer.localRotation = freezerClosed;
            cooler.localRotation = coolerClosed;
            enabled = false;
        }

        private void Update()
        {
            var top = Move(freezer, freezerClosed, freezerOpen);
            var bottom = Move(cooler, coolerClosed, coolerOpen);
            enabled = !top || !bottom;
        }

        private static bool Move(Transform door, Quaternion closed, bool open)
        {
            var target = open ? Quaternion.AngleAxis(-110f, Vector3.up) * closed : closed;
            door.localRotation = Quaternion.RotateTowards(door.localRotation, target, 240f * Time.deltaTime);
            return door.localRotation == target;
        }
    }
}