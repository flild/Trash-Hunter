using System;
using System.Collections.Generic;

namespace TrashHunter
{
    public enum BagFit
    {
        Fits,
        Outside,
        Occupied
    }

    /// <summary>A tightly bounded footprint in its unrotated orientation.</summary>
    public readonly struct BagFootprint
    {
        private readonly string[] rows;

        public int Width { get; }
        public int Height { get; }
        internal bool IsRectangle => rows == null;

        public BagFootprint(int width, int height)
        {
            Width = width;
            Height = height;
            rows = null;
        }

        // '#' represents an occupied cell and '.' represents free space.
        public BagFootprint(params string[] rows)
        {
            if (rows == null || rows.Length == 0 || string.IsNullOrEmpty(rows[0]))
                throw new ArgumentException("A footprint needs at least one cell.", nameof(rows));

            Width = rows[0].Length;
            Height = rows.Length;
            var touchesLeft = false;
            var touchesRight = false;
            foreach (var row in rows)
            {
                if (row == null || row.Length != Width)
                    throw new ArgumentException("Footprint rows must have equal width.", nameof(rows));
                foreach (var cell in row)
                    if (cell != '#' && cell != '.')
                        throw new ArgumentException("Footprint cells must be '#' or '.'.", nameof(rows));

                touchesLeft |= row[0] == '#';
                touchesRight |= row[Width - 1] == '#';
            }

            if (!touchesLeft || !touchesRight || rows[0].IndexOf('#') < 0 || rows[Height - 1].IndexOf('#') < 0)
                throw new ArgumentException("Footprint must touch all four bounds.", nameof(rows));

            this.rows = Array.Exists(rows, row => row.IndexOf('.') >= 0) ? (string[])rows.Clone() : null;
        }

        internal bool Contains(int column, int row) =>
            column >= 0 && column < Width && row >= 0 && row < Height &&
            (rows == null || rows[row][column] == '#');
    }

    public readonly struct BagPlacement
    {
        private readonly BagFootprint footprint;

        public int Column { get; }
        public int Row { get; }
        public int Width { get; }
        public int Height { get; }
        public int QuarterTurns { get; }
        public bool Rotated => QuarterTurns % 2 != 0;
        internal bool IsRectangle => footprint.IsRectangle;

        public BagPlacement(int column, int row, int width, int height, bool rotated)
            : this(column, row, new BagFootprint(width, height), rotated ? 1 : 0) { }

        public BagPlacement(int column, int row, BagFootprint footprint, int quarterTurns)
        {
            if (quarterTurns < 0 || quarterTurns > 3)
                throw new ArgumentOutOfRangeException(nameof(quarterTurns));

            this.footprint = footprint;
            Column = column;
            Row = row;
            QuarterTurns = quarterTurns;
            var rotated = quarterTurns % 2 != 0;
            Width = rotated ? footprint.Height : footprint.Width;
            Height = rotated ? footprint.Width : footprint.Height;
        }

        public bool Contains(int column, int row)
        {
            var x = (long)column - Column;
            var y = (long)row - Row;
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return false;

            var localColumn = (int)x;
            var localRow = (int)y;
            return QuarterTurns switch
            {
                1 => footprint.Contains(localRow, footprint.Height - 1 - localColumn),
                2 => footprint.Contains(footprint.Width - 1 - localColumn, footprint.Height - 1 - localRow),
                3 => footprint.Contains(footprint.Width - 1 - localRow, localColumn),
                _ => footprint.Contains(localColumn, localRow)
            };
        }

        public bool Overlaps(BagPlacement other)
        {
            var left = Math.Max(Column, other.Column);
            var top = Math.Max(Row, other.Row);
            var right = Math.Min((long)Column + Width, (long)other.Column + other.Width);
            var bottom = Math.Min((long)Row + Height, (long)other.Row + other.Height);
            if (left >= right || top >= bottom)
                return false;
            if (footprint.IsRectangle && other.footprint.IsRectangle)
                return true;

            for (var row = (long)top; row < bottom && row <= int.MaxValue; row++)
                for (var column = (long)left; column < right && column <= int.MaxValue; column++)
                    if (Contains((int)column, (int)row) && other.Contains((int)column, (int)row))
                        return true;

            return false;
        }
    }

    public sealed class BagInventory
    {
        public const int Columns = 12;
        public const int Rows = 8;
        public const int BackpackRows = 12;
        public const int CartColumns = 34;
        public const int CartRows = 26;
        public const float CellMeters = .05f;
        public const int CellSubdivision = 2;

        private readonly Dictionary<string, BagPlacement> items = new();

        public BagInventory(bool backpack = false) : this(Columns, backpack ? BackpackRows : Rows) { }

        internal BagInventory(Carrier carrier) : this(carrier == Carrier.Cart ? CartColumns : Columns,
            carrier == Carrier.Cart ? CartRows : carrier == Carrier.Backpack ? BackpackRows : Rows) { }

        public BagInventory(int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
        }

        public int Width { get; }
        public int Height { get; }
        public int Count => items.Count;
        public bool TryGetPlacement(string id, out BagPlacement placement) => items.TryGetValue(id, out placement);

        public BagFit Check(BagPlacement placement, string ignoredId = null)
        {
            if (placement.Width <= 0 || placement.Height <= 0 ||
                placement.Column < 0 || placement.Row < 0 ||
                placement.Column > Width - placement.Width || placement.Row > Height - placement.Height)
                return BagFit.Outside;

            foreach (var item in items)
            {
                if (item.Key != ignoredId && placement.Overlaps(item.Value))
                    return BagFit.Occupied;
            }

            return BagFit.Fits;
        }

        public bool TryPack(string id, BagPlacement placement) =>
            Check(placement) == BagFit.Fits && items.TryAdd(id, placement);

        public void Remove(string id) => items.Remove(id);
    }
}
