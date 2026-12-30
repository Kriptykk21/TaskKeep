using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Buildings;

/// <summary>
/// The vault of the Bank. Every night it puts away the paid quests that weren't used during the day.
/// On a busy day, when the daily limit is reached, quests are paid from here.
///
/// So nobody has to use up the limit every day: a quiet day is never wasted.
/// </summary>
public class BankVault
{
    // Working out more nights than this makes no difference: the vault is full long before that.
    private const int MaxNights = 60;

    private readonly Dictionary<QuestSize, int> _saved = new();

    // The nights before this day are already worked out. null = there is no Bank yet.
    public DateTime? Day { get; private set; }

    // How many quests of a size fit into the vault. A Bank of level 0 is no Bank.
    public static int Capacity(int bankLevel, QuestSize size) => size switch
    {
        QuestSize.Small => bankLevel * 2,                    // 2, 4, 6, 8, 10
        QuestSize.Medium => Math.Max(0, bankLevel - 1),      // 0, 1, 2, 3, 4
        QuestSize.Big => Math.Max(0, bankLevel - 3),         // 0, 0, 0, 1, 2
        _ => 0
    };

    public int Saved(QuestSize size) => _saved.GetValueOrDefault(size);

    // The first day of a new Bank. It starts to save this coming night.
    internal void Open(DateTime today)
    {
        Day ??= today.Date;
    }

    // Works out every night since the last time. unusedOn says how many paid quests of a size
    // were left over on a day.
    internal void CatchUp(DateTime today, int bankLevel, Func<QuestSize, DateTime, int> unusedOn)
    {
        if (Day is not DateTime day || bankLevel == 0)
        {
            return;
        }

        if (today.Date > day.AddDays(MaxNights))
        {
            day = today.Date.AddDays(-MaxNights);
        }

        for (; day < today.Date; day = day.AddDays(1))
        {
            foreach (var size in Enum.GetValues<QuestSize>())
            {
                int full = Capacity(bankLevel, size);
                _saved[size] = Math.Max(Saved(size), Math.Min(full, Saved(size) + unusedOn(size, day)));
            }
        }

        // When the clock was set back, just wait until it is that day again.
        Day = day;
    }

    // Takes one paid quest out of the vault. False when there is none.
    internal bool Take(QuestSize size)
    {
        if (Saved(size) == 0)
        {
            return false;
        }

        _saved[size]--;
        return true;
    }

    public BankSnapshot? ToSnapshot() => Day is DateTime day
        ? new BankSnapshot(day, Saved(QuestSize.Small), Saved(QuestSize.Medium), Saved(QuestSize.Big))
        : null;

    public static BankVault FromSnapshot(BankSnapshot? data)
    {
        var vault = new BankVault();
        if (data is null)
        {
            return vault;
        }

        vault.Day = data.Day.Date;

        // More than the biggest Bank can hold must be a broken save.
        foreach (var (size, saved) in new[]
                 { (QuestSize.Small, data.Small), (QuestSize.Medium, data.Medium), (QuestSize.Big, data.Big) })
        {
            vault._saved[size] = Math.Clamp(saved, 0, Capacity(Building.MaxLevel, size));
        }

        return vault;
    }
}
