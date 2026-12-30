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
        Achievement.Neighbourly => "Good neighbours",
        Achievement.Pathfinder => "Pathfinder",
        Achievement.Roadmaster => "Roadmaster",
        Achievement.Lakekeeper => "Lakekeeper",
        Achievement.Explorer => "Explorer",
        Achievement.Great => "A great kingdom",
        Achievement.Punctual => "Right on time",
        Achievement.Honest => "Honest",
        Achievement.Unshakable => "Unshakable",
        Achievement.Wise => "Wise",
        _ => a.ToString()
    };

    // The groups in the Chronicle, each from easy to hard.
    public static IReadOnlyList<(string Name, Achievement[] Achievements)> Groups { get; } = new[]
    {
        ("Quests", new[]
        {
            Achievement.FirstSteps, Achievement.Diligent, Achievement.Punctual, Achievement.Honest,
            Achievement.Brave, Achievement.Legendary
        }),
        ("Habits and focus", new[]
        {
            Achievement.Focused, Achievement.Steadfast, Achievement.Wise, Achievement.Unshakable
        }),
        ("Your town", new[]
        {
            Achievement.Builder, Achievement.Neighbourly, Achievement.Farmer, Achievement.Magnificent
        }),
        ("Your land", new[]
        {
            Achievement.Woodcutter, Achievement.Pathfinder, Achievement.Lakekeeper, Achievement.Explorer,
            Achievement.TamerOfTheWild, Achievement.Roadmaster, Achievement.Great
        })
    };

    public static string Description(Achievement a) => a switch
    {
        Achievement.FirstSteps => "Complete your first quest.",
        Achievement.Builder => "Own 3 buildings.",
        Achievement.Woodcutter => "Clear 5 trees, bushes or rocks.",
        Achievement.Diligent => "Complete 25 quests.",
        Achievement.Steadfast => "Do a habit 7 times in a row without missing a day.",
        Achievement.Farmer => "Collect 20 harvests.",
        Achievement.Brave => "Complete 10 Big quests.",
        Achievement.TamerOfTheWild => "Clear all trees, bushes and rocks from your first 8 × 8 land.",
        Achievement.Legendary => "Complete 100 quests.",
        Achievement.Magnificent => "Have 6 kinds of buildings at level 5.",
        Achievement.Focused => "Finish 10 focus rounds.",
        Achievement.Neighbourly => "Have 5 villager houses.",
        Achievement.Pathfinder => "Have 20 tiles of road.",
        Achievement.Roadmaster => "Get cobblestone roads.",
        Achievement.Lakekeeper => "Dig 6 tiles of pond.",
        Achievement.Explorer => "Get more land for the first time.",
        Achievement.Great => "Let your land grow to 14 × 14.",
        Achievement.Punctual => "Complete 5 quests that have a time limit.",
        Achievement.Honest => "Complete 10 quests with a photo as proof.",
        Achievement.Unshakable => "Do a habit 30 times in a row without missing a day.",
        Achievement.Wise => "Finish 50 focus rounds.",
        _ => ""
    };
}