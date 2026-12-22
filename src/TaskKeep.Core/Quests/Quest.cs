using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Quests;

public class Quest
{
    // NEW: "private init" so FromSnapshot can restore a saved ID and date.
    public Guid Id { get; private init; } = Guid.NewGuid();

    public string Title { get; }
    public QuestSize Size { get; }
    public DateTime CreatedAt { get; private init; } = DateTime.Now;

    // Readable by everyone, but only this class can change them.
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    // The gold this quest actually gave (0 if the daily limit was reached).
    public int GoldEarned { get; private set; }

    // How much gold this quest is worth, based on its size.
    public int GoldReward => Size switch
    {
        QuestSize.Small => 10,
        QuestSize.Medium => 25,
        QuestSize.Big => 50,
        _ => 0
    };

    public Quest(string title, QuestSize size)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A quest needs a title.", nameof(title));
        }

        Title = title.Trim();
        Size = size;
    }

    // Marks the quest as done and returns the gold it gives.
    // rewardAllowed = false means the daily limit was reached, so it gives 0 gold.
    public int Complete(DateTime? completedAt = null, bool rewardAllowed = true)
    {
        if (IsCompleted)
        {
            throw new InvalidOperationException("This quest is already completed.");
        }

        IsCompleted = true;
        CompletedAt = completedAt ?? DateTime.Now;
        GoldEarned = rewardAllowed ? GoldReward : 0;
        return GoldEarned;
    }

    // NEW: copy this quest into save data.
    public QuestSnapshot ToSnapshot() =>
        new(Id, Title, Size, CreatedAt, IsCompleted, CompletedAt, GoldEarned);

    // NEW: rebuild a quest from save data.
    public static Quest FromSnapshot(QuestSnapshot data)
    {
        var quest = new Quest(data.Title, data.Size)
        {
            Id = data.Id,
            CreatedAt = data.CreatedAt
        };

        quest.IsCompleted = data.IsCompleted;
        quest.CompletedAt = data.CompletedAt;
        quest.GoldEarned = data.GoldEarned;
        return quest;
    }
}