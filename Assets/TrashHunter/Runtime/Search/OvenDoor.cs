using UnityEngine;

namespace TrashHunter
{
    public sealed class OvenDoor : GlassApplianceDoor
    {
        protected override Quaternion Swing => Quaternion.AngleAxis(90f, Vector3.right);
        protected override string OpenHint => "oven.open";
        protected override string CloseHint => "oven.close";
    }
}
