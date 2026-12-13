using UnityEngine;

namespace TrashHunter
{
    public sealed class OvenDoor : ApplianceDoors
    {
        [SerializeField] private Transform door;
        private Quaternion closed;
        private bool open;

        private void Awake()
        {
            closed = door.localRotation;
            // Keep the glass transparent when the aim highlight tints the whole door renderer.
            var pane = door.GetComponent<MeshRenderer>();
            var glass = new MaterialPropertyBlock();
            glass.SetColor("_BaseColor", pane.sharedMaterials[1].GetColor("_BaseColor"));
            pane.SetPropertyBlock(glass, 1);
            enabled = false;
        }

        internal override string Interact(Vector3 point, bool toggle)
        {
            if (toggle)
            {
                open = !open;
                enabled = true;
            }
            return open ? "oven.close" : "oven.open";
        }

        internal override void CloseForPickup()
        {
            open = false;
            door.localRotation = closed;
            enabled = false;
        }

        private void Update()
        {
            enabled = !Move(door, open ? Quaternion.AngleAxis(90f, Vector3.right) * closed : closed);
        }
    }
}
