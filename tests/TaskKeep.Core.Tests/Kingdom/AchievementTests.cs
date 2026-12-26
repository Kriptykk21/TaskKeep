using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class AchievementTests
{
    private static readonly GridPosition CastleSpot = new(4, 4);

    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    // Helper: every quest that pays today (1 Big, 2 Medium, 5 Small = 150 gold, 8 quests), then tomorrow.
    private static void EarnADay(Town town, FakeTimeProvider clock)
    {
        foreach (var (size, count) in new[] { (QuestSize.Big, 1), (QuestSize.Medium, 2), (QuestSize.Small, 5) })
        {
            for (int i = 0; i < count; i++)
            {
                var quest = town.AddQuest("Job", size);
                town.CompleteQuest(quest.Id);
            }
        }

        clock.Advance(TimeSpan.FromDays(1));
    }

    private static void BuildCastle(Town town, FakeTimeProvider clock)
    {
        while (town.Gold < Building.BaseCostFor(BuildingType.Castle))
        {
            EarnADay(town, clock);
        }

        town.Build(BuildingType.Castle, CastleSpot);
    }

    // ---------- Progress ----------

    [Fact]
    public void NewTown_HasNothingAchieved()
    {
        var town = CreateTown(CreateClock());

        Assert.All(Enum.GetValues<Achievement>(), a => Assert.False(town.IsAchieved(a)));
    }

    [Fact]
    public void FirstQuest_AchievesFirstSteps()
    {
        var town = CreateTown(CreateClock());
        var quest = town.AddQuest("Read", QuestSize.Small);

        town.CompleteQuest(quest.Id);

        Assert.True(town.IsAchieved(Achievement.FirstSteps));
        Assert.Equal(1, town.ProgressOf(Achievement.Diligent));
    }

    [Fact]
    public void Progress_IsCappedAtTheGoal()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);

        EarnADay(town, clock);   // 8 quests

        Assert.Equal(1, town.ProgressOf(Achievement.FirstSteps));
        Assert.Equal(8, town.ProgressOf(Achievement.Diligent));
    }

    [Fact]
    public void ClearingObstacles_CountsForWoodcutter()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        EarnADay(town, clock);

        foreach (var obstacle in town.Obstacles.Take(5).ToList())
        {
            town.ClearObstacle(obstacle.Id);
        }

        Assert.Equal(5, town.ObstaclesCleared);
        Assert.True(town.IsAchieved(Achievement.Woodcutter));
    }

    [Fact]
    public void TamerOfTheWild_NeedsEveryObstacleCleared()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);

        while (town.Obstacles.Count > 0)
        {
            EarnADay(town, clock);
            foreach (var obstacle in town.Obstacles.ToList().Where(o => town.CanClear(o.Id)))
            {
                town.ClearObstacle(obstacle.Id);
            }
        }

        Assert.True(town.IsAchieved(Achievement.TamerOfTheWild));
    }

    // ---------- Claiming ----------

    [Fact]
    public void Claim_WithoutCastle_Throws()
    {
        var town = CreateTown(CreateClock());
        var quest = town.AddQuest("Read", QuestSize.Small);
        town.CompleteQuest(quest.Id);

        Assert.False(town.CanClaim(Achievement.FirstSteps));
        Assert.Throws<InvalidOperationException>(() => town.Claim(Achievement.FirstSteps));
    }

    [Fact]
    public void Claim_GivesGold_Once()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);
        int goldBefore = town.Gold;

        int reward = town.Claim(Achievement.FirstSteps);

        Assert.Equal(15, reward);
        Assert.Equal(goldBefore + 15, town.Gold);
        Assert.True(town.IsClaimed(Achievement.FirstSteps));
        Assert.Throws<InvalidOperationException>(() => town.Claim(Achievement.FirstSteps));
    }

    [Fact]
    public void Claim_NotYetAchieved_Throws()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);

        Assert.Throws<InvalidOperationException>(() => town.Claim(Achievement.Legendary));
    }

    [Fact]
    public void Claim_NeedsTheCastleLevelOfTheTier()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);
        while (!town.IsAchieved(Achievement.Diligent))   // tier 2
        {
            EarnADay(town, clock);
        }

        Assert.Equal(1, town.CastleLevel);
        Assert.False(town.CanClaim(Achievement.Diligent));
        Assert.Throws<InvalidOperationException>(() => town.Claim(Achievement.Diligent));
    }

    // ---------- Titles ----------

    [Fact]
    public void ChooseTitle_ChangesTheFullTitle()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);
        town.Claim(Achievement.FirstSteps);

        town.ChooseTitle(Achievement.FirstSteps);

        Assert.Equal("King Misi the Beginner of Emberhold", town.FullTitle);
    }

    [Fact]
    public void ChooseTitle_Null_RemovesIt()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);
        town.Claim(Achievement.FirstSteps);
        town.ChooseTitle(Achievement.FirstSteps);

        town.ChooseTitle(null);

        Assert.Equal("King Misi of Emberhold", town.FullTitle);
    }

    [Fact]
    public void ChooseTitle_NotClaimed_Throws()
    {
        var town = CreateTown(CreateClock());

        Assert.Throws<InvalidOperationException>(() => town.ChooseTitle(Achievement.Brave));
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsCountsClaimsAndTitle()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildCastle(town, clock);
        EarnADay(town, clock);                              // gold for clearing
        town.ClearObstacle(town.Obstacles.First().Id);
        town.Claim(Achievement.FirstSteps);
        town.ChooseTitle(Achievement.FirstSteps);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.Equal(1, loaded.ObstaclesCleared);
        Assert.True(loaded.IsClaimed(Achievement.FirstSteps));
        Assert.Equal(town.FullTitle, loaded.FullTitle);
    }

    [Fact]
    public void Load_IgnoresATitleThatWasNeverClaimed()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var broken = town.ToSnapshot() with { ChosenTitle = Achievement.Legendary };

        var loaded = Town.FromSnapshot(broken, clock);

        Assert.Null(loaded.ChosenTitle);
    }

    [Fact]
    public void OldSave_StartsWithNoClaims()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var oldSave = town.ToSnapshot() with { Version = 8, Claimed = null, ChosenTitle = null };

        var loaded = Town.FromSnapshot(oldSave, clock);

        Assert.Empty(loaded.Claimed);
        Assert.Equal(0, loaded.HarvestsCollected);
    }
}