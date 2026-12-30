using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Quests;

/// <summary>One small step of a quest, like "kitchen" in "Clean the flat".</summary>
public class QuestStep
{
    public string Title { get; }
    public bool IsDone { get; internal set; }

    internal QuestStep(string title, bool isDone = false)
    {
        Title = title;
        IsDone = isDone;
    }
}

public class Quest
{
    // Enough to split up a big quest, but still a poster and not a book.
    public const int MaxSteps = 12;

    // Photo proof gives 20% extra gold.
    public const double ProofBonusRate = 0.2;

    public Guid Id { get; private init; } = Guid.NewGuid();

    public string Title { get; }
    public QuestSize Size { get; }
    public DateTime CreatedAt { get; private init; } = DateTime.Now;

    // Readable by everyone, but only this class can change them.
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    // The gold this quest actually gave (0 if the daily limit was reached).
    public int GoldEarned { get; private set; }

    // The photo taken as proof (stored as text), or null if none.
    public string? ProofPhoto { get; private set; }
    public bool HasProof => ProofPhoto is not null;

    // A picture for the quest itself, shown on its "WANTED" poster (stored as text), or null.
    public string? Picture { get; private set; }
    public bool HasPicture => Picture is not null;

    // NEW: an optional time limit. When it runs out before the quest is done, the quest fails.
    public DateTime? DueAt { get; private init; }
    public bool HasTimer => DueAt is not null;

    public bool IsFailed { get; private set; }
    public DateTime? FailedAt { get; private set; }

    // Still on the board: neither done nor failed.
    public bool IsActive => !IsCompleted && !IsFailed;

    public bool IsOverdue(DateTime now) => IsActive && DueAt is DateTime due && now > due;

    // How much gold this quest is worth, based on its size.
    public int GoldReward => Size switch
    {
        QuestSize.Small => 10,
        QuestSize.Medium => 25,
        QuestSize.Big => 50,
        _ => 0
    };

    // The extra gold for completing with a photo (Small 2, Medium 5, Big 10).
    public int ProofBonus => (int)Math.Round(GoldReward * ProofBonusRate, MidpointRounding.AwayFromZero);

    public Quest(string title, QuestSize size, string? picture = null, DateTime? dueAt = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A quest needs a title.", nameof(title));
        }

        Title = title.Trim();
        Size = size;
        Picture = Clean(picture);
        DueAt = dueAt;
    }

    // NEW: adds, replaces or removes (null) the quest's picture.
    public void ChangePicture(string? picture)
    {
        Picture = Clean(picture);
    }

    // ---------- Steps ----------

    private readonly List<QuestStep> _steps = new();
    public IReadOnlyList<QuestStep> Steps => _steps;

    public bool HasSteps => _steps.Count > 0;
    public int StepsDone => _steps.Count(s => s.IsDone);
    public bool AllStepsDone => HasSteps && StepsDone == _steps.Count;

    public void AddStep(string title)
    {
        MustBeActive();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A step needs a name.", nameof(title));
        }

        if (_steps.Count >= MaxSteps)
        {
            throw new InvalidOperationException($"A quest can have {MaxSteps} steps at most.");
        }

        _steps.Add(new QuestStep(title.Trim()));
    }

    // Ticks a step, or unticks it when it was a mistake.
    // Steps only help you to keep track: they give no gold, and Done works without them too.
    public void ToggleStep(int index)
    {
        MustBeActive();

        if (index < 0 || index >= _steps.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "This quest has no such step.");
        }

        _steps[index].IsDone = !_steps[index].IsDone;
    }

    private void MustBeActive()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("This quest is not on the board anymore.");
        }
    }

    // ---------- Done or failed ----------

    // Marks the quest as done and returns the gold it gives.
    // rewardAllowed = false means the daily limit was reached: no gold, not even a bonus.
    // proofPhoto is optional: with a photo, the quest gives bonus gold.
    public int Complete(DateTime? completedAt = null, bool rewardAllowed = true, string? proofPhoto = null)
    {
        if (IsCompleted)
        {
            throw new InvalidOperationException("This quest is already completed.");
        }

        if (IsFailed)
        {
            throw new InvalidOperationException("This quest has failed: its time ran out.");
        }

        IsCompleted = true;
        CompletedAt = completedAt ?? DateTime.Now;
        ProofPhoto = Clean(proofPhoto);

        GoldEarned = rewardAllowed
            ? GoldReward + (HasProof ? ProofBonus : 0)
            : 0;

        return GoldEarned;
    }

    // NEW: the time ran out. The quest leaves the board and gives no gold.
    public void Fail(DateTime when)
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("Only an active quest can fail.");
        }

        IsFailed = true;
        FailedAt = when;
    }

    // Copy this quest into save data.
    public QuestSnapshot ToSnapshot() =>
        new(Id, Title, Size, CreatedAt, IsCompleted, CompletedAt, GoldEarned, ProofPhoto, Picture,
            DueAt, IsFailed, FailedAt,
            HasSteps ? _steps.Select(s => new QuestStepSnapshot(s.Title, s.IsDone)).ToList() : null);

    // Rebuild a quest from save data.
    public static Quest FromSnapshot(QuestSnapshot data)
    {
        var quest = new Quest(data.Title, data.Size, data.Picture)
        {
            Id = data.Id,
            CreatedAt = data.CreatedAt,
            DueAt = data.DueAt
        };

        quest.IsCompleted = data.IsCompleted;
        quest.CompletedAt = data.CompletedAt;
        quest.GoldEarned = data.GoldEarned;
        quest.ProofPhoto = Clean(data.ProofPhoto);
        quest.IsFailed = data.IsFailed && !data.IsCompleted;
        quest.FailedAt = quest.IsFailed ? data.FailedAt : null;
        quest._steps.AddRange((data.Steps ?? new List<QuestStepSnapshot>())
            .Where(s => !string.IsNullOrWhiteSpace(s.Title))
            .Take(MaxSteps)
            .Select(s => new QuestStep(s.Title, s.IsDone)));
        return quest;
    }

    // An empty picture text means "no picture".
    private static string? Clean(string? picture) =>
        string.IsNullOrEmpty(picture) ? null : picture;
}