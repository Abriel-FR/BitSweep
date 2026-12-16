namespace HubWarden.Modules.Disk;

/// <summary>A rectangle of the treemap. Folder tiles are drawn first, their content on top.</summary>
public sealed record TreemapTile(double X, double Y, double Width, double Height, DiskNode Node, int Depth)
{
    public FileFamily Family => Node.IsDirectory || Node.IsVirtual ? FileFamily.Other : FileFamilies.Of(Node.Name);

    public bool Contains(double x, double y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
}

/// <summary>Squarified treemap (Bruls, Huizing, van Wijk): areas proportional to size, tiles close to squares.</summary>
public static class TreemapLayout
{
    private const double Padding = 2;

    public static IReadOnlyList<TreemapTile> Build(DiskNode root, double width, double height, int maxDepth = 6, double minSide = 4, int maxTiles = 5000)
    {
        ArgumentNullException.ThrowIfNull(root);
        var tiles = new List<TreemapTile>();
        if (width > 0 && height > 0 && root.Size > 0)
        {
            LayoutChildren(root, new Rect(0, 0, width, height), 0, maxDepth, minSide, maxTiles, tiles);
        }

        return tiles;
    }

    /// <summary>
    /// Tile that shows <paramref name="node"/>, or the tile of its closest drawn parent when the item
    /// is too small to be drawn. Null when nothing of its branch is on the map.
    /// </summary>
    public static TreemapTile? FindTile(IReadOnlyList<TreemapTile> tiles, DiskNode? node)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        for (var n = node; n is not null; n = n.Parent)
        {
            foreach (var t in tiles)
            {
                if (ReferenceEquals(t.Node, n))
                {
                    return t;
                }
            }
        }

        return null;
    }

    /// <summary>The deepest tile under a point (the one drawn on top), or null.</summary>
    public static TreemapTile? HitTest(IReadOnlyList<TreemapTile> tiles, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        for (var i = tiles.Count - 1; i >= 0; i--)
        {
            if (tiles[i].Contains(x, y))
            {
                return tiles[i];
            }
        }

        return null;
    }

    private static void LayoutChildren(DiskNode parent, Rect area, int depth, int maxDepth, double minSide, int maxTiles, List<TreemapTile> tiles)
    {
        var items = parent.Children.Where(c => c.Size > 0).OrderByDescending(c => c.Size).ToList();
        long total = items.Sum(c => c.Size);
        if (total <= 0 || area.W <= 0 || area.H <= 0)
        {
            return;
        }

        var scale = area.W * area.H / total;
        var placed = new List<(DiskNode Node, Rect Rect)>();
        Squarify(items, scale, area, placed);

        foreach (var (node, r) in placed)
        {
            if (tiles.Count >= maxTiles)
            {
                return;
            }

            if (r.W < minSide || r.H < minSide)
            {
                continue;
            }

            tiles.Add(new TreemapTile(r.X, r.Y, r.W, r.H, node, depth));
            var inner = new Rect(r.X + Padding, r.Y + Padding, r.W - (2 * Padding), r.H - (2 * Padding));
            if (node.IsDirectory && node.HasChildren && depth + 1 < maxDepth && inner.W >= minSide * 2 && inner.H >= minSide * 2)
            {
                LayoutChildren(node, inner, depth + 1, maxDepth, minSide, maxTiles, tiles);
            }
        }
    }

    private static void Squarify(List<DiskNode> items, double scale, Rect area, List<(DiskNode, Rect)> placed)
    {
        var i = 0;
        while (i < items.Count)
        {
            var side = Math.Min(area.W, area.H);
            var rowEnd = i + 1;
            double rowArea = items[i].Size * scale;
            var worst = Worst(items, i, rowEnd, rowArea, side, scale);
            while (rowEnd < items.Count)
            {
                var nextArea = rowArea + (items[rowEnd].Size * scale);
                var nextWorst = Worst(items, i, rowEnd + 1, nextArea, side, scale);
                if (nextWorst > worst)
                {
                    break;
                }

                rowArea = nextArea;
                worst = nextWorst;
                rowEnd++;
            }

            // Lay the row along the short side, then shrink the free area.
            var thickness = side > 0 ? rowArea / side : 0;
            var offset = 0d;
            var horizontal = area.W >= area.H; // row is a column on the left when the area is wide
            for (var k = i; k < rowEnd; k++)
            {
                var length = thickness > 0 ? items[k].Size * scale / thickness : 0;
                var r = horizontal
                    ? new Rect(area.X, area.Y + offset, thickness, length)
                    : new Rect(area.X + offset, area.Y, length, thickness);
                placed.Add((items[k], r));
                offset += length;
            }

            area = horizontal
                ? new Rect(area.X + thickness, area.Y, area.W - thickness, area.H)
                : new Rect(area.X, area.Y + thickness, area.W, area.H - thickness);
            i = rowEnd;
        }
    }

    private static double Worst(List<DiskNode> items, int start, int end, double rowArea, double side, double scale)
    {
        if (rowArea <= 0 || side <= 0)
        {
            return double.MaxValue;
        }

        var max = items[start].Size * scale;
        var min = items[end - 1].Size * scale;
        var s2 = side * side;
        var r2 = rowArea * rowArea;
        return Math.Max(s2 * max / r2, r2 / (s2 * min));
    }

    private readonly record struct Rect(double X, double Y, double W, double H);
}
