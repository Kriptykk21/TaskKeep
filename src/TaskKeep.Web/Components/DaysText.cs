using TaskKeep.Core.Quests;

namespace TaskKeep.Web.Components;

/// <summary>Puts the chosen days of a habit into words.</summary>
public static class DaysText
{
    // "Mon", "Tue", …
    public static string Short(WeekDays day) => day.ToString()[..3];

    // "Every day", "On workdays", "At weekends", "Every Monday" or "Mon, Wed, Fri".
    public static string For(WeekDays days)
    {
        var chosen = WeekDaysExtensions.InOrder.Where(d => days.HasFlag(d)).ToList();

        return days switch
        {
            WeekDays.All => "Every day",
            WeekDays.Workdays => "On workdays",
            WeekDays.Weekend => "At weekends",
            _ when chosen.Count == 1 => $"Every {chosen[0]}",
            _ => string.Join(", ", chosen.Select(Short))
        };
    }

    // "tomorrow" or "on Monday"
    public static string When(DateTime day, DateTime today) =>
        day.Date == today.Date.AddDays(1) ? "tomorrow" : $"on {day.ToWeekDay()}";
}
