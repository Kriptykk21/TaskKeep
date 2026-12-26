using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Quests;

/// <summary>
/// A quest that comes back every day, like "Drink 2 litres of water". It can be done once per day
/// and keeps a streak of days in a row. Habits need a Tavern: its level says how many you can keep.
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

    // Days in a row, counted up to LastDone. Use CurrentStreak(today) to show it.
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

    public Habit(string title, QuestSize size)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A habit needs a title.", nameof(title));
        }

        Title = title.Trim();
        Size = size;
    }

    public bool IsDoneOn(DateTime day) => LastDone?.Date == day.Date;

    // The streak as it stands today: it is broken (0) if yesterday was missed.
    public int CurrentStreak(DateTime today) =>
        LastDone is DateTime last && last.Date >= today.Date.AddDays(-1) ? Streak : 0;

    // Marks today as done. Paying the gold and checking the daily limit is the Town's job.
    public void MarkDone(DateTime day, int goldEarned)
    {
        day = day.Date;

        if (IsDoneOn(day))
        {
            throw new InvalidOperationException("This habit is already done today.");
        }

        // Done yesterday too → the streak grows. Otherwise a new streak starts.
        Streak = LastDone?.Date == day.AddDays(-1) ? Streak + 1 : 1;
        BestStreak = Math.Max(BestStreak, Streak);
        LastDone = day;
        LastGold = goldEarned;
    }

    // Copy this habit into save data.
    public HabitSnapshot ToSnapshot() =>
        new(Id, Title, Size, CreatedAt, LastDone, LastGold, Streak, BestStreak);

    // Rebuild a habit from save data.
    public static Habit FromSnapshot(HabitSnapshot data) =>
        new(data.Title, data.Size)
        {
            Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
            CreatedAt = data.CreatedAt,
            LastDone = data.LastDone?.Date,
            LastGold = Math.Max(0, data.LastGold),
            Streak = Math.Max(0, data.Streak),
            BestStreak = Math.Max(0, data.BestStreak)
        };
}