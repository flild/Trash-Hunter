using UnityEngine;

namespace TrashHunter
{
    // Both crows launch from the middle cable, facing opposite sides of the yard.
    public sealed class CrowFlight : MonoBehaviour
    {
        [SerializeField] private SearchSession session;
        [SerializeField] private CrowIdle leader;
        [SerializeField] private CrowIdle follower;
        [SerializeField] private Pose leaderPerch;
        [SerializeField] private Pose followerPerch;

        private const float Near = 3.25f, Far = 4.35f;
        private const float Stagger = .32f;
        private const float Push = .20f, Air = 1.36f, Settle = .24f;
        private const float Duration = Push + Air + Settle;

        internal static bool Roll(int seed, SearchYard yard, bool idolSeen) =>
            idolSeen && yard == SearchYard.Workshop && new System.Random(seed ^ 0x34615C79).Next(20) == 0;

        private Transform[] watchingHeads;
        private Bird first, second;
        private bool armed, away, flying;
        private float clock;

        private void Start()
        {
            first = new Bird(leader, leaderPerch);
            second = new Bird(follower, followerPerch);
        }

        private void FreezeFlock()
        {
            var crows = GetComponentsInChildren<CrowIdle>();
            watchingHeads = new Transform[crows.Length];
            for (int i = 0; i < crows.Length; i++)
            {
                var crow = crows[i];
                crow.GetComponent<Animator>().enabled = false;
                // Face the yard on the same sloping cable, including the normally reversed bird.
                if (crow.transform.forward.z > 0) crow.transform.Rotate(0, 180, 0);
                var bones = crow.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                watchingHeads[i] = System.Array.Find(bones, bone => bone.name == "Head");
            }
        }

        private void LateUpdate()
        {
            if (session.CrowsWatchPlayer)
            {
                if (watchingHeads == null) FreezeFlock();
                var viewer = session.ActivePlayer;
                if (!viewer) return;
                var target = viewer.ViewCamera.transform.position;
                foreach (var head in watchingHeads)
                {
                    // Local -Y points along the beak. Keep the crown upright even under the cable.
                    var look = Quaternion.LookRotation(target - head.position, Vector3.up + .35f * Vector3.back);
                    head.rotation = Quaternion.RotateTowards(head.rotation,
                        look * Quaternion.Euler(-90, 0, 0), 180f * Time.deltaTime);
                }
                return;
            }

            if (!flying)
            {
                var player = session.ActivePlayer;
                if (!player) return;
                var offset = player.transform.position - first.Home.position;
                offset.y = 0;
                float distance = offset.sqrMagnitude;
                // A save loaded under the birds starts at rest until a fresh approach.
                if (distance > Near * Near) armed = true;
                if (away ? distance < Far * Far : !armed || distance > Near * Near) return;

                away = !away;
                flying = true;
                clock = 0;
            }

            clock += Time.deltaTime;
            first.Sample(clock, away);
            second.Sample(clock - Stagger, away);
            flying = clock < Duration + Stagger;
        }

        private sealed class Bird
        {
            public readonly Pose Home;
            private readonly Pose perch;
            private readonly Transform root, breast, head, left, right, tail;
            private readonly Vector3 chestRest;
            private readonly SkinnedMeshRenderer skin;
            private readonly int release, tuck, spread;

            public Bird(CrowIdle crow, Pose perch)
            {
                root = crow.transform;
                Home = new Pose(root.position, root.rotation);
                this.perch = perch;
                skin = crow.GetComponentInChildren<SkinnedMeshRenderer>();
                crow.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // Wing tips travel outside the imported idle bounds during a stroke.
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.7f);
                var bones = skin.bones;
                Transform Bone(string name) => System.Array.Find(bones, bone => bone.name == name);
                breast = Bone("Breast");
                chestRest = breast.localPosition;
                head = Bone("Head");
                left = Bone("Wing.L");
                right = Bone("Wing.R");
                tail = Bone("Fan");
                release = skin.sharedMesh.GetBlendShapeIndex("Release");
                tuck = skin.sharedMesh.GetBlendShapeIndex("Tuck");
                spread = skin.sharedMesh.GetBlendShapeIndex("Spread");
            }

            private static float Ease(float a, float b, float t) =>
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

            public void Sample(float time, bool outbound)
            {
                if (time <= 0) return;
                var from = outbound ? Home : perch;
                var to = outbound ? perch : Home;
                if (time >= Duration)
                {
                    root.SetPositionAndRotation(to.position, to.rotation);
                    breast.localPosition = chestRest;
                    skin.SetBlendShapeWeight(release, 0);
                    skin.SetBlendShapeWeight(tuck, 0);
                    skin.SetBlendShapeWeight(spread, 0);
                    return;
                }

                float t = Mathf.Clamp01((time - Push) / Air);
                float arc = Mathf.Sin(Mathf.PI * t);
                float lift = Ease(0, .16f, t) * Ease(1, .84f, t);
                // Keep both wings raised next to the neighbours until clear of their heads.
                float flap = Mathf.Cos(Mathf.InverseLerp(.08f, .92f, t) * Mathf.PI * 10);
                float open = Ease(Push - .025f, Push + .235f, time) * Ease(Push + Air + .025f, Push + Air - .235f, time);
                float feet = Ease(.11f, Push, time) * Ease(Push + Air + .09f, Push + Air, time);
                float crouch = Ease(0, .125f, time) * Ease(Push, .125f, time)
                    + Ease(Push + Air, Duration - .16f, time) * Ease(Duration, Duration - .16f, time);
                float weight = Ease(0, Push, time) * Ease(Duration, Push + Air, time);
                if (t <= 0 || t >= 1)
                {
                    var seat = t <= 0 ? from : to;
                    root.SetPositionAndRotation(seat.position, seat.rotation);
                }
                else
                {
                    // Rise off the cable before moving across it. Each half-turn ends
                    // facing the opposite way, ready to launch on the return arc.
                    float angle = t * Mathf.PI;
                    float side = from.forward.z;
                    float dx = to.position.x - from.position.x;
                    var p = Vector3.Lerp(from.position, to.position, .5f - .5f * Mathf.Cos(angle));
                    p.z += side * 1.46f * arc * Ease(0, .35f, arc);
                    float height = arc * (1.24f + .86f * (1 - arc) * (1 - arc));
                    p.y += height * Ease(0, .08f, arc) - .032f * flap * lift;
                    var tangent = new Vector3(.5f * dx * arc, 0, side * 1.46f * Mathf.Cos(angle));
                    var up = Vector3.Lerp(from.up, to.up, t);
                    var turn = Quaternion.LookRotation(tangent, up);
                    root.SetPositionAndRotation(p, turn * Quaternion.Euler(0, 0, -side * Mathf.Sign(dx) * 24 * arc));
                }

                // The Animator supplies a new idle pose each frame. Blend back to its
                // current phase, including when a bird leaves the camera's view.
                skin.SetBlendShapeWeight(release, 100 * feet * (1 - lift));
                skin.SetBlendShapeWeight(tuck, 100 * lift);
                skin.SetBlendShapeWeight(spread, 100 * open);
                breast.localPosition = chestRest + Vector3.forward * (-.019f * crouch + .01f * lift);
                float pitch = 31 * lift - 9 * arc * t;
                breast.localRotation = Quaternion.Slerp(breast.localRotation, Quaternion.Euler(pitch, 0, 0), weight);
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-pitch + 5, 0, 0), weight);
                tail.localRotation = Quaternion.Slerp(tail.localRotation, Quaternion.Euler(-12 * t, 0, 0), weight);
                float stroke = 14 + 43 * flap;
                left.localRotation = Quaternion.Slerp(left.localRotation, Quaternion.Euler(-pitch, -stroke, 0), open);
                right.localRotation = Quaternion.Slerp(right.localRotation, Quaternion.Euler(-pitch, stroke, 0), open);
            }
        }
    }
}
