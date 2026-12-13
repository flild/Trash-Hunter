using UnityEngine;

namespace TrashHunter
{
    public abstract class ApplianceDoors : MonoBehaviour
    {
        internal abstract string Interact(Vector3 point, bool toggle);
        internal abstract void CloseForPickup();

        protected static bool Move(Transform door, Quaternion target)
        {
            door.localRotation = Quaternion.RotateTowards(door.localRotation, target, 240f * Time.deltaTime);
            return door.localRotation == target;
        }
    }
}
