using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class DailyLimitTests
{
    // A fake clock that starts on 22 December 2026 at 10:00.
    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    [Theory]
    [InlineData(QuestSize.Small, 5)]
    [InlineData(QuestSize.Medium, 2)]
    [InlineData(QuestSize.Big, 1)]
    public void DailyLimits_AreCorrect(QuestSize size, int expected)
    {
        Assert.Equal(expected, DailyLimits.For(size));
    }

    [Fact]
    public void CompleteQuest_WithinLimit_GivesGold()
    {
        var town = CreateTown(CreateClock());
        var quest = town.AddQuest("Big task", QuestSize.Big);

        int earned = town.CompleteQuest(quest.Id);

        Assert.Equal(50, earned);
        Assert.Equal(100, town.Gold);
    }

    [Fact]
    public void CompleteQuest_OverLimit_CompletesButGivesNoGold()
    {
        var town = CreateTown(CreateClock());
        var first = town.AddQuest("First big task", QuestSize.Big);
        var second = town.AddQuest("Second big task", QuestSize.Big);

        town.CompleteQuest(first.Id);
        int earned = town.CompleteQuest(second.Id);

        Assert.Equal(0, earned);
        Assert.True(second.IsCompleted);
        Assert.Equal(0, second.GoldEarned);
        Assert.Equal(100, town.Gold);
    }

    [Fact]
    public void CompleteQuest_NextDay_GivesGoldAgain()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var today = town.AddQuest("Today's big task", QuestSize.Big);
        var tomorrow = town.AddQuest("Tomorrow's big task", QuestSize.Big);

        town.CompleteQuest(today.Id);
        clock.Advance(TimeSpan.FromDays(1));
        int earned = town.CompleteQuest(tomorrow.Id);

        Assert.Equal(50, earned);
        Assert.Equal(150, town.Gold);
    }

    [Fact]
    public void RemainingRewardsToday_CountsDown()
    {
        var town = CreateTown(CreateClock());

        for (int i = 0; i < 2; i++)
        {
            var quest = town.AddQuest($"Small task {i}", QuestSize.Small);
            town.CompleteQuest(quest.Id);
        }

        Assert.Equal(3, town.RemainingRewardsToday(QuestSize.Small));
    }

    [Fact]
    public void RemainingRewardsToday_IsNeverBelowZero()
    {
        var town = CreateTown(CreateClock());

        for (int i = 0; i < 3; i++)
        {
            var quest = town.AddQuest($"Big task {i}", QuestSize.Big);
            town.CompleteQuest(quest.Id);
        }

        Assert.Equal(0, town.RemainingRewardsToday(QuestSize.Big));
    }
}