using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Map;

public class LandTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    private static readonly GridPosition CastleTile = new(3, 3);

    // A town with this much gold and a Castle of this level (0 = no Castle).
    private static Town CreateTown(int gold = 100_000, int castleLevel = 5)
    {
        var data = new Town("Emberhold", new Ruler("Misi", RulerTitle.King), Clock).ToSnapshot() with { Gold = gold };

        if (castleLevel > 0)
        {
            data.Buildings.Add(new BuildingSnapshot(
                BuildingType.Castle, castleLevel, Guid.NewGuid(), CastleTile.X, CastleTile.Y));
        }

        return Town.FromSnapshot(data, Clock);
    }

    [Fact]
    public void Land_GrowsInThreeSteps_AndThenStops()
    {
        var town = CreateTown();
        var sizes = new List<int> { town.Map.Size };

        while (town.NextLandSize is not null)
        {
            town.ExtendLand();
            sizes.Add(town.Map.Size);
        }

        Assert.Equal("8, 10, 12, 14", string.Join(", ", sizes));
        Assert.Equal(100_000 - 200 - 500 - 1000, town.Gold);
        Assert.False(town.CanExtendLand);
        Assert.Throws<InvalidOperationException>(town.ExtendLand);
    }

    [Theory]
    [InlineData(0, 0)]   // no Castle: no new land
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(5, 3)]
    public void EveryStep_NeedsAStrongerCastle(int castleLevel, int expectedSteps)
    {
        var town = CreateTown(castleLevel: castleLevel);
        int steps = 0;

        while (town.CanExtendLand)
        {
            town.ExtendLand();
            steps++;
        }

        Assert.Equal(expectedSteps, steps);
    }

    [Fact]
    public void ExtendLand_WithoutEnoughGold_Throws_AndChangesNothing()
    {
        var town = CreateTown(gold: 199);

        Assert.Throws<InvalidOperationException>(town.ExtendLand);
        Assert.Equal(8, town.Map.Size);
        Assert.Equal(199, town.Gold);
    }

    [Fact]
    public void ExtendLand_KeepsEverythingInItsPlace()
    {
        var town = CreateTown();
        town.BuildRoad(new GridPosition(4, 4));
        var trees = town.Obstacles.Select(o => (o.Id, o.Position)).ToList();

        town.ExtendLand();

        Assert.Equal(CastleTile, town.Buildings.Single().Position);
        Assert.True(town.HasRoad(new GridPosition(4, 4)));
        Assert.Equal(Terrain.Water, town.Map.TerrainAt(new GridPosition(0, 7)));
        Assert.All(trees, tree => Assert.Equal(tree.Position, town.GetObstacle(tree.Id).Position));
    }

    [Fact]
    public void NewLand_HasTheTreesOfTheForest_AndAFreeRow()
    {
        var town = CreateTown();
        town.ExtendLand();

        // The row that was the path around the town is free…
        for (int i = 0; i <= 8; i++)
        {
            Assert.True(town.CanPlaceAt(new GridPosition(8, i)));
            Assert.True(town.CanPlaceAt(new GridPosition(i, 8)));
        }

        // …and on the outer row stands exactly what the forest had there.
        for (int i = 0; i <= 9; i++)
        {
            var tile = new GridPosition(9, i);
            Assert.Equal(Forest.At(tile)?.Kind, town.ObstacleAt(tile)?.Kind);
        }

        Assert.Contains(town.Obstacles, o => o.Position.X == 9 || o.Position.Y == 9);
    }

    [Fact]
    public void NewLand_DoesNotTakeTheTamerAchievementAway()
    {
        var town = CreateTown();
        foreach (var obstacle in town.Obstacles.ToList()) town.ClearObstacle(obstacle.Id);
        Assert.True(town.IsAchieved(Achievement.TamerOfTheWild));

        town.ExtendLand();

        Assert.NotEmpty(town.Obstacles);
        Assert.True(town.IsAchieved(Achievement.TamerOfTheWild));
    }

    [Fact]
    public void Save_KeepsTheSize_AndWhatStandsOnTheNewLand()
    {
        var town = CreateTown();
        town.ExtendLand();
        town.Build(BuildingType.House, new GridPosition(8, 8));
        int obstacles = town.Obstacles.Count;

        var loaded = Backup.Read(Backup.Write(town));

        Assert.Equal(10, loaded.Map.Size);
        Assert.Equal(BuildingType.House, loaded.BuildingAt(new GridPosition(8, 8))?.Type);
        Assert.Equal(obstacles, loaded.Obstacles.Count);
    }

    [Theory]
    [InlineData(8, 8)]
    [InlineData(0, 8)]      // broken saves
    [InlineData(-5, 8)]
    [InlineData(11, 10)]
    [InlineData(999, 14)]
    public void Load_OnlyAllowsSizesThatExist(int saved, int expected)
    {
        var data = CreateTown().ToSnapshot() with { LandSize = saved };

        Assert.Equal(expected, Town.FromSnapshot(data, Clock).Map.Size);
    }
}
