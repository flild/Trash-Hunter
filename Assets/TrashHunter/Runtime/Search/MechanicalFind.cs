using UnityEngine;

namespace TrashHunter
{
    public sealed class MechanicalFind : MonoBehaviour
    {
        internal const string Tape = "tape-measure-a";
        internal const string Counter = "hand-counter-a";
        internal const int CounterCapacity = 10000;
        internal const float TapeLength = .30f;
        internal static readonly Quaternion InspectionFront = Quaternion.Euler(-90f, 0f, 0f);
        internal static readonly Bounds TapeInspectionBounds = new(new Vector3(0f, 0f, .15f), new Vector3(.08f, .04f, .37f));

        [SerializeField] private Transform blade;
        [SerializeField] private Transform hook;
        [SerializeField] private Transform graduations;
        [SerializeField] private Transform plunger;
        [SerializeField] private Transform[] drums = System.Array.Empty<Transform>();

        private static AudioClip click;
        private float extension;
        private float stroke = 1f;
        private int tally;
        private int previousTally;
        private bool snapOnClose;

        internal static bool Supports(string id) => id is Tape or Counter;
        internal static GameObject Prefab(string id) => Resources.Load<GameObject>("MechanicalFinds/" + id);
        internal static GameObject DisplayOn(string id, Transform parent, Bounds worktop)
        {
            var model = Instantiate(Prefab(id), parent, false);
            var box = model.GetComponent<BoxCollider>();
            model.transform.SetPositionAndRotation(new Vector3(worktop.center.x,
                worktop.max.y + box.size.y * .5f - box.center.y, worktop.center.z), Quaternion.identity);
            model.GetComponent<SearchItem>().enabled = false;
            box.enabled = false;
            return model;
        }
        internal static bool ValidTally(string id, int value) => id == Counter ? value is >= 0 and < CounterCapacity : value == 0;
        internal bool IsTape => blade != null;
        internal bool Extended { get; private set; }
        internal string Hint => IsTape ? Extended ? "mechanical.retract" : "mechanical.extend" : "mechanical.count";

        internal void Restore(int value)
        {
            if (IsTape)
                ResetTape();
            else
            {
                tally = previousTally = value;
                stroke = 1f;
                ApplyCounter();
            }
        }

        internal void ToggleTape()
        {
            Extended = !Extended;
            snapOnClose = !Extended;
        }

        internal void ResetTape()
        {
            if (!IsTape) return;
            Extended = snapOnClose = false;
            extension = 0f;
            ApplyTape();
        }

        internal void ShowCount(int value)
        {
            previousTally = tally;
            tally = value;
            stroke = 0f;
            ApplyCounter();
            PlayClick();
        }

        private void Update()
        {
            if (IsTape)
            {
                var target = Extended ? TapeLength : 0f;
                if (extension == target) return;
                extension = Mathf.MoveTowards(extension, target, Time.unscaledDeltaTime * (Extended ? .9f : 1.8f));
                ApplyTape();
                if (extension == 0f && snapOnClose)
                {
                    snapOnClose = false;
                    PlayClick();
                }
            }
            else if (stroke < 1f)
            {
                stroke = Mathf.MoveTowards(stroke, 1f, Time.unscaledDeltaTime * 7f);
                ApplyCounter();
            }
        }

        private void ApplyTape()
        {
            var scale = blade.localScale;
            scale.z = Mathf.Max(.0005f, extension);
            blade.localScale = scale;
            blade.localPosition = Vector3.forward * (.035f + extension * .5f);
            hook.localPosition = Vector3.forward * (.035f + extension);
            foreach (Transform mark in graduations)
            {
                var visible = mark.localPosition.z <= .035f + extension + .00001f;
                if (mark.gameObject.activeSelf != visible) mark.gameObject.SetActive(visible);
            }
        }

        private void ApplyCounter()
        {
            var from = previousTally;
            var to = tally;
            for (var i = drums.Length - 1; i >= 0; i--)
            {
                var digit = to % 10;
                var previous = from % 10;
                var angle = digit == previous ? digit : previous + Mathf.SmoothStep(0f, 1f, stroke);
                var drum = drums[i];
                drum.localRotation = Quaternion.Euler(-36f * angle, 0f, 0f);
                for (var face = 0; face < 10; face++)
                {
                    var number = drum.GetChild(face + 1).gameObject;
                    var visible = Mathf.Abs(Mathf.DeltaAngle(angle * 36f, face * 36f)) <= 21f;
                    if (number.activeSelf != visible) number.SetActive(visible);
                }
                from /= 10;
                to /= 10;
            }
            var position = plunger.localPosition;
            position.y = -.004f * Mathf.Sin(Mathf.PI * stroke);
            plunger.localPosition = position;
        }

        private void PlayClick()
        {
            if (click == null)
                click = SearchFeedback.MakeImpact("Mechanical ratchet click", .052f, 630f, 1730f, 79f, .34f);
            AudioSource.PlayClipAtPoint(click, transform.position, .35f);
        }
    }
}
