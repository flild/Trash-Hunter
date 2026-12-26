using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    internal sealed class LotteryTicketPrint : MonoBehaviour
    {
        private Mesh mesh;
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector2> coordinates = new();
        private readonly List<int> triangles = new();
        private const float PrintHeight = LotteryScratch.FaceHeight + .00025f;

        internal void Show(Material paper, LotteryTicket ticket)
        {
            if (mesh == null)
            {
                var print = new GameObject("Revealed ticket print");
                print.transform.SetParent(transform, false);
                mesh = new Mesh { name = "Revealed ticket print" };
                mesh.MarkDynamic();
                print.AddComponent<MeshFilter>().sharedMesh = mesh;
                print.AddComponent<MeshRenderer>().sharedMaterial = paper;
            }

            vertices.Clear();
            coordinates.Clear();
            triangles.Clear();
            for (var slot = 0; slot < LotteryScratch.Slots; slot++)
            {
                var mask = ticket.scratch.Mask(slot);
                var symbol = ticket.SymbolAt(slot);
                for (var row = 0; row < LotteryScratch.Rows; row++)
                for (var column = 0; column < LotteryScratch.Columns; column++)
                {
                    if ((mask & (1 << (row * LotteryScratch.Columns + column))) == 0) continue;
                    AddCorner(column, row);
                    AddCorner(column, row + 1);
                    AddCorner(column + 1, row + 1);
                    AddCorner(column + 1, row);
                    var first = vertices.Count - 4;
                    triangles.Add(first);
                    triangles.Add(first + 1);
                    triangles.Add(first + 2);
                    triangles.Add(first);
                    triangles.Add(first + 2);
                    triangles.Add(first + 3);
                }

                void AddCorner(int column, int row)
                {
                    var point = LotteryScratch.Point(slot, column, row);
                    vertices.Add(new Vector3(point.x, PrintHeight, point.y));
                    coordinates.Add(SymbolUv(symbol, (float)column / LotteryScratch.Columns, (float)row / LotteryScratch.Rows));
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coordinates);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
        }

        private static Vector2 SymbolUv(int symbol, float across, float up)
        {
            // Tile 5 in TicketPrint.png holds the six scratch symbols in a 3 x 2 grid.
            var x = 512f + 8f + 80f * (symbol % 3) + Mathf.Lerp(.5f, 79.5f, across);
            var y = 144f + 12f + 62f * (symbol / 3) + Mathf.Lerp(49.5f, .5f, up);
            return new Vector2(x / 768f, 1f - y / 576f);
        }

        private void OnDestroy() => Destroy(mesh);
    }
}
