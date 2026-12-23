using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Map;

/// <summary>
/// A tree, bush or rock standing on a tile of the town land. Nothing can be built on its tile
/// until the player pays to clear it.
/// </summary>
public class Obstacle
{
    public Guid Id { get; private init; } = Guid.NewGuid();

    public ObstacleKind Kind { get; }
    public GridPosition Position { get; }

    // Which picture to show (e.g. a pine or a pink tree). Only the drawing code cares about it.
    public int Variant { get; }

    public int ClearCost => ClearCostFor(Kind);

    // What it costs to clear one obstacle of this kind.
    public static int ClearCostFor(ObstacleKind kind) => kind switch
    {
        ObstacleKind.Bush => 5,
        ObstacleKind.Tree => 15,
        ObstacleKind.Rock => 25,
        _ => 0
    };

    public Obstacle(ObstacleKind kind, GridPosition position, int variant = 0)
    {
        Kind = kind;
        Position = position;
        Variant = Math.Max(0, variant);
    }

    // Copy this obstacle into save data.
    public ObstacleSnapshot ToSnapshot() => new(Id, Kind, Position.X, Position.Y, Variant);

    // Rebuild an obstacle from save data.
    public static Obstacle FromSnapshot(ObstacleSnapshot data) =>
        new(data.Kind, new GridPosition(data.X, data.Y), data.Variant)
        {
            Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id
        };
}