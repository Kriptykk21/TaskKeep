namespace TaskKeep.Core.Map;

/// <summary>
/// The ground of the town: a square grid of tiles. For the same size it is the same for every player,
/// so only its size is saved, and what stands on it.
/// </summary>
public sealed class TownMap
{
    public const int DefaultSize = 8;

    // The land grows in steps: 8 → 10 → 12 → 14.
    public const int SizeStep = 2;
    public const int MaxSize = 14;

    private readonly Terrain[,] _terrain;

    public int Size { get; }

    public TownMap(int size = DefaultSize)
    {
        if (size < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "The map needs at least one tile.");
        }

        Size = size;
        _terrain = new Terrain[size, size]; // every tile starts as Grass (the first enum value)
    }

    /// <summary>The standard 8 × 8 map: grass with a small pond in the left corner.</summary>
    public static TownMap CreateDefault() => Create(DefaultSize);

    /// <summary>
    /// The map of a town that has grown to this size. New land is added at the front, so every
    /// old tile (and the pond) keeps its position. A size that doesn't exist becomes the closest smaller one.
    /// </summary>
    public static TownMap Create(int size)
    {
        int steps = (Math.Clamp(size, DefaultSize, MaxSize) - DefaultSize) / SizeStep;
        var map = new TownMap(DefaultSize + steps * SizeStep);
        map._terrain[0, DefaultSize - 1] = Terrain.Water;
        return map;
    }

    /// <summary>True when the position is on the map.</summary>
    public bool IsInside(GridPosition position) =>
        position.X >= 0 && position.Y >= 0 &&
        position.X < Size && position.Y < Size;

    /// <summary>What the tile at this position is made of.</summary>
    public Terrain TerrainAt(GridPosition position)
    {
        if (!IsInside(position))
        {
            throw new ArgumentOutOfRangeException(nameof(position), $"{position} is outside the map.");
        }

        return _terrain[position.X, position.Y];
    }

    /// <summary>True when the ground allows a building (on the map and not water).</summary>
    public bool IsBuildableGround(GridPosition position) =>
        IsInside(position) && TerrainAt(position) == Terrain.Grass;

    /// <summary>Every position on the map, row by row.</summary>
    public IEnumerable<GridPosition> AllPositions()
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                yield return new GridPosition(x, y);
            }
        }
    }
}