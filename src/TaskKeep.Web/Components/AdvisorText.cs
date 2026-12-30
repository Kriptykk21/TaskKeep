using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>The words of the royal advisor: greetings, report lines and button labels.
/// What he says at the end is in AdvisorClosings.</summary>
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
            ? $"⏳ You planned \"{note.Name}\" for today."
            : $"⏳ You planned {note.Count} quests for today. One after the other!",

        // Friendly on purpose: a streak is something to be proud of, not something to be afraid of losing.
        AdvisorTopic.StreakAtRisk => note.Number == 1
            ? $"🔥 You did \"{note.Name}\" yesterday. It is still open today, if you feel like it."
            : $"🔥 {note.Number} days of \"{note.Name}\" already, well done! It is still open today, if you feel like it.",

        AdvisorTopic.HarvestReady => note.Count == 1
            ? $"🌾 A harvest is ready on your farm: {note.Number} gold waiting."
            : $"🌾 {note.Count} farms have a harvest ready: {note.Number} gold waiting.",

        AdvisorTopic.AchievementsToClaim => note.Count == 1
            ? "👑 An achievement waits to be claimed at your Castle."
            : $"👑 {note.Count} achievements wait to be claimed at your Castle.",

        AdvisorTopic.FocusWaiting => $"🍅 Your focus session on \"{note.Name}\" is still there, whenever you are ready.",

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
}