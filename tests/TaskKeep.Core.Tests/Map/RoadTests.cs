using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Map;

public class RoadTests
{
    private static readonly GridPosition Middle = new(3, 3);
    private static readonly GridPosition Water = new(0, 7);

    // A new town has 50 gold: enough for 10 road tiles.
    private static Town CreateTown() =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King),
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero)));

    // ---------- Building roads ----------

    [Fact]
    public void BuildRoad_CostsGold_AndPutsARoadOnTheTile()
    {
        var town = CreateTown();

        town.BuildRoad(Middle);

        Assert.True(town.HasRoad(Middle));
        Assert.Equal(Town.StartingGold - Town.RoadCost, town.Gold);
    }

    [Fact]
    public void RemoveRoad_GivesAllTheGoldBack()
    {
        var town = CreateTown();
        town.BuildRoad(Middle);

        town.RemoveRoad(Middle);

        Assert.False(town.HasRoad(Middle));
        Assert.Equal(Town.StartingGold, town.Gold);
    }

    [Fact]
    public void RemoveRoad_WithoutARoad_Throws_AndGivesNoGold()
    {
        var town = CreateTown();

        Assert.Throws<InvalidOperationException>(() => town.RemoveRoad(Middle));
        Assert.Equal(Town.StartingGold, town.Gold);
    }

    [Fact]
    public void BuildRoad_TwiceOnTheSameTile_Throws_AndCostsOnlyOnce()
    {
        var town = CreateTown();
        town.BuildRoad(Middle);

        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(Middle));
        Assert.Equal(Town.StartingGold - Town.RoadCost, town.Gold);
    }

    [Fact]
    public void BuildRoad_OnWaterTreesBuildingsOrOutside_Throws()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);
        var tree = town.Obstacles.First().Position;

        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(Middle));
        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(tree));
        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(Water));
        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(new GridPosition(-1, 3)));
    }

    [Fact]
    public void BuildRoad_WithoutEnoughGold_Throws()
    {
        var town = CreateTown();
        foreach (var tile in town.FreePositions().Take(10).ToList())
        {
            town.BuildRoad(tile);
        }

        Assert.Equal(0, town.Gold);
        Assert.Throws<InvalidOperationException>(() => town.BuildRoad(town.FreePositions().First()));
    }

    [Fact]
    public void Buildings_CantStandOnARoad()
    {
        var town = CreateTown();
        town.BuildRoad(Middle);

        Assert.False(town.CanPlaceAt(Middle));
        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Farm, Middle));
    }

    // ---------- Turning buildings ----------

    [Fact]
    public void TurnBuilding_IsFree_AndTurnsBackTheSecondTime()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);
        int gold = town.Gold;

        town.TurnBuilding(farm.Id);
        Assert.True(farm.IsTurned);

        town.TurnBuilding(farm.Id);
        Assert.False(farm.IsTurned);
        Assert.Equal(gold, town.Gold);
    }

    [Fact]
    public void Build_CanStartTurned()
    {
        var farm = CreateTown().Build(BuildingType.Farm, Middle, turned: true);

        Assert.True(farm.IsTurned);
    }

    // ---------- Villagers ----------

    [Fact]
    public void Villagers_PreferTheRoad()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, new GridPosition(2, 2));

        // A small round road of 4 tiles (the farm left 20 gold: just enough).
        foreach (var tile in new GridPosition[] { new(3, 3), new(4, 3), new(4, 4), new(3, 4) })
        {
            town.BuildRoad(tile);
        }

        int onRoad = 0;
        int total = 0;
        var folk = new Townsfolk(new Random(42));
        for (int i = 0; i < 500; i++)
        {
            folk.Step(town, DayPhase.Day);
            onRoad += folk.Villagers.Count(v => town.HasRoad(v.Position));
            total += folk.Villagers.Count;
        }

        // 4 road tiles out of more than 30 walkable ones would be about 12% by chance.
        Assert.True(onRoad > total * 0.3, $"Only {onRoad} of {total} steps were on the road.");
    }

    // ---------- Saving ----------

    [Fact]
    public void Save_KeepsRoads_AndTurnedBuildings()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle, turned: true);
        town.BuildRoad(new GridPosition(3, 4));
        town.BuildRoad(new GridPosition(4, 4));

        var loaded = Backup.Read(Backup.Write(town));

        Assert.True(loaded.Buildings.Single().IsTurned);
        Assert.Equal(2, loaded.Roads.Count);
        Assert.True(loaded.HasRoad(new GridPosition(3, 4)));
        Assert.True(loaded.HasRoad(new GridPosition(4, 4)));
    }

    [Fact]
    public void OldSave_WithoutRoads_Loads()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);
        var oldSave = town.ToSnapshot() with { Version = 14, Roads = null };

        var loaded = Town.FromSnapshot(oldSave);

        Assert.Empty(loaded.Roads);
        Assert.Single(loaded.Buildings);
    }

    [Fact]
    public void BrokenSave_RoadUnderABuildingOrOffTheMap_IsSkipped()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);
        var broken = town.ToSnapshot() with
        {
            Roads = new List<RoadSnapshot> { new(3, 3), new(99, 0), new(4, 4), new(4, 4) }
        };

        var loaded = Town.FromSnapshot(broken);

        Assert.Equal(new GridPosition(4, 4), Assert.Single(loaded.Roads));
    }
}
