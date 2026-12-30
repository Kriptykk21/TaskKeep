namespace TaskKeep.Core.Quests;

/// <summary>
/// A choice of days of the week, for habits like "gym on Monday, Wednesday and Friday".
/// It is saved as one number: every day has its own bit, so all seven days together are 127.
/// </summary>
[Flags]
public enum WeekDays
{
    None = 0,
    Monday = 1,
    Tuesday = 2,
    Wednesday = 4,
    Thursday = 8,
    Friday = 16,
    Saturday = 32,
    Sunday = 64,

    Workdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    Weekend = Saturday | Sunday,
    All = Workdays | Weekend
}

public static class WeekDaysExtensions
{
    // Monday first, the way the days are shown.
    public static IReadOnlyList<WeekDays> InOrder { get; } = new[]
    {
        WeekDays.Monday, WeekDays.Tuesday, WeekDays.Wednesday, WeekDays.Thursday,
        WeekDays.Friday, WeekDays.Saturday, WeekDays.Sunday
    };

    // .NET counts from Sunday = 0, we count from Monday = 0. That's what the + 6 is for.
    public static WeekDays ToWeekDay(this DateTime date) => InOrder[((int)date.DayOfWeek + 6) % 7];

    public static bool Includes(this WeekDays days, DateTime date) => (days & date.ToWeekDay()) != 0;
}
