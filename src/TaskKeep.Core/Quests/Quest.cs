namespace TaskKeep.Core.Quests;

public class Quest
{
    // A unique ID, so we can find this exact quest later (for example when saving).
    public Guid Id { get; } = Guid.NewGuid();

    public string Title { get; }
    public QuestSize Size { get; }
    public DateTime CreatedAt { get; } = DateTime.Now;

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
}