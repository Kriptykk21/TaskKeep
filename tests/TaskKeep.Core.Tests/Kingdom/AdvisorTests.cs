using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class AdvisorTests
{
    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    private static void BuildSomething(Town town, BuildingType type) =>
        town.Build(type, town.FindFreePositionNearCenter()!.Value);

    // ---------- Once a day ----------

    [Fact]
    public void NewTown_NeedsAGreeting()
    {
        var town = CreateTown(CreateClock());

        Assert.True(town.NeedsGreeting);
    }

    [Fact]
    public void AfterGreeting_NotAgainTheSameDay_ButTheNextDay()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);

        town.MarkGreeted();
        Assert.False(town.NeedsGreeting);

        clock.Advance(TimeSpan.FromHours(10));   // still the same day (19:00)
        Assert.False(town.NeedsGreeting);

        clock.Advance(TimeSpan.FromHours(6));    // the next morning
        Assert.True(town.NeedsGreeting);
    }

    [Fact]
    public void SaveAndLoad_RemembersTheGreeting()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        town.MarkGreeted();

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.False(loaded.NeedsGreeting);
    }

    // ---------- The report ----------

    [Fact]
    public void NewTown_IsToldToBuild()
    {
        var town = CreateTown(CreateClock());

        var note = Assert.Single(Advisor.Report(town));
        Assert.Equal(AdvisorTopic.NoBuildings, note.Topic);
    }

    [Fact]
    public void DeadlineToday_ComesFirst()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        town.AddQuest("Send the report", QuestSize.Medium, dueAt: town.Now.Date.AddHours(18));

        var first = Advisor.Report(town)[0];

        Assert.Equal(AdvisorTopic.DeadlineToday, first.Topic);
        Assert.Equal("Send the report", first.Name);
    }

    [Fact]
    public void ReadyHarvest_IsReported_WithItsGold()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSomething(town, BuildingType.Farm);
        clock.Advance(TimeSpan.FromDays(1));   // a new farm's first harvest comes the next day

        var note = Assert.Single(Advisor.Report(town), n => n.Topic == AdvisorTopic.HarvestReady);

        Assert.Equal(1, note.Count);
        Assert.Equal(town.HarvestAmountOf(town.Buildings[0]), note.Number);
    }

    [Fact]
    public void HabitNotDoneYet_WarnsAboutTheStreak()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSomething(town, BuildingType.Tavern);   // the Tavern unlocks habits
        var habit = town.AddHabit("Drink water", QuestSize.Small);
        town.CompleteHabit(habit.Id);
        clock.Advance(TimeSpan.FromDays(1));

        var note = Assert.Single(Advisor.Report(town), n => n.Topic == AdvisorTopic.StreakAtRisk);

        Assert.Equal("Drink water", note.Name);
        Assert.Equal(1, note.Number);
    }

    [Fact]
    public void EmptyBoard_IsReported_OnceThereAreBuildings()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSomething(town, BuildingType.Tavern);

        Assert.Contains(Advisor.Report(town), n => n.Topic == AdvisorTopic.EmptyBoard);
    }

    [Fact]
    public void Report_IsNeverLongerThanTheLimit()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);

        for (int i = 0; i < 6; i++)
        {
            town.AddQuest($"Urgent {i}", QuestSize.Small, dueAt: town.Now.Date.AddHours(20));
        }

        Assert.True(Advisor.Report(town).Count <= Advisor.MaxNotes);
    }
}