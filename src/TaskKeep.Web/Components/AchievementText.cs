using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>The names and descriptions players see for each achievement.</summary>
public static class AchievementText
{
    public static string Name(Achievement a) => a switch
    {
        Achievement.FirstSteps => "First steps",
        Achievement.Builder => "Builder",
        Achievement.Woodcutter => "Woodcutter",
        Achievement.Diligent => "Diligent",
        Achievement.Steadfast => "Steadfast",
        Achievement.Farmer => "Farmer",
        Achievement.Brave => "Brave",
        Achievement.TamerOfTheWild => "Tamer of the wild",
        Achievement.Legendary => "Legendary",
        Achievement.Magnificent => "Magnificent",
        Achievement.Focused => "Focused",
        _ => a.ToString()
    };

    public static string Description(Achievement a) => a switch
    {
        Achievement.FirstSteps => "Complete your first quest.",
        Achievement.Builder => "Own 3 buildings.",
        Achievement.Woodcutter => "Clear 5 trees, bushes or rocks.",
        Achievement.Diligent => "Complete 25 quests.",
        Achievement.Steadfast => "Keep a habit 7 days in a row.",
        Achievement.Farmer => "Collect 20 harvests.",
        Achievement.Brave => "Complete 10 Big quests.",
        Achievement.TamerOfTheWild => "Clear all trees, bushes and rocks from your first 8 × 8 land.",
        Achievement.Legendary => "Complete 100 quests.",
        Achievement.Magnificent => "Have every kind of building at level 5.",
        Achievement.Focused => "Finish 10 focus rounds.",
        _ => ""
    };
}