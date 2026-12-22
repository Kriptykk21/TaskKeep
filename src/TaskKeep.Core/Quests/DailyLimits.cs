namespace TaskKeep.Core.Quests;

// How many quests of each size give gold per day.
public static class DailyLimits
{
    public static int For(QuestSize size) => size switch
    {
        QuestSize.Small => 5,
        QuestSize.Medium => 2,
        QuestSize.Big => 1,
        _ => 0
    };
}