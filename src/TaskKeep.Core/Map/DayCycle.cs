namespace TaskKeep.Core.Map;

/// <summary>The part of the day. It decides the light over the town and how many villagers are out.</summary>
public enum DayPhase
{
    Dawn,   // 5:00 – 7:59
    Day,    // 8:00 – 17:59
    Dusk,   // 18:00 – 20:59
    Night   // 21:00 – 4:59
}

/// <summary>Turns the real clock into a part of the day.</summary>
public static class DayCycle
{
    /// <summary>People swim in the ponds on summer days: June, July and August, from 8:00 to 18:00.</summary>
    public static bool IsSwimmingTime(DateTime time) =>
        time.Month is >= 6 and <= 8 && PhaseAt(time) == DayPhase.Day;

    public static DayPhase PhaseAt(DateTime time) => time.Hour switch
    {
        < 5 => DayPhase.Night,
        < 8 => DayPhase.Dawn,
        < 18 => DayPhase.Day,
        < 21 => DayPhase.Dusk,
        _ => DayPhase.Night
    };
}