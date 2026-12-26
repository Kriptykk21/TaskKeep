using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Quests;

public class HabitTests
{
    private static readonly GridPosition TavernSpot = new(3, 3);

    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    // A town that already has a level-1 Tavern (100 gold earned, 50 spent → 50 left).
    private static Town CreateTownWithTavern(FakeTimeProvider clock)
    {
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King), clock);
        var job = town.AddQuest("Big job", QuestSize.Big);
        town.CompleteQuest(job.Id);
        town.Build(BuildingType.Tavern, TavernSpot);
        return town;
    }

    // ---------- Unlocking ----------

    [Fact]
    public void WithoutTavern_NoHabitsAllowed()
    {
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King));

        Assert.Equal(0, town.HabitSlots);
        Assert.False(town.CanAddHabit);
        Assert.Throws<InvalidOperationException>(() => town.AddHabit("Drink water", QuestSize.Small));
    }

    [Fact]
    public void Tavern_GivesOneSlotPerLevel()
    {
        var town = CreateTownWithTavern(CreateClock());

        town.AddHabit("Drink water", QuestSize.Small);

        Assert.Equal(1, town.HabitSlots);
        Assert.False(town.CanAddHabit);
        Assert.Throws<InvalidOperationException>(() => town.AddHabit("Stretch", QuestSize.Small));
    }

    [Fact]
    public void RemoveHabit_FreesTheSlot()
    {
        var town = CreateTownWithTavern(CreateClock());
        var habit = town.AddHabit("Drink water", QuestSize.Small);

        town.RemoveHabit(habit.Id);

        Assert.Empty(town.Habits);
        Assert.True(town.CanAddHabit);
    }

    // ---------- Doing them ----------

    [Fact]
    public void CompleteHabit_GivesGold_OncePerDay()
    {
        var town = CreateTownWithTavern(CreateClock());
        var habit = town.AddHabit("Drink water", QuestSize.Small);

        int gold = town.CompleteHabit(habit.Id);

        Assert.Equal(10, gold);
        Assert.Equal(60, town.Gold);
        Assert.True(town.IsHabitDoneToday(habit.Id));
        Assert.Throws<InvalidOperationException>(() => town.CompleteHabit(habit.Id));
    }

    [Fact]
    public void CompleteHabit_CanBeDoneAgainTomorrow()
    {
        var clock = CreateClock();
        var town = CreateTownWithTavern(clock);
        var habit = town.AddHabit("Drink water", QuestSize.Small);
        town.CompleteHabit(habit.Id);

        clock.Advance(TimeSpan.FromDays(1));

        Assert.False(town.IsHabitDoneToday(habit.Id));
        Assert.Equal(10, town.CompleteHabit(habit.Id));
    }

    [Fact]
    public void Habits_ShareTheDailyLimit_WithQuests()
    {
        // The Big quest in CreateTownWithTavern already used today's only Big reward.
        var town = CreateTownWithTavern(CreateClock());
        var habit = town.AddHabit("Morning run", QuestSize.Big);

        Assert.Equal(0, town.CompleteHabit(habit.Id));
        Assert.Equal(0, town.RemainingRewardsToday(QuestSize.Big));
    }

    [Fact]
    public void HabitReward_CountsTowardsTheDailyLimit()
    {
        var town = CreateTownWithTavern(CreateClock());
        var habit = town.AddHabit("Drink water", QuestSize.Small);

        town.CompleteHabit(habit.Id);

        Assert.Equal(1, town.RewardedToday(QuestSize.Small));
    }

    [Theory]
    [InlineData(QuestSize.Small)]
    [InlineData(QuestSize.Medium)]
    [InlineData(QuestSize.Big)]
    public void HabitReward_IsTheSameAsAQuestOfTheSameSize(QuestSize size)
    {
        Assert.Equal(new Quest("Quest", size).GoldReward, new Habit("Habit", size).GoldReward);
    }

    // ---------- Streaks ----------

    [Fact]
    public void Streak_GrowsOnDaysInARow()
    {
        var clock = CreateClock();
        var town = CreateTownWithTavern(clock);
        var habit = town.AddHabit("Drink water", QuestSize.Small);

        for (int day = 0; day < 3; day++)
        {
            town.CompleteHabit(habit.Id);
            clock.Advance(TimeSpan.FromDays(1));
        }

        Assert.Equal(3, town.HabitStreak(habit.Id));   // not done yet today, but yesterday counts
        Assert.Equal(3, habit.BestStreak);
    }

    [Fact]
    public void Streak_BreaksAfterAMissedDay_ButBestStreakStays()
    {
        var clock = CreateClock();
        var town = CreateTownWithTavern(clock);
        var habit = town.AddHabit("Drink water", QuestSize.Small);
        town.CompleteHabit(habit.Id);
        clock.Advance(TimeSpan.FromDays(1));
        town.CompleteHabit(habit.Id);                  // streak 2

        clock.Advance(TimeSpan.FromDays(2));          // a day missed

        Assert.Equal(0, town.HabitStreak(habit.Id));
        town.CompleteHabit(habit.Id);
        Assert.Equal(1, town.HabitStreak(habit.Id));
        Assert.Equal(2, habit.BestStreak);
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsHabitsAndStreaks()
    {
        var clock = CreateClock();
        var town = CreateTownWithTavern(clock);
        var habit = town.AddHabit("Drink water", QuestSize.Small);
        town.CompleteHabit(habit.Id);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);
        var loadedHabit = loaded.Habits.Single();

        Assert.Equal(habit.Id, loadedHabit.Id);
        Assert.Equal("Drink water", loadedHabit.Title);
        Assert.True(loaded.IsHabitDoneToday(habit.Id));
        Assert.Equal(1, loaded.HabitStreak(habit.Id));
        Assert.Equal(1, loaded.RewardedToday(QuestSize.Small));
    }

    [Fact]
    public void OldSave_HasNoHabits()
    {
        var town = CreateTownWithTavern(CreateClock());
        var oldSave = town.ToSnapshot() with { Version = 6, Habits = null };

        var loaded = Town.FromSnapshot(oldSave);

        Assert.Empty(loaded.Habits);
    }
}