using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;

namespace TaskKeep.Core.Tests.Buildings;

public class BuildingTests
{
    private static readonly GridPosition Spot = new(3, 4);

    [Fact]
    public void NewBuilding_IsLevelOne_AtItsPosition()
    {
        var building = new Building(BuildingType.Farm, Spot);

        Assert.Equal(1, building.Level);
        Assert.Equal(Spot, building.Position);
    }

    [Fact]
    public void NewBuildings_GetDifferentIds()
    {
        var first = new Building(BuildingType.Farm, Spot);
        var second = new Building(BuildingType.Farm, Spot);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData(BuildingType.Farm, 30)]
    [InlineData(BuildingType.Tavern, 50)]
    [InlineData(BuildingType.Blacksmith, 60)]
    [InlineData(BuildingType.Market, 80)]
    [InlineData(BuildingType.Castle, 200)]
    public void BaseCostFor_EachType(BuildingType type, int expectedCost)
    {
        Assert.Equal(expectedCost, Building.BaseCostFor(type));
    }

    [Theory]
    [InlineData(0, 45)]   // level 1 → 2
    [InlineData(1, 68)]   // level 2 → 3
    [InlineData(2, 101)]  // level 3 → 4
    [InlineData(3, 152)]  // level 4 → 5
    public void NextUpgradeCost_GrowsWithEachLevel(int upgrades, int expectedCost)
    {
        var farm = new Building(BuildingType.Farm, Spot);
        for (int i = 0; i < upgrades; i++)
        {
            farm.Upgrade();
        }

        Assert.Equal(expectedCost, farm.NextUpgradeCost);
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

    [Fact]
    public void MoveTo_ChangesPosition()
    {
        var building = new Building(BuildingType.Tavern, Spot);

        building.MoveTo(new GridPosition(6, 1));

        Assert.Equal(new GridPosition(6, 1), building.Position);
    }

    // Helper: creates a building and upgrades it to max level.
    private static Building UpgradeToMax(BuildingType type)
    {
        var building = new Building(type, Spot);
        while (!building.IsMaxLevel)
        {
            building.Upgrade();
        }
        return building;
    }
}