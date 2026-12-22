using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class TownTests
{
    private static Town CreateTown() => new("Emberhold", new Ruler("Misi", RulerTitle.King));

    [Fact]
    public void NewTown_StartsWith50Gold()
    {
        var town = CreateTown();

        Assert.Equal(50, town.Gold);
    }

    [Fact]
    public void NewTown_HasEveryBuildingAtLevelZero()
    {
        var town = CreateTown();

        Assert.Equal(Enum.GetValues<BuildingType>().Length, town.Buildings.Count);
        Assert.All(town.Buildings, b => Assert.Equal(0, b.Level));
    }

    [Fact]
    public void FullTitle_CombinesRulerAndTownName()
    {
        var town = CreateTown();

        Assert.Equal("King Misi of Emberhold", town.FullTitle);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NewTown_WithEmptyName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new Town(name, new Ruler("Misi", RulerTitle.King)));
    }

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
        var town = CreateTown();

        Assert.Throws<ArgumentException>(() => town.CompleteQuest(Guid.NewGuid()));
    }

    [Fact]
    public void UpgradeBuilding_SpendsGoldAndRaisesLevel()
    {
        var town = CreateTown();

        town.UpgradeBuilding(BuildingType.Farm);

        Assert.Equal(20, town.Gold);
        Assert.Equal(1, town.GetBuilding(BuildingType.Farm).Level);
    }

    [Fact]
    public void CanUpgrade_WithoutEnoughGold_IsFalse()
    {
        var town = CreateTown();

        Assert.False(town.CanUpgrade(BuildingType.Castle));
    }

    [Fact]
    public void UpgradeBuilding_WithoutEnoughGold_Throws()
    {
        var town = CreateTown();

        Assert.Throws<InvalidOperationException>(() => town.UpgradeBuilding(BuildingType.Castle));
        Assert.Equal(50, town.Gold);
    }
}