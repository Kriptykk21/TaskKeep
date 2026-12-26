using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Quests;

public class QuestTimerTests
{
    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    [Fact]
    public void QuestWithoutTimer_NeverFails()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quest = town.AddQuest("Read", QuestSize.Small);

        clock.Advance(TimeSpan.FromDays(30));

        Assert.False(quest.HasTimer);
        Assert.Empty(town.CheckDeadlines());
        Assert.True(quest.IsActive);
    }

    [Fact]
    public void AddQuest_WithATimeLimit_KeepsIt()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var due = town.Now.AddMinutes(30);

        var quest = town.AddQuest("Clean the kitchen", QuestSize.Medium, dueAt: due);

        Assert.True(quest.HasTimer);
        Assert.Equal(due, quest.DueAt);
    }

    [Fact]
    public void AddQuest_WithATimeLimitInThePast_Throws()
    {
        var town = CreateTown(CreateClock());

        Assert.Throws<ArgumentException>(() =>
            town.AddQuest("Too late", QuestSize.Small, dueAt: town.Now.AddMinutes(-1)));
    }

    [Fact]
    public void FinishingInTime_GivesTheNormalGold()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quest = town.AddQuest("Clean the kitchen", QuestSize.Medium, dueAt: town.Now.AddMinutes(30));

        clock.Advance(TimeSpan.FromMinutes(20));

        Assert.Equal(25, town.CompleteQuest(quest.Id));
        Assert.True(quest.IsCompleted);
    }

    [Fact]
    public void CompletingTooLate_FailsTheQuest_AndGivesNoGold()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quest = town.AddQuest("Clean the kitchen", QuestSize.Medium, dueAt: town.Now.AddMinutes(30));

        clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Throws<InvalidOperationException>(() => town.CompleteQuest(quest.Id));
        Assert.True(quest.IsFailed);
        Assert.Equal(50, town.Gold);
    }

    [Fact]
    public void CheckDeadlines_FailsOnlyOverdueQuests()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quick = town.AddQuest("Quick one", QuestSize.Small, dueAt: town.Now.AddMinutes(15));
        var slow = town.AddQuest("Slow one", QuestSize.Small, dueAt: town.Now.AddHours(2));
        var done = town.AddQuest("Done in time", QuestSize.Small, dueAt: town.Now.AddMinutes(10));
        town.CompleteQuest(done.Id);

        clock.Advance(TimeSpan.FromMinutes(20));
        var failed = town.CheckDeadlines();

        Assert.Same(quick, Assert.Single(failed));
        Assert.True(slow.IsActive);
        Assert.True(done.IsCompleted);
    }

    [Fact]
    public void FailedQuests_LeaveTheBoard()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quest = town.AddQuest("Quick one", QuestSize.Small, dueAt: town.Now.AddMinutes(15));

        clock.Advance(TimeSpan.FromMinutes(16));
        town.CheckDeadlines();

        Assert.DoesNotContain(quest, town.ActiveQuests);
        Assert.DoesNotContain(quest, town.CompletedQuests);
        Assert.Contains(quest, town.FailedQuests);
    }

    [Fact]
    public void FailedQuest_CannotBeCompleted()
    {
        var quest = new Quest("Quick one", QuestSize.Small, dueAt: new DateTime(2026, 12, 23, 9, 15, 0));
        quest.Fail(new DateTime(2026, 12, 23, 9, 15, 0));

        Assert.Throws<InvalidOperationException>(() => quest.Complete());
    }

    [Fact]
    public void FailedQuests_DontCountForAchievements()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        town.AddQuest("Quick one", QuestSize.Small, dueAt: town.Now.AddMinutes(15));

        clock.Advance(TimeSpan.FromMinutes(16));
        town.CheckDeadlines();

        Assert.False(town.IsAchieved(Achievement.FirstSteps));
    }

    [Fact]
    public void SaveAndLoad_KeepsTimersAndFailures()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var running = town.AddQuest("Running", QuestSize.Small, dueAt: town.Now.AddHours(3));
        var failing = town.AddQuest("Failing", QuestSize.Small, dueAt: town.Now.AddMinutes(5));
        clock.Advance(TimeSpan.FromMinutes(6));
        town.CheckDeadlines();

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.Equal(running.DueAt, loaded.ActiveQuests.Single().DueAt);
        Assert.Equal(failing.Id, loaded.FailedQuests.Single().Id);
    }

    [Fact]
    public void OldSave_QuestsHaveNoTimer()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        town.AddQuest("Read", QuestSize.Small);
        var snapshot = town.ToSnapshot();
        var oldQuests = snapshot.Quests.Select(q => q with { DueAt = null, IsFailed = false, FailedAt = null }).ToList();

        var loaded = Town.FromSnapshot(snapshot with { Version = 10, Quests = oldQuests }, clock);

        Assert.False(loaded.ActiveQuests.Single().HasTimer);
    }
}