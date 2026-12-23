namespace TaskKeep.Core.Map;

/// <summary>
/// The trees, bushes and rocks every new kingdom starts with. Always the same pattern, so the
/// game is fair and the tests are predictable. They stay near the edges, so the middle of the
/// land is free for the first buildings.
/// </summary>
public static class Wilderness
{
    public static IReadOnlyList<(ObstacleKind Kind, GridPosition Position, int Variant)> Starting { get; } =
        new List<(ObstacleKind, GridPosition, int)>
        {
            // Trees (variant = which tree picture)
            (ObstacleKind.Tree, new GridPosition(0, 0), 0),
            (ObstacleKind.Tree, new GridPosition(1, 0), 3),
            (ObstacleKind.Tree, new GridPosition(0, 1), 1),
            (ObstacleKind.Tree, new GridPosition(7, 0), 7),
            (ObstacleKind.Tree, new GridPosition(6, 0), 2),
            (ObstacleKind.Tree, new GridPosition(7, 1), 9),
            (ObstacleKind.Tree, new GridPosition(0, 4), 4),
            (ObstacleKind.Tree, new GridPosition(0, 5), 0),
            (ObstacleKind.Tree, new GridPosition(7, 6), 8),
            (ObstacleKind.Tree, new GridPosition(6, 7), 1),
            (ObstacleKind.Tree, new GridPosition(7, 7), 10),
            (ObstacleKind.Tree, new GridPosition(3, 7), 5),

            // Bushes
            (ObstacleKind.Bush, new GridPosition(4, 0), 0),
            (ObstacleKind.Bush, new GridPosition(1, 6), 1),
            (ObstacleKind.Bush, new GridPosition(5, 7), 0),
            (ObstacleKind.Bush, new GridPosition(7, 4), 1),

            // Rocks
            (ObstacleKind.Rock, new GridPosition(2, 0), 1),
            (ObstacleKind.Rock, new GridPosition(7, 3), 3),
            (ObstacleKind.Rock, new GridPosition(1, 7), 2),
            (ObstacleKind.Rock, new GridPosition(4, 6), 0),
        };
}