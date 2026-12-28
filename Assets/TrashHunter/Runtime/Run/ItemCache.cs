using System;
using UnityEngine;

namespace TrashHunter
{
    [Serializable]
    internal struct ItemCache
    {
        internal const string Tin = "coffee-tin-a";
        internal const string Bear = "teddy-bear-a";
        internal const string Cash = "cache-cash";
        internal const string Jewelry = "cache-jewelry";
        internal const int CashAmount = EconomyPrices.Cache;

        public bool closed;
        public bool opened;
        public string contents;

        internal static bool IsShell(string id) => id is Tin or Bear;
        internal static bool IsFind(string id) => id is Cash or Jewelry;
        internal static string ContentFor(string id) => id switch
        {
            Tin => Cash,
            Bear => Jewelry,
            _ => null
        };

        internal static GameObject FindPrefab(string id) => Resources.Load<GameObject>($"CacheFinds/{id}");

        internal static void Assign(RunSnapshot run, WorldItem[] items)
        {
            if (run.expedition < 2 || run.pileEvent != ExpeditionEvent.None ||
                run.pileGeneratorVersion < SearchPile.CacheVersion)
                return;
            var tin = Array.FindIndex(items, item => item.key == Tin);
            var bear = Array.FindIndex(items, item => item.key == Bear);
            if (tin < 0 && bear < 0) return;

            var random = new System.Random(unchecked(run.pileSeed ^ 0x64A3D876));
            if (random.Next(10) != 0) return;
            var index = bear < 0 || tin >= 0 && random.Next(3) < 2 ? tin : bear;
            items[index].cache = new ItemCache { closed = true, contents = ContentFor(items[index].key) };
        }

        internal static void ShowOpened(GameObject model, string id, bool opened)
        {
            if (id == Tin && model.transform.Find("CoffeeTinModel/DentedLid") is { } lid)
                lid.SetLocalPositionAndRotation(opened ? new Vector3(.04f, .059f, .016f) : Vector3.zero,
                    (opened ? Quaternion.Euler(12f, 0f, -39f) : Quaternion.identity) *
                    Quaternion.Euler(-90f, 0f, 0f));
        }

        internal static bool TryFindDrop(Transform view, Vector3 halfSize, Func<Collider, bool> allowsSurface,
            out Vector3 floorPoint)
        {
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward == Vector3.zero)
                forward = Vector3.Cross(view.right, Vector3.up);
            var right = Vector3.Cross(Vector3.up, forward);
            for (var step = 0; step < 3; step++)
            {
                var origin = view.position + forward * (.8f + step * .45f) + right * (.45f * (step % 2 == 0 ? 1f : -1f));
                if (!Physics.Raycast(origin, Vector3.down, out var hit, 2.5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    hit.normal.y < .95f || !allowsSurface(hit.collider))
                    continue;

                var center = hit.point + Vector3.up * (halfSize.y + .015f);
                if (Physics.CheckBox(center, halfSize, Quaternion.identity,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;

                floorPoint = hit.point;
                return true;
            }

            floorPoint = default;
            return false;
        }
    }
}
