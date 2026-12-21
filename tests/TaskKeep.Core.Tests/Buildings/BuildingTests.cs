using TaskKeep.Core.Buildings;

namespace TaskKeep.Core.Tests.Buildings;

public class BuildingTests
{
    [Fact]
    public void NewBuilding_IsLevelZeroAndNotBuilt()
    {
        var building = new Building(BuildingType.Farm);

        Assert.Equal(0, building.Level);
        Assert.False(building.IsBuilt);
    }

    [Theory]
    [InlineData(BuildingType.Farm, 30)]
    [InlineData(BuildingType.Tavern, 50)]
    [InlineData(BuildingType.Blacksmith, 60)]
    [InlineData(BuildingType.Market, 80)]
    [InlineData(BuildingType.Castle, 200)]
    public void NextUpgradeCost_AtLevelZero_IsBaseCost(BuildingType type, int expectedCost)
    {
        var building = new Building(type);

        Assert.Equal(expectedCost, building.NextUpgradeCost);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 45)]
    [InlineData(2, 68)]
    [InlineData(3, 101)]
    [InlineData(4, 152)]
    public void NextUpgradeCost_GrowsWithEachLevel(int upgrades, int expectedCost)
    {
        var farm = new Building(BuildingType.Farm);
        for (int i = 0; i < upgrades; i++)
        {
            farm.Upgrade();
        }

        Assert.Equal(expectedCost, farm.NextUpgradeCost);
    }

    [Fact]
    public void Upgrade_IncreasesLevelAndMarksAsBuilt()
    {
        var building = new Building(BuildingType.Tavern);

        building.Upgrade();

        Assert.Equal(1, building.Level);
        Assert.True(building.IsBuilt);
    }

    [Fact]
    public void NextUpgradeCost_AtMaxLevel_IsNull()
    {
        var building = UpgradeToMax(BuildingType.Market);

        Assert.True(building.IsMaxLevel);
        Assert.Null(building.NextUpgradeCost);
    }

    [Fact]
    public void Upgrade_AtMaxLevel_Throws()
    {
        var building = UpgradeToMax(BuildingType.Castle);

        Assert.Throws<InvalidOperationException>(() => building.Upgrade());
    }

    // Helper: creates a building and upgrades it to max level.
    private static Building UpgradeToMax(BuildingType type)
    {
        var building = new Building(type);
        for (int i = 0; i < Building.MaxLevel; i++)
        {
            building.Upgrade();
        }
        return building;
    }
}