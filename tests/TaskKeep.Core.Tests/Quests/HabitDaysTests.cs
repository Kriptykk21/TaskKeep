using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Quests;

public class HabitDaysTests
{
    private const WeekDays GymDays = WeekDays.Monday | WeekDays.Wednesday | WeekDays.Friday;

    // 28 December 2026 is a Monday.
    private static readonly DateTime Monday = new(2026, 12, 28);

    [Fact]
    public void ToWeekDay_KnowsTheCalendar()
    {
        Assert.Equal(WeekDays.Monday, Monday.ToWeekDay());
        Assert.Equal(WeekDays.Saturday, Monday.AddDays(5).ToWeekDay());
        Assert.Equal(WeekDays.Sunday, Monday.AddDays(6).ToWeekDay());
        Assert.Equal(127, (int)WeekDays.All);
    }

    [Fact]
    public void RestDays_DontBreakTheStreak()
    {
        var gym = new Habit("Gym", QuestSize.Medium, GymDays);

        gym.MarkDone(Monday, 25);
        Assert.Equal(1, gym.CurrentStreak(Monday.AddDays(1)));   // Tuesday: rest

        gym.MarkDone(Monday.AddDays(2), 25);                     // Wednesday
        gym.MarkDone(Monday.AddDays(4), 25);                     // Friday
        Assert.Equal(3, gym.CurrentStreak(Monday.AddDays(6)));   // Sunday: rest

        gym.MarkDone(Monday.AddDays(7), 25);                     // the next Monday
        Assert.Equal(4, gym.CurrentStreak(Monday.AddDays(7)));
    }

    [Fact]
    public void MissingAPlannedDay_BreaksTheStreak()
    {
        var gym = new Habit("Gym", QuestSize.Medium, GymDays);
        gym.MarkDone(Monday, 25);

        // On Wednesday itself there is still time. On Thursday it's too late.
        Assert.Equal(1, gym.CurrentStreak(Monday.AddDays(2)));
        Assert.Equal(0, gym.CurrentStreak(Monday.AddDays(3)));

        gym.MarkDone(Monday.AddDays(4), 25);
        Assert.Equal(1, gym.Streak);
    }

    [Fact]
    public void OnceAWeek_Works()
    {
        var call = new Habit("Call grandma", QuestSize.Small, WeekDays.Sunday);
        var sunday = Monday.AddDays(6);

        for (int week = 0; week < 4; week++) call.MarkDone(sunday.AddDays(week * 7), 10);

        Assert.Equal(4, call.CurrentStreak(sunday.AddDays(21)));
        Assert.Equal(4, call.CurrentStreak(sunday.AddDays(28)));   // the next Sunday, not done yet
        Assert.Equal(0, call.CurrentStreak(sunday.AddDays(29)));
        Assert.Equal(sunday, call.PlannedDayAfter(Monday));
    }

    [Fact]
    public void Habit_NeedsAtLeastOneDay()
    {
        Assert.Throws<ArgumentException>(() => new Habit("Nothing", QuestSize.Small, WeekDays.None));
    }

    [Fact]
    public void Town_GivesNoGoldOnARestDay_AndTheAdvisorStaysQuiet()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(Monday.AddHours(9), TimeSpan.Zero));
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King), clock);
        town.Build(BuildingType.Tavern, town.FindFreePositionNearCenter()!.Value);
        var gym = town.AddHabit("Gym", QuestSize.Medium, GymDays);
        town.CompleteHabit(gym.Id);
        int gold = town.Gold;

        clock.Advance(TimeSpan.FromDays(1));   // Tuesday

        Assert.False(town.IsHabitPlannedToday(gym.Id));
        Assert.Throws<InvalidOperationException>(() => town.CompleteHabit(gym.Id));
        Assert.Equal(gold, town.Gold);
        Assert.DoesNotContain(Advisor.Report(town), n => n.Topic == AdvisorTopic.StreakAtRisk);

        clock.Advance(TimeSpan.FromDays(1));   // Wednesday
        Assert.Contains(Advisor.Report(town), n => n.Topic == AdvisorTopic.StreakAtRisk);
    }

    [Theory]
    [InlineData((int)GymDays, GymDays)]
    [InlineData(0, WeekDays.All)]      // broken saves
    [InlineData(128, WeekDays.All)]
    public void Save_KeepsTheDays(int saved, WeekDays expected)
    {
        var data = new Habit("Gym", QuestSize.Medium).ToSnapshot() with { Days = saved };

        Assert.Equal(expected, Habit.FromSnapshot(data).Days);
        Assert.Equal((int)expected, Habit.FromSnapshot(data).ToSnapshot().Days);
    }
}
