using System.Text.Json;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Saving;

public class SaveLoadTests
{
    private static readonly GridPosition FarmSpot = new(2, 5);

    // A town with some progress: gold earned and spent, quests done, a building upgraded.
    private static Town CreatePlayedTown()
    {
        var town = new Town("Emberhold", new Ruler("Aura", RulerTitle.Queen));

        var done = town.AddQuest("Go to the gym", QuestSize.Big);
        town.AddQuest("Read a book", QuestSize.Small);
        town.CompleteQuest(done.Id);                       // 50 → 100

        var farm = town.Build(BuildingType.Farm, FarmSpot); // 100 → 70
        town.UpgradeBuilding(farm.Id);                      // 70 → 25, level 2

        return town;
    }

    [Fact]
    public void RoundTrip_KeepsTownRulerAndGold()
    {
        var original = CreatePlayedTown();

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Ruler.Name, loaded.Ruler.Name);
        Assert.Equal(original.Ruler.Title, loaded.Ruler.Title);
        Assert.Equal(original.Gold, loaded.Gold);
    }

    [Fact]
    public void RoundTrip_KeepsQuests()
    {
        var original = CreatePlayedTown();

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Quests.Count, loaded.Quests.Count);
        for (int i = 0; i < original.Quests.Count; i++)
        {
            Assert.Equal(original.Quests[i].Id, loaded.Quests[i].Id);
            Assert.Equal(original.Quests[i].Title, loaded.Quests[i].Title);
            Assert.Equal(original.Quests[i].IsCompleted, loaded.Quests[i].IsCompleted);
            Assert.Equal(original.Quests[i].GoldEarned, loaded.Quests[i].GoldEarned);
        }
    }

    [Fact]
    public void RoundTrip_KeepsBuildingIdLevelAndPosition()
    {
        var original = CreatePlayedTown();
        var originalFarm = original.Buildings.Single();

        var loaded = Town.FromSnapshot(original.ToSnapshot());
        var loadedFarm = loaded.Buildings.Single();

        Assert.Equal(originalFarm.Id, loadedFarm.Id);
        Assert.Equal(BuildingType.Farm, loadedFarm.Type);
        Assert.Equal(2, loadedFarm.Level);
        Assert.Equal(FarmSpot, loadedFarm.Position);
    }

    [Fact]
    public void RoundTrip_ThroughJson_Works()
    {
        var original = CreatePlayedTown();

        // Turn it into JSON text and back, exactly like saving to the phone.
        string json = JsonSerializer.Serialize(original.ToSnapshot());
        var snapshot = JsonSerializer.Deserialize<TownSnapshot>(json)!;
        var loaded = Town.FromSnapshot(snapshot);

        Assert.Equal(original.Gold, loaded.Gold);
        Assert.Equal(original.Quests.Count, loaded.Quests.Count);
        Assert.Equal(FarmSpot, loaded.Buildings.Single().Position);
    }

    [Fact]
    public void RoundTrip_KeepsObstacles_AndClearedOnesStayGone()
    {
        var original = CreatePlayedTown();
        var cleared = original.Obstacles.First(o => o.Kind == ObstacleKind.Bush);
        original.ClearObstacle(cleared.Id);

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Obstacles.Count, loaded.Obstacles.Count);
        Assert.Null(loaded.ObstacleAt(cleared.Position));
        for (int i = 0; i < original.Obstacles.Count; i++)
        {
            Assert.Equal(original.Obstacles[i].Id, loaded.Obstacles[i].Id);
            Assert.Equal(original.Obstacles[i].Kind, loaded.Obstacles[i].Kind);
            Assert.Equal(original.Obstacles[i].Position, loaded.Obstacles[i].Position);
            Assert.Equal(original.Obstacles[i].Variant, loaded.Obstacles[i].Variant);
        }
    }

    [Fact]
    public void Load_Version3Save_GetsTheWilderness_AroundItsBuildings()
    {
        // A version 3 save: a Farm on a tile where the wilderness would put a tree, and no obstacles.
        var treeSpot = Wilderness.Starting.First(w => w.Kind == ObstacleKind.Tree).Position;
        var data = EmptySave(new BuildingSnapshot(BuildingType.Farm, 1, Guid.NewGuid(), treeSpot.X, treeSpot.Y))
            with
        { Version = 3 };

        var loaded = Town.FromSnapshot(data);

        Assert.Equal(treeSpot, loaded.Buildings.Single().Position);   // the farm keeps its tile
        Assert.Null(loaded.ObstacleAt(treeSpot));                      // no tree on top of it
        Assert.Equal(Wilderness.Starting.Count - 1, loaded.Obstacles.Count);
    }

    [Fact]
    public void Load_WithBrokenLevel_ClampsToMax()
    {
        var data = EmptySave(new BuildingSnapshot(BuildingType.Market, 99, Guid.NewGuid(), 4, 4));

        var loaded = Town.FromSnapshot(data);

        Assert.Equal(Building.MaxLevel, loaded.Buildings.Single().Level);
    }

    [Fact]
    public void Load_OldVersion2Save_KeepsBuiltBuildings_AndPlacesThem()
    {
        // Version 2 saves had all five types, unbuilt ones at level 0, and no IDs or positions.
        var data = EmptySave(
            new BuildingSnapshot(BuildingType.Farm, 2),
            new BuildingSnapshot(BuildingType.Tavern, 1),
            new BuildingSnapshot(BuildingType.Blacksmith, 0),
            new BuildingSnapshot(BuildingType.Market, 0),
            new BuildingSnapshot(BuildingType.Castle, 0)) with
        { Version = 2 };

        var loaded = Town.FromSnapshot(data);

        Assert.Equal(2, loaded.Buildings.Count);
        Assert.Equal(2, loaded.Buildings.Single(b => b.Type == BuildingType.Farm).Level);
        Assert.All(loaded.Buildings, b => Assert.NotEqual(Guid.Empty, b.Id));
        Assert.All(loaded.Buildings, b => Assert.True(loaded.Map.IsBuildableGround(b.Position)));
        Assert.NotEqual(loaded.Buildings[0].Position, loaded.Buildings[1].Position);
    }

    [Fact]
    public void Load_TwoBuildingsOnOneTile_MovesTheSecond()
    {
        var data = EmptySave(
            new BuildingSnapshot(BuildingType.Farm, 1, Guid.NewGuid(), 3, 3),
            new BuildingSnapshot(BuildingType.Tavern, 1, Guid.NewGuid(), 3, 3));

        var loaded = Town.FromSnapshot(data);

        Assert.Equal(2, loaded.Buildings.Count);
        Assert.Equal(new GridPosition(3, 3), loaded.Buildings[0].Position);
        Assert.NotEqual(new GridPosition(3, 3), loaded.Buildings[1].Position);
    }

    // Helper: a save file with no quests and the given buildings.
    private static TownSnapshot EmptySave(params BuildingSnapshot[] buildings) => new(
        TownSnapshot.CurrentVersion,
        "Emberhold",
        "Aura",
        RulerTitle.Queen,
        100,
        new List<QuestSnapshot>(),
        buildings.ToList());
}