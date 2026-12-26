using UnityEngine;

namespace TrashHunter
{
    public sealed class FridgeDoors : ApplianceDoors
    {
        internal const string ItemId = "fridge-a";
        internal Vector3 FreezerPoint => freezer.position;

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
        internal override string Interact(Vector3 point, bool toggle)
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

        internal override void CloseForPickup()
        {
            freezerOpen = coolerOpen = false;
            freezer.localRotation = freezerClosed;
            cooler.localRotation = coolerClosed;
            enabled = false;
        }

        private void Update()
        {
            var swing = Quaternion.AngleAxis(-110f, Vector3.up);
            var top = Move(freezer, freezerOpen ? swing * freezerClosed : freezerClosed);
            var bottom = Move(cooler, coolerOpen ? swing * coolerClosed : coolerClosed);
            enabled = !top || !bottom;
        }
    }
}
