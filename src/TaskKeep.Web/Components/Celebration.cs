using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>How a celebration looks: a banner, a scroll, or a shower of coins.</summary>
public enum CelebrationStyle
{
    Banner,     // level-ups, firsts and streaks: a ribbon banner with confetti
    Masterwork, // level 5: a bigger, golden banner with more confetti
    Scroll,     // achievements: a parchment scroll unrolls
    Coins       // big quests: coins rain down
}

/// <summary>One celebration to show: what it says, how it looks and how it sounds.</summary>
public record Celebration(string Icon, string Title, string Subtitle, CelebrationStyle Style, Sound Sound)
{
    // ---------- Ready-made celebrations ----------

    public static Celebration LevelUp(BuildingType type, int level) => level >= Building.MaxLevel
        ? new("🏆", "Masterwork!", $"Your {type} reached the highest level.", CelebrationStyle.Masterwork, Sound.Masterwork)
        : new("⬆️", "Level up!", $"Your {type} reached level {level}.", CelebrationStyle.Banner, Sound.LevelUp);

    public static Celebration BetterRoads(int level) =>
        new("🧱", "Better roads!", $"All your buildings reached level {level}. You have {RoadText.Name(level).ToLowerInvariant()} now.", CelebrationStyle.Banner, Sound.LevelUp);

    public static Celebration MoreLand(int size) =>
        new("🗺️", "New land!", $"Your kingdom has grown to {size} × {size}. The forest is yours to explore.", CelebrationStyle.Banner, Sound.First);

    public static Celebration AchievementReached(Achievement achievement) => new(
        "📜",
        $"Achievement: {AchievementText.Name(achievement)}",
        $"{AchievementText.Description(achievement)} Claim it at your Castle for {Achievements.Reward(achievement)} gold!",
        CelebrationStyle.Scroll,
        Sound.Fanfare);

    public static Celebration BigQuest(string title, int gold) =>
        new("🪙", "A big quest done!", $"\"{title}\" earned you {gold} gold.", CelebrationStyle.Coins, Sound.Coins);

    public static Celebration Streak(string title, int days) =>
        new("🔥", $"{days}-day streak!", $"You did \"{title}\" {days} days in a row.", CelebrationStyle.Banner, Sound.Streak);

    public static Celebration FirstBuilding(BuildingType type) =>
        new("🏠", "Your first building!", $"A {type} now stands in your town. Every kingdom starts somewhere.", CelebrationStyle.Banner, Sound.First);

    public static Celebration FirstQuest() =>
        new("⚔️", "Your first quest!", "One done, many to come. Your town grows with every quest.", CelebrationStyle.Banner, Sound.First);

    public static Celebration FirstHarvest() =>
        new("🌾", "Your first harvest!", "Farms give gold every day. Come back tomorrow for more.", CelebrationStyle.Banner, Sound.First);

    // The days that get a streak celebration.
    public static bool IsStreakMilestone(int days) => days is 3 or 7 or 14 or 30 or 60 or 100;
}