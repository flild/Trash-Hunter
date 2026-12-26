using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    [Serializable]
    internal struct LotteryScratch : IEquatable<LotteryScratch>
    {
        internal const int Slots = 3;
        internal const int Columns = 6;
        internal const int Rows = 4;
        private const int Full = (1 << (Columns * Rows)) - 1;
        private const float BrushRadius = .007f;
        private const float PaperWidth = .132f;
        private const float PaperDepth = .078f;
        internal const float FaceHeight = .001f;
        private static readonly Vector2 LowerLeft = new(-PaperWidth * 112f / 256f, -PaperDepth * 31f / 144f);
        private static readonly Vector2 FieldSize = new(PaperWidth * 224f / 256f, PaperDepth * 46f / 144f);

        public int first;
        public int second;
        public int third;

        internal bool Complete => first == Full && second == Full && third == Full;
        internal bool Empty => (first | second | third) == 0;
        internal bool Valid => ((first | second | third) & ~Full) == 0;

        internal int Mask(int slot) => slot switch { 0 => first, 1 => second, _ => third };
        internal bool Extends(LotteryScratch previous) =>
            Valid && !Equals(previous) && (first & previous.first) == previous.first &&
            (second & previous.second) == previous.second && (third & previous.third) == previous.third;

        public bool Equals(LotteryScratch other) => first == other.first && second == other.second && third == other.third;
        public override bool Equals(object obj) => obj is LotteryScratch other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(first, second, third);

        internal static Vector2 Point(int slot, float column, float row) =>
            LowerLeft + Vector2.Scale(FieldSize, new Vector2((slot + column / Columns) / Slots, row / Rows));

        internal LotteryScratch Erase(Vector2 start, Vector2 end)
        {
            var movement = end - start;
            var lengthSquared = movement.sqrMagnitude;
            if (lengthSquared <= 0f) return this;

            var next = this;
            next.first = EraseSlot(0, first);
            next.second = EraseSlot(1, second);
            next.third = EraseSlot(2, third);
            return next;

            int EraseSlot(int slot, int mask)
            {
                if (mask == Full) return mask;
                for (var row = 0; row < Rows; row++)
                for (var column = 0; column < Columns; column++)
                {
                    var center = Point(slot, column + .5f, row + .5f);
                    var along = Mathf.Clamp01(Vector2.Dot(center - start, movement) / lengthSquared);
                    if ((center - (start + along * movement)).sqrMagnitude <= BrushRadius * BrushRadius)
                        mask |= 1 << (row * Columns + column);
                }
                return mask;
            }
        }
    }

    internal sealed class LotteryScratchStroke
    {
        private Vector2? previousScreen;
        private Vector2 previousLocal;

        internal LotteryScratch Read(LotteryTicket ticket, Transform model, Camera camera, Mouse mouse)
        {
            if (!ticket.CanScratch || mouse == null || !mouse.leftButton.isPressed ||
                mouse.rightButton.isPressed || mouse.scroll.ReadValue().y != 0f)
            {
                previousScreen = null;
                return ticket.scratch;
            }

            var screen = mouse.position.ReadValue();
            var ray = camera.ScreenPointToRay(screen);
            var face = new Plane(model.up, model.TransformPoint(Vector3.up * LotteryScratch.FaceHeight));
            if (Vector3.Dot(ray.direction, model.up) >= -.05f || !face.Raycast(ray, out var distance))
            {
                previousScreen = null;
                return ticket.scratch;
            }

            var hit = model.InverseTransformPoint(ray.GetPoint(distance));
            var local = new Vector2(hit.x, hit.z);
            var next = previousScreen.HasValue && previousScreen.Value != screen
                ? ticket.scratch.Erase(previousLocal, local) : ticket.scratch;
            previousScreen = screen;
            previousLocal = local;
            return next;
        }
    }
}
