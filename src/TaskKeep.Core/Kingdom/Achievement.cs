using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;

namespace TaskKeep.Core.Kingdom;

/// <summary>Things a ruler can achieve. Each one, once claimed at the Castle, gives gold and a title.</summary>
public enum Achievement
{
    FirstSteps,     // complete 1 quest
    Builder,        // own 3 buildings
    Woodcutter,     // clear 5 trees, bushes or rocks
    Diligent,       // complete 25 quests
    Steadfast,      // reach a 7-day habit streak
    Farmer,         // collect 20 harvests
    Brave,          // complete 10 Big quests
    TamerOfTheWild, // clear all the wild land
    Legendary,      // complete 100 quests
    Magnificent,    // own every building type at level 5
    Focused,        // finish 10 Pomodoro rounds

    // New ones are always added at the end, because saves store these as numbers.
    Neighbourly,    // own 5 houses
    Pathfinder,     // own 20 road tiles
    Roadmaster,     // get cobblestone roads (road level 4)
    Lakekeeper,     // own 6 pond tiles
    Explorer,       // get more land once
    Great,          // own the biggest land
    Punctual,       // complete 5 quests with a time limit
    Honest,         // complete 10 quests with a proof photo
    Unshakable,     // reach a 30-day habit streak
    Wise            // finish 50 Pomodoro rounds
}

/// <summary>
/// The rules of the achievements: how hard they are (tier 1–5, which is also the Castle level
/// needed to claim them), the goal number, the gold reward and the title they give.
/// </summary>
public static class Achievements
{
    public static int Tier(Achievement a) => a switch
    {
        Achievement.FirstSteps or Achievement.Builder => 1,
        Achievement.Woodcutter or Achievement.Diligent or Achievement.Focused or
            Achievement.Neighbourly or Achievement.Pathfinder or Achievement.Lakekeeper or Achievement.Explorer => 2,
        Achievement.Steadfast or Achievement.Farmer or Achievement.Punctual or Achievement.Honest => 3,
        Achievement.Brave or Achievement.TamerOfTheWild or Achievement.Roadmaster or Achievement.Wise => 4,
        _ => 5
    };

    // The number to reach (quests, buildings, days, …).
    public static int Goal(Achievement a) => a switch
    {
        Achievement.FirstSteps => 1,
        Achievement.Builder => 3,
        Achievement.Woodcutter => 5,
        Achievement.Diligent => 25,
        Achievement.Steadfast => 7,
        Achievement.Farmer => 20,
        Achievement.Brave => 10,
        Achievement.TamerOfTheWild => 1,   // 1 = "the land is clear"
        Achievement.Legendary => 100,
        Achievement.Magnificent => Building.TypesWithLevels.Count(), // every building with levels at level 5
        Achievement.Focused => 10,
        Achievement.Neighbourly => 5,
        Achievement.Pathfinder => 20,
        Achievement.Roadmaster => 4,       // the road level
        Achievement.Lakekeeper => 6,
        Achievement.Explorer => 1,         // how often the land has grown
        Achievement.Great => (TownMap.MaxSize - TownMap.DefaultSize) / TownMap.SizeStep,
        Achievement.Punctual => 5,
        Achievement.Honest => 10,
        Achievement.Unshakable => 30,
        Achievement.Wise => 50,
        _ => int.MaxValue
    };

    public static int Reward(Achievement a) => Tier(a) switch
    {
        1 => 15,
        2 => 30,
        3 => 60,
        4 => 90,
        _ => 150
    };

    // The title it gives, e.g. "King Misi the Diligent of Emberhold".
    public static string Title(Achievement a) => a switch
    {
        Achievement.FirstSteps => "the Beginner",
        Achievement.Builder => "the Builder",
        Achievement.Woodcutter => "the Woodcutter",
        Achievement.Diligent => "the Diligent",
        Achievement.Steadfast => "the Steadfast",
        Achievement.Farmer => "the Farmer",
        Achievement.Brave => "the Brave",
        Achievement.TamerOfTheWild => "the Tamer of the Wild",
        Achievement.Legendary => "the Legendary",
        Achievement.Magnificent => "the Magnificent",
        Achievement.Focused => "the Focused",
        Achievement.Neighbourly => "the Neighbourly",
        Achievement.Pathfinder => "the Pathfinder",
        Achievement.Roadmaster => "the Roadmaster",
        Achievement.Lakekeeper => "the Lakekeeper",
        Achievement.Explorer => "the Explorer",
        Achievement.Great => "the Great",
        Achievement.Punctual => "the Punctual",
        Achievement.Honest => "the Honest",
        Achievement.Unshakable => "the Unshakable",
        Achievement.Wise => "the Wise",
        _ => ""
    };
}