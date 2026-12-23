using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class TownTests
{
    private static readonly GridPosition Pond = new(0, 7);
    private static readonly GridPosition Middle = new(3, 3);

    private static Town CreateTown() => new("Emberhold", new Ruler("Misi", RulerTitle.King));

    // Helper: earns 50 gold with a Big quest (one per day gives gold).
    private static void EarnBigReward(Town town)
    {
        var quest = town.AddQuest("Big job", QuestSize.Big);
        town.CompleteQuest(quest.Id);
    }

    // ---------- Basics ----------

    [Fact]
    public void NewTown_StartsWith50Gold()
    {
        Assert.Equal(50, CreateTown().Gold);
    }

    [Fact]
    public void NewTown_HasNoBuildings()
    {
        Assert.Empty(CreateTown().Buildings);
    }

    [Fact]
    public void FullTitle_CombinesRulerAndTownName()
    {
        Assert.Equal("King Misi of Emberhold", CreateTown().FullTitle);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NewTown_WithEmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Town(name, new Ruler("Misi", RulerTitle.King)));
    }

    // ---------- Quests ----------

    [Fact]
    public void AddQuest_AppearsInActiveQuests()
    {
        var town = CreateTown();

        var quest = town.AddQuest("Learn C#", QuestSize.Medium);

        Assert.Contains(quest, town.ActiveQuests);
    }

    [Fact]
    public void CompleteQuest_AddsGoldToTown()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Clean the house", QuestSize.Big);

        int earned = town.CompleteQuest(quest.Id);

        Assert.Equal(50, earned);
        Assert.Equal(100, town.Gold);
    }

    [Fact]
    public void CompleteQuest_MovesItToCompletedQuests()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Go for a run", QuestSize.Small);

        town.CompleteQuest(quest.Id);

        Assert.DoesNotContain(quest, town.ActiveQuests);
        Assert.Contains(quest, town.CompletedQuests);
    }

    [Fact]
    public void CompleteQuest_WithUnknownId_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreateTown().CompleteQuest(Guid.NewGuid()));
    }

    // ---------- Building ----------

    [Fact]
    public void Build_SpendsGoldAndPlacesBuilding()
    {
        var town = CreateTown();

        var farm = town.Build(BuildingType.Farm, Middle);

        Assert.Equal(20, town.Gold);
        Assert.Single(town.Buildings);
        Assert.Equal(Middle, farm.Position);
        Assert.Same(farm, town.BuildingAt(Middle));
    }

    [Fact]
    public void BuildCost_GrowsWithEachCopy()
    {
        var town = CreateTown();
        Assert.Equal(30, town.BuildCost(BuildingType.Farm));

        town.Build(BuildingType.Farm, new GridPosition(1, 1));   // 50 → 20 gold
        Assert.Equal(45, town.BuildCost(BuildingType.Farm));

        EarnBigReward(town);                                       // 20 → 70 gold
        town.Build(BuildingType.Farm, new GridPosition(2, 2));   // 70 → 25 gold
        Assert.Equal(60, town.BuildCost(BuildingType.Farm));
        Assert.Equal(2, town.CountOf(BuildingType.Farm));
        Assert.Equal(25, town.Gold);
    }

    [Fact]
    public void BuildCost_OfOtherTypes_DoesNotChange()
    {
        var town = CreateTown();

        town.Build(BuildingType.Farm, Middle);

        Assert.Equal(50, town.BuildCost(BuildingType.Tavern));
    }

    [Fact]
    public void Build_OnWater_Throws_AndKeepsGold()
    {
        var town = CreateTown();

        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Farm, Pond));
        Assert.Equal(50, town.Gold);
        Assert.Empty(town.Buildings);
    }

    [Fact]
    public void Build_OnTakenTile_Throws()
    {
        var town = CreateTown();
        EarnBigReward(town);
        town.Build(BuildingType.Farm, Middle);

        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Tavern, Middle));
        Assert.Single(town.Buildings);
    }

    [Fact]
    public void Build_OutsideTheMap_Throws()
    {
        var town = CreateTown();

        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Farm, new GridPosition(8, 0)));
    }

    [Fact]
    public void Build_WithoutEnoughGold_Throws_AndKeepsGold()
    {
        var town = CreateTown();

        Assert.False(town.CanAfford(BuildingType.Castle));
        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Castle, Middle));
        Assert.Equal(50, town.Gold);
    }

    [Fact]
    public void CanPlaceAt_FalseForWaterTakenAndOffMap_TrueForFreeGrass()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);

        Assert.False(town.CanPlaceAt(Pond));
        Assert.False(town.CanPlaceAt(Middle));
        Assert.False(town.CanPlaceAt(new GridPosition(-1, 2)));
        Assert.True(town.CanPlaceAt(new GridPosition(5, 5)));
    }

    [Fact]
    public void FreePositions_LeaveOutPondObstaclesAndBuildings()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);

        // 64 tiles − 1 pond − the starting trees/bushes/rocks − 1 farm
        int expected = 64 - 1 - town.Obstacles.Count - 1;
        Assert.Equal(expected, town.FreePositions().Count());
    }

    // ---------- Wild land ----------

    [Fact]
    public void NewTown_StartsWithTheWildernessPattern()
    {
        var town = CreateTown();

        Assert.Equal(Wilderness.Starting.Count, town.Obstacles.Count);
        Assert.All(town.Obstacles, o => Assert.True(town.Map.IsBuildableGround(o.Position)));
    }

    [Fact]
    public void Build_OnAnObstacle_Throws()
    {
        var town = CreateTown();
        var tree = town.Obstacles.First(o => o.Kind == ObstacleKind.Tree);

        Assert.False(town.CanPlaceAt(tree.Position));
        Assert.Throws<InvalidOperationException>(() => town.Build(BuildingType.Farm, tree.Position));
    }

    [Theory]
    [InlineData(ObstacleKind.Bush, 5)]
    [InlineData(ObstacleKind.Tree, 15)]
    [InlineData(ObstacleKind.Rock, 25)]
    public void ClearObstacle_SpendsGold_AndFreesTheTile(ObstacleKind kind, int cost)
    {
        var town = CreateTown();
        var obstacle = town.Obstacles.First(o => o.Kind == kind);

        town.ClearObstacle(obstacle.Id);

        Assert.Equal(50 - cost, town.Gold);
        Assert.DoesNotContain(obstacle, town.Obstacles);
        Assert.True(town.CanPlaceAt(obstacle.Position));
    }

    [Fact]
    public void ClearObstacle_WithoutEnoughGold_Throws_AndKeepsIt()
    {
        var town = CreateTown();
        town.Build(BuildingType.Farm, Middle);                       // 50 → 20
        var rock = town.Obstacles.First(o => o.Kind == ObstacleKind.Rock); // costs 25

        Assert.False(town.CanClear(rock.Id));
        Assert.Throws<InvalidOperationException>(() => town.ClearObstacle(rock.Id));
        Assert.Contains(rock, town.Obstacles);
        Assert.Equal(20, town.Gold);
    }

    [Fact]
    public void ClearObstacle_WithUnknownId_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreateTown().ClearObstacle(Guid.NewGuid()));
    }

    [Fact]
    public void MoveBuilding_OntoAnObstacle_Throws()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);
        var bush = town.Obstacles.First(o => o.Kind == ObstacleKind.Bush);

        Assert.Throws<InvalidOperationException>(() => town.MoveBuilding(farm.Id, bush.Position));
    }

    // ---------- Moving ----------

    [Fact]
    public void MoveBuilding_ChangesPosition_AndIsFree()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);
        var target = new GridPosition(6, 2);

        town.MoveBuilding(farm.Id, target);

        Assert.Equal(target, farm.Position);
        Assert.Null(town.BuildingAt(Middle));
        Assert.Equal(20, town.Gold);
    }

    [Fact]
    public void MoveBuilding_ToTakenTile_Throws()
    {
        var town = CreateTown();
        EarnBigReward(town);
        var farm = town.Build(BuildingType.Farm, Middle);
        var other = new GridPosition(1, 1);
        town.Build(BuildingType.Farm, other);

        Assert.Throws<InvalidOperationException>(() => town.MoveBuilding(farm.Id, other));
        Assert.Equal(Middle, farm.Position);
    }

    [Fact]
    public void MoveBuilding_ToItsOwnTile_DoesNothing()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);

        town.MoveBuilding(farm.Id, Middle);

        Assert.Equal(Middle, farm.Position);
    }

    [Fact]
    public void MoveBuilding_OntoWater_Throws()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);

        Assert.Throws<InvalidOperationException>(() => town.MoveBuilding(farm.Id, Pond));
    }

    // ---------- Upgrading ----------

    [Fact]
    public void UpgradeBuilding_SpendsGoldAndRaisesLevel()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);   // 50 → 20
        EarnBigReward(town);                                  // 20 → 70

        town.UpgradeBuilding(farm.Id);                        // costs 45

        Assert.Equal(25, town.Gold);
        Assert.Equal(2, farm.Level);
    }

    [Fact]
    public void CanUpgrade_WithoutEnoughGold_IsFalse()
    {
        var town = CreateTown();
        var farm = town.Build(BuildingType.Farm, Middle);   // 20 gold left, upgrade costs 45

        Assert.False(town.CanUpgrade(farm.Id));
        Assert.Throws<InvalidOperationException>(() => town.UpgradeBuilding(farm.Id));
        Assert.Equal(20, town.Gold);
    }

    [Fact]
    public void UpgradeBuilding_WithUnknownId_Throws()
    {
        Assert.Throws<ArgumentException>(() => CreateTown().UpgradeBuilding(Guid.NewGuid()));
    }
}