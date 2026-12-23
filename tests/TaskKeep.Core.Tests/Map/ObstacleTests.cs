using TaskKeep.Core.Map;

namespace TaskKeep.Core.Tests.Map;

public class ObstacleTests
{
    [Theory]
    [InlineData(ObstacleKind.Bush, 5)]
    [InlineData(ObstacleKind.Tree, 15)]
    [InlineData(ObstacleKind.Rock, 25)]
    public void ClearCost_DependsOnKind(ObstacleKind kind, int expected)
    {
        var obstacle = new Obstacle(kind, new GridPosition(1, 1));

        Assert.Equal(expected, obstacle.ClearCost);
    }

    [Fact]
    public void Snapshot_RoundTrip_KeepsEverything()
    {
        var original = new Obstacle(ObstacleKind.Tree, new GridPosition(2, 6), variant: 7);

        var loaded = Obstacle.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal(ObstacleKind.Tree, loaded.Kind);
        Assert.Equal(new GridPosition(2, 6), loaded.Position);
        Assert.Equal(7, loaded.Variant);
    }

    [Fact]
    public void Wilderness_IsOnTheMap_NotOnWater_AndHasNoDoubles()
    {
        var map = TownMap.CreateDefault();
        var positions = Wilderness.Starting.Select(w => w.Position).ToList();

        Assert.All(positions, p => Assert.True(map.IsBuildableGround(p)));
        Assert.Equal(positions.Count, positions.Distinct().Count());
    }

    [Fact]
    public void Wilderness_LeavesTheMiddleFree()
    {
        // The 4 × 4 middle of the land must be free, so a new player can build right away.
        var middle = Wilderness.Starting.Where(w =>
            w.Position.X is >= 2 and <= 5 && w.Position.Y is >= 2 and <= 5);

        Assert.Empty(middle);
    }
}