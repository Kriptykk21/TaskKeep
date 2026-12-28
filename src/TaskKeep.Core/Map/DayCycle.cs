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
    public static DayPhase PhaseAt(DateTime time) => time.Hour switch
    {
        < 5 => DayPhase.Night,
        < 8 => DayPhase.Dawn,
        < 18 => DayPhase.Day,
        < 21 => DayPhase.Dusk,
        _ => DayPhase.Night
    };
}