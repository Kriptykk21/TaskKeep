using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>The words of the royal advisor: greetings, report lines, button labels and sayings.</summary>
public static class AdvisorText
{
    public const string Name = "Aldric";
    public const string Icon = "🧙";

    // "Good morning, King Misi!" (changes with the time of day).
    public static string Greeting(Town town)
    {
        int hour = town.Now.Hour;
        string hello = hour switch
        {
            < 5 => "Still awake",
            < 12 => "Good morning",
            < 18 => "Good afternoon",
            _ => "Good evening"
        };

        return $"{hello}, {town.Ruler.DisplayName}!";
    }

    public static string Line(AdvisorNote note) => note.Topic switch
    {
        AdvisorTopic.DeadlineToday => note.Count == 1
            ? $"⏳ \"{note.Name}\" must be done today."
            : $"⏳ {note.Count} quests must be done today.",

        AdvisorTopic.StreakAtRisk =>
            $"🔥 Your {note.Number}-day streak on \"{note.Name}\" breaks tonight, unless you do it today.",

        AdvisorTopic.HarvestReady => note.Count == 1
            ? $"🌾 A harvest is ready on your farm: {note.Number} gold waiting."
            : $"🌾 {note.Count} farms have a harvest ready: {note.Number} gold waiting.",

        AdvisorTopic.AchievementsToClaim => note.Count == 1
            ? "👑 An achievement waits to be claimed at your Castle."
            : $"👑 {note.Count} achievements wait to be claimed at your Castle.",

        AdvisorTopic.FocusWaiting => $"🍅 Your focus session on \"{note.Name}\" is still waiting for you.",

        AdvisorTopic.MarketDeals => $"🛒 The Market has {note.Count} fresh deals today.",

        AdvisorTopic.EmptyBoard => "📜 The quest board is empty. What shall we do today?",

        AdvisorTopic.NoBuildings => "🔨 Your land is wild and empty. Build a Farm to start your kingdom.",

        _ => ""
    };

    // The button next to a line, or null for none.
    public static string? Button(AdvisorTopic topic) => topic switch
    {
        AdvisorTopic.DeadlineToday or AdvisorTopic.StreakAtRisk => "To the board",
        AdvisorTopic.HarvestReady => "Collect",
        AdvisorTopic.AchievementsToClaim => "Chronicle",
        AdvisorTopic.FocusWaiting => "Focus",
        AdvisorTopic.MarketDeals => "Market",
        AdvisorTopic.EmptyBoard => "Post a quest",
        AdvisorTopic.NoBuildings => "Build",
        _ => null
    };

    public static string AllCalm(Town town) => $"All is calm in {town.Name}. A fine day to get things done.";

    // ---------- Saying of the day ----------

    private static readonly string[] Sayings =
    {
        "A castle is built one stone at a time.",
        "The longest road begins at the town gate.",
        "A full granary sleeps soundly.",
        "Small quests, done daily, make a great kingdom.",
        "The blacksmith does not wait for the iron to cool.",
        "Even the tallest tower casts its shadow from the ground.",
        "A ruler who rests well rules well.",
        "Plant today, and the harvest will remember you.",
        "Many coins make a heavy purse, one at a time.",
        "The river does not hurry, yet it reaches the sea.",
        "A tidy hall welcomes good fortune.",
        "Better a finished cottage than a dreamed palace.",
        "The bell rings for those who listen.",
        "Sharp axes clear the forest. Sharp minds clear the day.",
        "No kingdom was ever won in bed.",
        "A quest begun is half completed.",
        "The wise steward counts twice and spends once.",
        "Fair weather is for working, foul weather for planning.",
        "The market rewards the early riser.",
        "Rest is not idleness: even knights sharpen their swords.",
        "A promise kept is stronger than a castle wall.",
        "One good day is a gift. Two in a row is a habit."
    };

    // The same saying all day, a different one tomorrow.
    public static string SayingFor(DateTime day) => Sayings[day.DayOfYear % Sayings.Length];
}