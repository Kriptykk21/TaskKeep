using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Buildings;

public class HouseTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    // A town with plenty of gold, loaded from a changed save.
    private static Town CreateRichTown() =>
        Town.FromSnapshot(
            new Town("Emberhold", new Ruler("Misi", RulerTitle.King), Clock).ToSnapshot() with { Gold = 100_000 },
            Clock);

    private static Building BuildAnywhere(Town town, BuildingType type) =>
        town.Build(type, town.FindFreePositionNearCenter()!.Value);

    private static void UpgradeTo(Town town, Building building, int level)
    {
        while (building.Level < level) town.UpgradeBuilding(building.Id);
    }

    // ---------- Houses ----------

    [Fact]
    public void Houses_AlwaysCostTheSame()
    {
        var town = CreateRichTown();
        int first = town.BuildCost(BuildingType.House);

        BuildAnywhere(town, BuildingType.House);
        BuildAnywhere(town, BuildingType.House);

        Assert.Equal(20, first);
        Assert.Equal(first, town.BuildCost(BuildingType.House));
    }

    [Fact]
    public void House_CantBeUpgraded()
    {
        var town = CreateRichTown();
        var house = BuildAnywhere(town, BuildingType.House);

        Assert.Null(house.NextUpgradeCost);
        Assert.False(town.CanUpgrade(house.Id));
        Assert.Throws<InvalidOperationException>(() => town.UpgradeBuilding(house.Id));
    }

    [Fact]
    public void ChangeLook_GoesThroughAllPictures_AndStartsAgain()
    {
        var town = CreateRichTown();
        var house = town.Build(BuildingType.House, new GridPosition(3, 3), look: Building.HouseLooks - 1);

        town.ChangeHouseLook(house.Id);

        Assert.Equal(0, house.Look);
    }

    [Fact]
    public void RemoveHouse_GivesTheGoldBack_AndFreesTheTile()
    {
        var town = CreateRichTown();
        int gold = town.Gold;
        var house = town.Build(BuildingType.House, new GridPosition(3, 3));

        town.RemoveHouse(house.Id);

        Assert.Equal(gold, town.Gold);
        Assert.Empty(town.Buildings);
        Assert.True(town.CanPlaceAt(new GridPosition(3, 3)));
    }

    [Fact]
    public void OtherBuildings_CantBeRemovedOrRepainted()
    {
        var town = CreateRichTown();
        var farm = BuildAnywhere(town, BuildingType.Farm);

        Assert.Throws<InvalidOperationException>(() => town.RemoveHouse(farm.Id));
        Assert.Throws<InvalidOperationException>(() => town.ChangeHouseLook(farm.Id));
    }

    [Fact]
    public void Houses_DontCountForTheBuilderAchievement()
    {
        var town = CreateRichTown();
        for (int i = 0; i < 5; i++) BuildAnywhere(town, BuildingType.House);

        Assert.Equal(0, town.ProgressOf(Achievement.Builder));
    }

    [Fact]
    public void Houses_BringVillagers()
    {
        var town = CreateRichTown();
        BuildAnywhere(town, BuildingType.Farm);
        Assert.Equal(2, Townsfolk.CountFor(town, DayPhase.Day));

        for (int i = 0; i < 3; i++) BuildAnywhere(town, BuildingType.House);
        Assert.Equal(5, Townsfolk.CountFor(town, DayPhase.Day));

        for (int i = 0; i < 10; i++) BuildAnywhere(town, BuildingType.House);
        Assert.Equal(2 + Townsfolk.MaxResidents, Townsfolk.CountFor(town, DayPhase.Day));
    }

    [Fact]
    public void Save_KeepsTheLookOfAHouse()
    {
        var town = CreateRichTown();
        town.Build(BuildingType.House, new GridPosition(3, 3), look: 4);

        var loaded = Backup.Read(Backup.Write(town));

        Assert.Equal(BuildingType.House, loaded.Buildings.Single().Type);
        Assert.Equal(4, loaded.Buildings.Single().Look);
    }

    // ---------- Better roads ----------

    [Fact]
    public void Roads_GetBetter_WhenAllBuildingsReachALevel()
    {
        var town = CreateRichTown();
        var farm = BuildAnywhere(town, BuildingType.Farm);
        var tavern = BuildAnywhere(town, BuildingType.Tavern);
        var market = BuildAnywhere(town, BuildingType.Market);

        UpgradeTo(town, farm, 3);
        UpgradeTo(town, tavern, 3);
        Assert.Equal(1, town.RoadLevel);   // the market is still level 1

        UpgradeTo(town, market, 2);
        Assert.Equal(2, town.RoadLevel);

        UpgradeTo(town, market, 5);
        Assert.Equal(3, town.RoadLevel);
    }

    [Fact]
    public void Roads_NeedAtLeastThreeBuildings_AndHousesDontCount()
    {
        var town = CreateRichTown();
        UpgradeTo(town, BuildAnywhere(town, BuildingType.Farm), 5);
        UpgradeTo(town, BuildAnywhere(town, BuildingType.Tavern), 5);
        BuildAnywhere(town, BuildingType.House);

        Assert.Equal(1, town.RoadLevel);
    }

    [Fact]
    public void Roads_NeverGetWorse_WhenSomethingNewIsBuilt()
    {
        var town = CreateRichTown();
        foreach (var type in new[] { BuildingType.Farm, BuildingType.Tavern, BuildingType.Market })
        {
            UpgradeTo(town, BuildAnywhere(town, type), 4);
        }

        BuildAnywhere(town, BuildingType.Library);

        Assert.Equal(1, town.SharedBuildingLevel);
        Assert.Equal(4, town.RoadLevel);
        Assert.Equal(4, Backup.Read(Backup.Write(town)).RoadLevel);
    }

    [Fact]
    public void OldSave_GetsTheRoadsItsBuildingsHaveEarned()
    {
        var town = CreateRichTown();
        foreach (var type in new[] { BuildingType.Farm, BuildingType.Tavern, BuildingType.Market })
        {
            UpgradeTo(town, BuildAnywhere(town, type), 2);
        }

        var oldSave = town.ToSnapshot() with { Version = 15, RoadLevel = 1 };

        Assert.Equal(2, Town.FromSnapshot(oldSave, Clock).RoadLevel);
    }
}
