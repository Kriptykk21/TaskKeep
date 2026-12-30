using System.Globalization;
using System.Text;
using TaskKeep.Core.Map;

namespace TaskKeep.Web.Components;

/// <summary>
/// Turns a group of tiles into one connected SVG shape. Roads and ponds are drawn this way:
/// every tile is a dot, and neighbours are joined by a thick line, so corners always fit together.
///
/// The paths are in tile coordinates (tile 3,4 is the point "3 4"). The matrix turns those into
/// the slanted view, with the same maths as in IsoLayout.
/// </summary>
public static class TileShapes
{
    // One step in X goes 256 right and 128 down; one step in Y goes 256 left and 128 down.
    // The last two numbers are where the middle of tile (0, 0) is.
    public static string Matrix(IsoLayout iso)
    {
        var (x, y) = iso.TileCenter(new GridPosition(0, 0));
        return Text($"matrix({IsoLayout.HalfWidth} {IsoLayout.HalfHeight} {-IsoLayout.HalfWidth} {IsoLayout.HalfHeight} {x} {y})");
    }

    public static string ViewBox(IsoLayout iso) => Text($"0 0 {iso.SceneWidth} {iso.SceneHeight}");

    // Moves something to the middle of a tile (in pack pixels, not in tile coordinates).
    public static string MoveTo(IsoLayout iso, GridPosition tile)
    {
        var (x, y) = iso.TileCenter(tile);
        return Text($"translate({x} {y})");
    }

    // A dot for every tile, and a line to the neighbours on two sides
    // (the other two sides are drawn by those neighbours).
    public static string Lines(IReadOnlySet<GridPosition> tiles)
    {
        var path = new StringBuilder();

        foreach (var (x, y) in tiles)
        {
            path.Append(Text($"M{x} {y}h0"));
            if (tiles.Contains(new GridPosition(x + 1, y))) path.Append(Text($"M{x} {y}h1"));
            if (tiles.Contains(new GridPosition(x, y + 1))) path.Append(Text($"M{x} {y}v1"));
        }

        return path.ToString();
    }

    // Four tiles in a square have a hole in the middle: fill it.
    public static string Squares(IReadOnlySet<GridPosition> tiles)
    {
        var path = new StringBuilder();

        foreach (var (x, y) in tiles)
        {
            if (tiles.Contains(new GridPosition(x + 1, y)) &&
                tiles.Contains(new GridPosition(x, y + 1)) &&
                tiles.Contains(new GridPosition(x + 1, y + 1)))
            {
                path.Append(Text($"M{x} {y}h1v1h-1z"));
            }
        }

        return path.ToString();
    }

    // A number that looks random but is always the same for a tile, so pebbles and waves don't jump around.
    public static int Hash(GridPosition p) => (p.X * 7 + p.Y * 13 + p.X * p.Y) % 97;

    // Dots instead of commas in numbers, on every phone.
    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
