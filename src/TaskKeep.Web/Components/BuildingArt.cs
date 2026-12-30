using TaskKeep.Core.Buildings;

namespace TaskKeep.Web.Components;

/// <summary>
/// Which picture belongs to a building, and how it fits on its tile.
///
/// The pack's pictures have very different sizes: a farm house is almost twice as wide as a barn.
/// So every picture has its own size here, and is moved so that the middle of the building
/// (where its walls touch the ground) is exactly in the middle of its tile.
/// </summary>
public static class BuildingArt
{
    /// <summary>
    /// Scale: how big the picture is drawn (1 = original size). Right and Down: how far the bottom centre
    /// of the picture is from the middle of the tile, in pack pixels (a tile is 512 wide).
    /// </summary>
    public readonly record struct Fit(double Scale, double Right, double Down);

    // e.g. "images/buildings/farm-3.webp" or "images/buildings/house-2.webp"
    // (no leading slash, because of the /TaskKeep/ base path)
    public static string Image(BuildingType type, int level, int look = 0)
    {
        int number = type == BuildingType.House ? look + 1 : level;
        return $"images/buildings/{type.ToString().ToLowerInvariant()}-{number}.webp";
    }

    public static string Image(Building building) => Image(building.Type, building.Level, building.Look);

    public static Fit FitFor(BuildingType type, int level) => (type, level) switch
    {
        (BuildingType.Farm, 1) => new(0.90, 1, 79),
        (BuildingType.Farm, 2) => new(0.90, -3, 118),
        (BuildingType.Farm, 3) => new(0.69, -4, 116),
        (BuildingType.Farm, 4) => new(0.70, 2, 129),
        (BuildingType.Farm, 5) => new(0.90, -32, 70),
        (BuildingType.Tavern, 1) => new(0.88, 1, 120),
        (BuildingType.Tavern, 2) => new(0.88, 2, 120),
        (BuildingType.Tavern, 3) => new(0.88, -2, 117),
        (BuildingType.Tavern, 4) => new(0.88, -1, 117),
        (BuildingType.Tavern, 5) => new(0.70, 2, 90),
        (BuildingType.Blacksmith, 1) => new(0.88, 1, 103),
        (BuildingType.Blacksmith, 2) => new(0.88, 2, 108),
        (BuildingType.Blacksmith, 3) => new(0.88, -4, 117),
        (BuildingType.Blacksmith, 4) => new(0.88, -3, 117),
        (BuildingType.Blacksmith, 5) => new(0.74, 0, 96),
        (BuildingType.Market, 1) => new(1.00, 1, 85),
        (BuildingType.Market, 2) => new(1.00, 1, 92),
        (BuildingType.Market, 3) => new(1.00, 1, 92),
        (BuildingType.Market, 4) => new(0.84, 0, 105),
        (BuildingType.Market, 5) => new(0.84, 1, 79),
        (BuildingType.Castle, 1) => new(1.00, 2, 95),
        (BuildingType.Castle, 2) => new(1.00, -2, 96),
        (BuildingType.Castle, 3) => new(1.00, 2, 96),
        (BuildingType.Castle, 4) => new(1.00, 2, 96),
        (BuildingType.Castle, 5) => new(1.00, -2, 96),
        (BuildingType.Library, 1) => new(0.88, 1, 120),
        (BuildingType.Library, 2) => new(0.88, 2, 120),
        (BuildingType.Library, 3) => new(0.88, -2, 117),
        (BuildingType.Library, 4) => new(0.88, -1, 117),
        (BuildingType.Library, 5) => new(0.88, -1, 117),
        (BuildingType.Bank, 1) => new(1.00, 1, 85),
        (BuildingType.Bank, _) => new(0.88, 0, 118),
        (BuildingType.House, _) => new(0.74, 1, 101),
        _ => new(0.88, 0, 118)
    };
}
