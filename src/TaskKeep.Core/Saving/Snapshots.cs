using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Saving;

// Simple data copies of the game, used only for saving and loading.

public record QuestStepSnapshot(string Title, bool IsDone);   // Version 20. One step of a quest.

public record QuestSnapshot(
    Guid Id,
    string Title,
    QuestSize Size,
    DateTime CreatedAt,
    bool IsCompleted,
    DateTime? CompletedAt,
    int GoldEarned,
    string? ProofPhoto = null,    // Version 2. Old saves don't have it, so it defaults to null.
    string? Picture = null,       // Version 5. The quest's own picture for its poster.
    DateTime? DueAt = null,       // Version 11. Optional time limit…
    bool IsFailed = false,        // …and whether it ran out.
    DateTime? FailedAt = null,
    List<QuestStepSnapshot>? Steps = null);   // Version 20. The steps, or null when it has none.

public record BuildingSnapshot(
    BuildingType Type,
    int Level,
    Guid Id = default,            // Version 3. Old saves don't have it → a new ID is made when loading.
    int X = -1,                   // Version 3. -1 means "no position saved" →
    int Y = -1,                   //            the town finds a free tile when loading.
    DateTime? LastHarvest = null, // Version 6. Old saves don't have it → the harvest is ready right away.
    bool Turned = false,          // Version 15. True when the building is turned around.
    int Look = 0);                // Version 16. Which picture a House has.

public record HabitSnapshot(          // Version 7.
    Guid Id,
    string Title,
    QuestSize Size,
    DateTime CreatedAt,
    DateTime? LastDone,
    int LastGold,
    int Streak,
    int BestStreak,
    int Days = 127);                  // Version 20. The days of the week (see WeekDays). 127 = every day.

public record ObstacleSnapshot(       // Version 4.
    Guid Id,
    ObstacleKind Kind,
    int X,
    int Y,
    int Variant);

public record AvatarSnapshot(int Skin, int Hair, int HairColour, int Beard, int Outfit, int Colour,
    int Hat, int Cape, bool Glasses);          // Version 22. How the ruler looks.

public record BankSnapshot(DateTime Day, int Small, int Medium, int Big);   // Version 21. The vault of the Bank.

public record RoadSnapshot(int X, int Y);   // Version 15. One road tile.

public record PondSnapshot(int X, int Y);   // Version 18. One pond tile.

public record MarketSnapshot(          // Version 10.
    DateTime? BoughtDay,
    List<int>? Bought,
    List<QuestSize>? DoubleQuests,
    int FreeClearings,
    int HarvestBoosts,
    int BuildDiscounts,
    DateTime? ExtraDay,
    List<QuestSize>? ExtraRewards);

public record FocusSnapshot(           // Version 12.
    Guid? QuestId,
    Guid? HabitId,
    string? Label,
    FocusPreset Preset,
    int FocusMinutes,
    int BreakMinutes,
    int LongBreakMinutes,
    FocusPhase Phase,
    DateTime PhaseStartedAt,
    DateTime? PausedAt,
    long PausedTicks,
    int RoundsDone);

public record TownSnapshot(
    int Version,
    string Name,
    string RulerName,
    RulerTitle RulerTitle,
    int Gold,
    List<QuestSnapshot> Quests,
    List<BuildingSnapshot> Buildings,
    List<ObstacleSnapshot>? Obstacles = null,  // Version 4. Old saves don't have it → null.
    List<HabitSnapshot>? Habits = null,        // Version 7. Old saves don't have it → no habits.
    List<Perk>? Perks = null,                  // Version 8. The forge upgrades bought so far.
    int ObstaclesCleared = 0,                  // Version 9. Lifetime counts for achievements…
    int HarvestsCollected = 0,
    int BestHabitStreak = 0,
    List<Achievement>? Claimed = null,         // …the achievements claimed at the Castle…
    Achievement? ChosenTitle = null,           // …and the title shown in the banner.
    MarketSnapshot? Market = null,             // Version 10. Market deals bought and boosts waiting.
    FocusSnapshot? Focus = null,               // Version 12. The running focus session, if any…
    int PomodorosCompleted = 0,                // …and lifetime focus numbers.
    int FocusMinutesTotal = 0,
    List<Achievement>? Announced = null,       // Version 13. Achievements already celebrated.
    DateTime? LastGreeting = null,             // Version 14. The day the advisor last said good morning.
    List<RoadSnapshot>? Roads = null,          // Version 15. The road tiles. Old saves don't have any.
    int RoadLevel = 1,                         // Version 16. How good the roads are (1 to 5).
    int LandSize = 8,                          // Version 17. How big the land is (8 to 14).
    List<PondSnapshot>? Ponds = null,          // Version 18. The ponds the player has dug.
    BankSnapshot? Bank = null,                 // Version 21. The vault, or null without a Bank.
    AvatarSnapshot? Avatar = null)             // Version 22. Old saves get a look that fits their title.
{
    // Version 1: first release.
    // Version 2: added photo proof on quests.
    // Version 3: buildings have an ID and a position on the map; several of each type allowed.
    // Version 4: trees, bushes and rocks on the land that can be cleared.
    // Version 5: quests can have a picture.
    // Version 6: farms give a daily harvest; buildings remember their last harvest day.
    // Version 7: daily habits (repeating quests), unlocked by the Tavern.
    // Version 8: forge upgrades (perks) from the Blacksmith.
    // Version 9: achievements and titles from the Castle.
    // Version 10: daily deals and boosts from the Market.
    // Version 11: quests can have a time limit and fail.
    // Version 12: the Library and focus sessions (Pomodoro).
    // Version 13: remembers which achievements were already celebrated.
    // Version 14: the advisor's morning greeting (once a day).
    // Version 15: roads, and buildings can be turned around.
    // Version 16: houses with different looks, and roads that get better with the town.
    // Version 17: the land can grow.
    // Version 18: ponds.
    // Version 19: ten new achievements.
    // Version 20: quests can have steps, and habits can have chosen days.
    // Version 21: the Bank.
    // Version 22: the ruler has a face.
    public const int CurrentVersion = 22;
}