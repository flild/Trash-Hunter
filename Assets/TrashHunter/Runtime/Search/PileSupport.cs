using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    // The supports are part of layout v41. Rebuild from the saved template, never from current weights.
    internal static class PileSupport
    {
        internal static Rect Front => Rect.MinMaxRect(-.57f, 2.54f, .72f, 3.32f);
        internal static Rect Side(bool large) => Rect.MinMaxRect(.94f, 2.76f, large ? 2.015f : 1.69f, large ? 4.32f : 4.09f);
        internal static float SideHeight(bool large) => large ? .62f : .49f;
        internal const float FrontHeight = .28f;

        internal static void Install(BoxCollider floor, bool large, int seed)
        {
            var parent = floor.transform.parent;
            if (parent.Find("Pile supports") != null) return;
            var scrap = floor.gameObject.scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<Transform>(true)).First(t => t.name == "Fixed Scrap");
            var boards = scrap.Find("Boards on left");
            var sheet = scrap.Find("Folded sheet");
            // The old workshop scene has its pallet closer to the entrance.
            // Move the visual and collision proxy together under the new crate.
            var pallet = scrap.Find("Pallet under lamp");
            var offset = new Vector3(.12f, floor.bounds.max.y + .065f, 3.83f) - pallet.position;
            pallet.position += offset;
            scrap.Find("YardPallet").position += offset;
            var finishes = scrap.Find("Loose offcuts").GetComponent<Renderer>().sharedMaterials;
            var group = new GameObject("Pile supports").transform;
            group.SetParent(parent, false);
            var random = new System.Random(seed);
            Stack(Front, FrontHeight, 4, 0);
            Stack(Side(large), SideHeight(large), large ? 8 : 6, .02f);

            void Stack(Rect rect, float height, int layers, float start)
            {
                var thickness = (height - start) / layers;
                for (int i = 0; i < layers; i++)
                {
                    var top = i == layers - 1;
                    int pieces = random.Next(2, 5);
                    var width = rect.width / pieces;
                    for (int j = 0; j < pieces; j++)
                    {
                        var template = i % 3 == 1 ? sheet : boards;
                        var piece = new GameObject(template.name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                        piece.SetParent(group, false);
                        piece.GetComponent<MeshFilter>().sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
                        var x = rect.xMin + (j + .5f) * width;
                        var y = floor.bounds.max.y + start + (i + .5f) * thickness;
                        piece.SetPositionAndRotation(new Vector3(x, y, rect.center.y + (top ? 0 : random.Next(-5,6) * .01f)),
                            Quaternion.Euler(0, top ? 0 : random.Next(-4, 5), 0));
                        piece.localScale = new Vector3(width - .004f, thickness - .002f,
                            rect.height - (top ? 0 : .01f * random.Next(0, 14)));
                        piece.GetComponent<Renderer>().sharedMaterial = finishes[random.Next(finishes.Length)];
                    }
                }
                var box = group.gameObject.AddComponent<BoxCollider>();
                box.center = group.InverseTransformPoint(new Vector3(rect.center.x,
                    floor.bounds.max.y + (height + start) * .5f, rect.center.y));
                box.size = new Vector3(rect.width, height - start, rect.height);
            }
        }
    }
}
