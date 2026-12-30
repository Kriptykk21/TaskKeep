using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Quests;

/// <summary>
/// A quest that comes back, like "Drink 2 litres of water" every day or "Gym" on Mondays and Thursdays.
/// It can be done once per day and keeps a streak. Days that aren't planned are rest days: they never
/// break the streak. Habits need a Tavern: its level says how many you can keep.
/// </summary>
public class Habit
{
    public Guid Id { get; private init; } = Guid.NewGuid();

    public string Title { get; }
    public QuestSize Size { get; }
    public DateTime CreatedAt { get; private init; } = DateTime.Now;

    // The last day it was done, and the gold it gave that day (0 when the daily limit was reached).
    public DateTime? LastDone { get; private set; }
    public int LastGold { get; private set; }

    // The days it is planned for. Normally all of them.
    public WeekDays Days { get; }
    public bool IsEveryDay => Days == WeekDays.All;
    public bool IsPlannedOn(DateTime day) => Days.Includes(day);

    // How many times in a row, without missing a planned day, counted up to LastDone. Use CurrentStreak(today) to show it.
    public int Streak { get; private set; }
    public int BestStreak { get; private set; }

    // Same rewards as normal quests of the same size.
    public int GoldReward => Size switch
    {
        QuestSize.Small => 10,
        QuestSize.Medium => 25,
        QuestSize.Big => 50,
        _ => 0
    };

    public Habit(string title, QuestSize size, WeekDays days = WeekDays.All)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A habit needs a title.", nameof(title));
        }

        if ((days & WeekDays.All) == WeekDays.None)
        {
            throw new ArgumentException("Choose at least one day.", nameof(days));
        }

        Title = title.Trim();
        Size = size;
        Days = days & WeekDays.All;
    }

    public bool IsDoneOn(DateTime day) => LastDone?.Date == day.Date;

    // The streak as it stands today: it is broken (0) if the last planned day was missed.
    public int CurrentStreak(DateTime today) =>
        LastDone is DateTime last && last.Date >= PlannedDayBefore(today) ? Streak : 0;

    // The last planned day before this one. For a daily habit that's simply yesterday.
    private DateTime PlannedDayBefore(DateTime day)
    {
        do
        {
            day = day.Date.AddDays(-1);
        }
        while (!IsPlannedOn(day));   // ends after 7 steps at most: there is always at least one day

        return day;
    }

    // The next planned day after this one, to show when it comes back.
    public DateTime PlannedDayAfter(DateTime day)
    {
        do
        {
            day = day.Date.AddDays(1);
        }
        while (!IsPlannedOn(day));

        return day;
    }

    // Marks today as done. Paying the gold and checking the daily limit is the Town's job.
    public void MarkDone(DateTime day, int goldEarned)
    {
        day = day.Date;

        if (IsDoneOn(day))
        {
            throw new InvalidOperationException("This habit is already done today.");
        }

        if (!IsPlannedOn(day))
        {
            throw new InvalidOperationException("Today is a rest day for this habit.");
        }

        // Done on the last planned day too → the streak grows. Otherwise a new streak starts.
        Streak = CurrentStreak(day) + 1;
        BestStreak = Math.Max(BestStreak, Streak);
        LastDone = day;
        LastGold = goldEarned;
    }

    // Copy this habit into save data.
    public HabitSnapshot ToSnapshot() =>
        new(Id, Title, Size, CreatedAt, LastDone, LastGold, Streak, BestStreak, (int)Days);

    // Rebuild a habit from save data.
    public static Habit FromSnapshot(HabitSnapshot data) =>
        new(data.Title, data.Size, ValidDays(data.Days))
        {
            Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
            CreatedAt = data.CreatedAt,
            LastDone = data.LastDone?.Date,
            LastGold = Math.Max(0, data.LastGold),
            Streak = Math.Max(0, data.Streak),
            BestStreak = Math.Max(0, data.BestStreak)
        };

    // A broken save could hold no day at all: then it's every day.
    private static WeekDays ValidDays(int saved)
    {
        var days = (WeekDays)saved & WeekDays.All;
        return days == WeekDays.None ? WeekDays.All : days;
    }
}
