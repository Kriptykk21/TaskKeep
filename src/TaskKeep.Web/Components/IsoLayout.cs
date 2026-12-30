using System.Globalization;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;

namespace TaskKeep.Web.Components;

/// <summary>
/// The iso math in one place: turns map tiles into positions on screen, as % of the town scene,
/// so the town scales to any screen. Used by TownScene and TownScenery.
///
/// All sizes are in "pack pixels": the size of the original Penzilla pictures.
/// One tile picture is 512 × 512. Its top diamond is 512 wide and 256 high, starting 68 px from the top.
/// X goes down-right on screen, Y goes down-left.
/// </summary>
public sealed class IsoLayout
{
    public const double TileSize = 512;
    public const double HalfWidth = 256;       // one step in X or Y moves half a tile sideways…
    public const double HalfHeight = 128;      // …and a quarter tile down
    public const double FaceTop = 68;          // where the top diamond starts inside a tile picture
    public const double FaceHeight = 256;
    public const double Headroom = 660;        // space above the land so a tall Castle at the back isn't cut off
    public const double BuildingWidth = 1000;  // width of one building picture
    public const double BuildingFoot = 300;    // where a building touches its tile, from the tile's top
    public const double PropWidth = 512;       // width of one tree/bush/rock picture
    public const double PropFoot = FaceTop + FaceHeight / 2 + 50; // a prop stands a little below the tile centre

    public int Size { get; }

    public IsoLayout(int size)
    {
        Size = size;
    }

    public double SceneWidth => Size * TileSize;
    public double SceneHeight => Headroom + (2 * Size - 2) * HalfHeight + TileSize;

    // Top-left corner of a tile picture.
    public double TileLeft(GridPosition p) => (Size - 1) * HalfWidth + (p.X - p.Y) * HalfWidth;
    public double TileTop(GridPosition p) => Headroom + (p.X + p.Y) * HalfHeight;

    // The middle of a tile's top diamond, in pack pixels.
    public (double X, double Y) TileCenter(GridPosition p) =>
        (TileLeft(p) + HalfWidth, TileTop(p) + FaceTop + FaceHeight / 2);

    // Things further back (smaller X + Y) must be drawn first.
    public static int Depth(GridPosition p) => p.X + p.Y;

    // The z-index of something standing on this tile. Two steps per depth, so a villager (+1)
    // fits between a building on their own tile row and the next row.
    public static int Layer(GridPosition p) => Depth(p) * 2;

    // ---------- Styles for the parts of the town ----------

    public string SceneStyle => Css($"aspect-ratio: {SceneWidth} / {SceneHeight};");

    // Numbers for the CSS, which uses them to size the land and line the grass pattern up with it.
    public string FieldStyle => Css(
        $"--tiles: {Size}; --ratio: {Num(SceneHeight / SceneWidth)}; --face-top: {Num((Headroom + FaceTop) / SceneWidth)};");

    // The land diamond: from the top corner of tile (0,0) to the bottom corner of the last tile.
    public string LandStyle
    {
        get
        {
            double top = Headroom + FaceTop;
            double side = Headroom + (Size - 1) * HalfHeight + FaceTop + FaceHeight / 2;
            double bottom = Headroom + (2 * Size - 2) * HalfHeight + FaceTop + FaceHeight;

            return $"clip-path: polygon(50% {Pct(top, SceneHeight)}%, 100% {Pct(side, SceneHeight)}%, " +
                   $"50% {Pct(bottom, SceneHeight)}%, 0% {Pct(side, SceneHeight)}%);";
        }
    }

    public string TileStyle(GridPosition p) => Box(TileLeft(p), TileTop(p), TileSize);

    public string TileFaceStyle(GridPosition p) =>
        Box(TileLeft(p), TileTop(p) + FaceTop, TileSize, FaceHeight);

    // Buildings and props are positioned by their bottom centre (translate(-50%, -100%) in the CSS).
    // fit: the size and place of this picture (see BuildingArt). A turned picture is mirrored,
    // so what was a bit to the right is now a bit to the left.
    public string BuildingStyle(GridPosition p, BuildingArt.Fit fit, bool turned)
    {
        var (x, y) = TileCenter(p);
        return Box(x + (turned ? -fit.Right : fit.Right), y + fit.Down, BuildingWidth * fit.Scale);
    }

    public string PropStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + PropFoot, PropWidth);

    // Name tags (when a picture is missing) stand where the building or prop stands.
    public string LabelStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + BuildingFoot, null);

    // Tap zones: the lower body of a building, or most of a tree/bush/rock.
    public string BuildingHitStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + FaceTop + FaceHeight, TileSize * 0.8, TileSize * 1.1);

    public string PropHitStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + PropFoot, TileSize * 0.6, TileSize * 0.75);

    // The harvest bubble floats above a building (bottom centre, like buildings).
    public string BubbleStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + BuildingFoot - 380, null);

    // A villager stands in the middle of a tile (bottom centre, like buildings).
    public string VillagerStyle(GridPosition p) =>
        Box(TileLeft(p) + HalfWidth, TileTop(p) + FaceTop + FaceHeight / 2 + 40, 140);

    // A point on a building's picture, e.g. its chimney. across and down are 0–1 inside the picture
    // (420 × 400 px, so its height is 400/420 of its width). The width is a good size for smoke and light.
    public string PointOnBuilding(Building building, double across, double down)
    {
        var fit = BuildingArt.FitFor(building.Type, building.Level);
        var (x, y) = TileCenter(building.Position);
        double width = BuildingWidth * fit.Scale;
        double height = width * 400 / 420;
        double right = fit.Right + (across - 0.5) * width;

        return Box(x + (building.IsTurned ? -right : right), y + fit.Down - (1 - down) * height, 100);
    }

    // A flat picture (like a lake) centred on a tile, size in pack pixels.
    public string CenteredStyle(GridPosition p, double width, double height) =>
        Box(TileLeft(p) + HalfWidth - width / 2, TileTop(p) + FaceTop + FaceHeight / 2 - height / 2, width, height);

    // ---------- From the screen back to a tile ----------

    /// <summary>
    /// Which tile is at this point? x and y are 0–1: how far across and down the scene the point is.
    /// The reverse of TileLeft/TileTop: tile (X, Y) has its diamond centre at
    ///   x = Size·256 + (X − Y)·256      y = Headroom + 68 + 128 + (X + Y)·128
    /// so we solve for X − Y and X + Y, then for X and Y. The result can be off the map.
    /// </summary>
    public GridPosition TileAt(double xFraction, double yFraction)
    {
        double x = xFraction * SceneWidth;
        double y = yFraction * SceneHeight;

        double xMinusY = (x - Size * HalfWidth) / HalfWidth;
        double xPlusY = (y - (Headroom + FaceTop + FaceHeight / 2)) / HalfHeight;

        return new GridPosition(
            (int)Math.Round((xPlusY + xMinusY) / 2),
            (int)Math.Round((xPlusY - xMinusY) / 2));
    }

    // ---------- Helpers ----------

    // Turns pack pixels into % of the scene. Width % is of the scene width, height % of the scene height.
    private string Box(double left, double top, double? width, double? height = null)
    {
        var style = $"left: {Pct(left, SceneWidth)}%; top: {Pct(top, SceneHeight)}%;";
        if (width is double w) style += $" width: {Pct(w, SceneWidth)}%;";
        if (height is double h) style += $" height: {Pct(h, SceneHeight)}%;";
        return style;
    }

    // InvariantCulture makes sure numbers use a dot (12.5), not a comma (12,5), which CSS needs.
    private static string Pct(double value, double total) => Num(value / total * 100);

    private static string Num(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string Css(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}