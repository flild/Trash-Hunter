using UnityEngine;

namespace TrashHunter
{
    public abstract class GlassApplianceDoor : ApplianceDoors
    {
        [SerializeField] private Transform door;
        private Quaternion closed;
        private bool open;

        protected abstract Quaternion Swing { get; }
        protected abstract string OpenHint { get; }
        protected abstract string CloseHint { get; }

        protected void Awake()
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
            return open ? CloseHint : OpenHint;
        }

        internal override void CloseForPickup()
        {
            open = false;
            door.localRotation = closed;
            enabled = false;
        }

        protected void Update()
        {
            enabled = !Move(door, open ? Swing * closed : closed);
        }
    }
}
