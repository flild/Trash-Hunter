using UnityEngine;

namespace TrashHunter
{
    public sealed class WasherDoor : GlassApplianceDoor
    {
        protected override Quaternion Swing => Quaternion.AngleAxis(105f, Vector3.up);
        protected override string OpenHint => "washer.hatchOpen";
        protected override string CloseHint => "washer.hatchClose";
    }
}
