using UnityEngine;

namespace TrashHunter
{
    public sealed class DeskLamp : MonoBehaviour
    {
        internal const string Id = "desk-lamp-a";

        [SerializeField] private Light beam;
        [SerializeField] private Transform lever;
        [SerializeField] private Renderer bulb;
        [SerializeField] private Renderer reflector;
        [SerializeField] private Material enamel;
        [SerializeField] private Material litBulb;
        [SerializeField] private Material litReflector;

        internal bool IsOn => beam.enabled;
        internal string Hint => IsOn ? "deskLamp.off" : "deskLamp.on";

        internal void SetLight(bool on)
        {
            beam.enabled = on;
            lever.localRotation = Quaternion.Euler(on ? 28f : -28f, 0f, 0f);
            bulb.sharedMaterial = on ? litBulb : enamel;
            reflector.sharedMaterial = on ? litReflector : enamel;
        }
    }
}
