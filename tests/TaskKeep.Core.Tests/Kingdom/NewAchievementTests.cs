using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

// The achievements that came with houses, roads, ponds and more land.
public class NewAchievementTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));

    private static Town CreateRichTown() =>
        Town.FromSnapshot(
            new Town("Emberhold", new Ruler("Misi", RulerTitle.King), Clock).ToSnapshot() with { Gold = 100_000 },
            Clock);

    private static GridPosition FreeTile(Town town) => town.FindFreePositionNearCenter()!.Value;

    [Fact]
    public void EveryAchievement_HasAGoalATitleAndATier()
    {
        foreach (var achievement in Enum.GetValues<Achievement>())
        {
            Assert.True(Achievements.Goal(achievement) is > 0 and <= 100);
            Assert.True(Achievements.Tier(achievement) is >= 1 and <= 5);
            Assert.StartsWith("the ", Achievements.Title(achievement));
        }

        // No title twice.
        var titles = Enum.GetValues<Achievement>().Select(Achievements.Title).ToList();
        Assert.Equal(titles.Count, titles.Distinct().Count());
    }

    [Fact]
    public void HousesRoadsAndPonds_Count()
    {
        var town = CreateRichTown();

        for (int i = 0; i < 5; i++) town.Build(BuildingType.House, FreeTile(town));
        for (int i = 0; i < 6; i++) town.BuildPond(FreeTile(town));
        for (int i = 0; i < 19; i++) town.BuildRoad(FreeTile(town));

        Assert.True(town.IsAchieved(Achievement.Neighbourly));
        Assert.True(town.IsAchieved(Achievement.Lakekeeper));
        Assert.Equal(19, town.ProgressOf(Achievement.Pathfinder));

        town.BuildRoad(FreeTile(town));
        Assert.True(town.IsAchieved(Achievement.Pathfinder));
    }

    [Fact]
    public void MoreLand_CountsForExplorer_AndTheBiggestForGreat()
    {
        var town = CreateRichTown();
        var castle = town.Build(BuildingType.Castle, FreeTile(town));
        while (town.CanUpgrade(castle.Id)) town.UpgradeBuilding(castle.Id);

        town.ExtendLand();
        Assert.True(town.IsAchieved(Achievement.Explorer));
        Assert.False(town.IsAchieved(Achievement.Great));

        town.ExtendLand();
        town.ExtendLand();
        Assert.True(town.IsAchieved(Achievement.Great));
    }

    [Fact]
    public void Roadmaster_NeedsRoadLevel4()
    {
        var town = CreateRichTown();
        var buildings = new[] { BuildingType.Farm, BuildingType.Tavern, BuildingType.Market }
            .Select(type => town.Build(type, FreeTile(town))).ToList();

        foreach (var building in buildings)
        {
            Assert.False(town.IsAchieved(Achievement.Roadmaster));
            while (building.Level < 4) town.UpgradeBuilding(building.Id);
        }

        Assert.True(town.IsAchieved(Achievement.Roadmaster));
    }

    [Fact]
    public void Punctual_CountsOnlyQuestsWithATimeLimit()
    {
        var town = CreateRichTown();

        for (int i = 0; i < 5; i++)
        {
            town.CompleteQuest(town.AddQuest("Free", QuestSize.Small).Id);
            Assert.Equal(i, town.ProgressOf(Achievement.Punctual));
            town.CompleteQuest(town.AddQuest("Timed", QuestSize.Small, dueAt: town.Now.AddHours(1)).Id);
        }

        Assert.True(town.IsAchieved(Achievement.Punctual));
    }

    [Fact]
    public void Honest_CountsQuestsWithAPhoto()
    {
        var town = CreateRichTown();

        town.CompleteQuest(town.AddQuest("Without", QuestSize.Small).Id);
        town.CompleteQuest(town.AddQuest("With", QuestSize.Small).Id, "data:image/jpeg;base64,abc");

        Assert.Equal(1, town.ProgressOf(Achievement.Honest));
    }

    [Fact]
    public void OldSave_DoesNotCelebrateTheNewOnesAllAtOnce_ButTheyCanBeClaimed()
    {
        var town = CreateRichTown();
        for (int i = 0; i < 5; i++) town.Build(BuildingType.House, FreeTile(town));
        var castle = town.Build(BuildingType.Castle, FreeTile(town));
        town.UpgradeBuilding(castle.Id);

        var loaded = Town.FromSnapshot(town.ToSnapshot() with { Version = 18 }, Clock);

        Assert.DoesNotContain(Achievement.Neighbourly, loaded.TakeNewAchievements());
        Assert.True(loaded.CanClaim(Achievement.Neighbourly));
    }
}
