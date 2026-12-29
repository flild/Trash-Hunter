using UnityEngine;

namespace TrashHunter
{
    [RequireComponent(typeof(Animator))]
    public sealed class CrowIdle : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float phase;

        private void Start()
        {
            GetComponent<Animator>().Play("Base Layer.Watch the yard", 0, phase);
        }
    }
}
