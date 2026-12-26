using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Buildings;

/// <summary>
/// What the town got from the Market: which of today's deals were bought, and the boosts still
/// waiting to be used. Only the Town changes it (the "internal" methods); everyone else can read it.
/// </summary>
public class MarketState
{
    // Which of today's deals were bought (by their place on the stall: 0, 1, 2).
    private DateTime? _boughtDay;
    private readonly HashSet<int> _bought = new();

    // Boosts waiting to be used.
    private readonly List<QuestSize> _doubleQuests = new();
    public IReadOnlyList<QuestSize> DoubleQuests => _doubleQuests;
    public int FreeClearings { get; private set; }
    public int HarvestBoosts { get; private set; }
    public int BuildDiscounts { get; private set; }

    // Extra rewards, only for the day they were bought.
    private DateTime? _extraDay;
    private readonly List<QuestSize> _extraRewards = new();

    public bool IsBought(int index, DateTime today) =>
        _boughtDay == today.Date && _bought.Contains(index);

    public int ExtraRewardsOn(QuestSize size, DateTime today) =>
        _extraDay == today.Date ? _extraRewards.Count(s => s == size) : 0;

    // True when any boost is waiting (for showing them on screen).
    public bool HasBoosts =>
        _doubleQuests.Count > 0 || FreeClearings > 0 || HarvestBoosts > 0 || BuildDiscounts > 0;

    // ---------- Changed by the Town ----------

    internal void Apply(Deal deal, int index, DateTime today)
    {
        today = today.Date;

        if (_boughtDay != today)
        {
            _boughtDay = today;
            _bought.Clear();
        }
        _bought.Add(index);

        switch (deal.Kind)
        {
            case DealKind.DoubleQuest when deal.Size is QuestSize size:
                _doubleQuests.Add(size);
                break;

            case DealKind.ExtraReward when deal.Size is QuestSize size:
                if (_extraDay != today)
                {
                    _extraDay = today;
                    _extraRewards.Clear();
                }
                _extraRewards.Add(size);
                break;

            case DealKind.FreeClearing:
                FreeClearings++;
                break;

            case DealKind.GoldenHarvest:
                HarvestBoosts++;
                break;

            case DealKind.BuildDiscount:
                BuildDiscounts++;
                break;
        }
    }

    // Each Use… method uses up one boost and says whether there was one.
    internal bool UseDoubleQuest(QuestSize size) => _doubleQuests.Remove(size);

    internal bool UseFreeClearing() => UseOne(FreeClearings, n => FreeClearings = n);
    internal bool UseHarvestBoost() => UseOne(HarvestBoosts, n => HarvestBoosts = n);
    internal bool UseBuildDiscount() => UseOne(BuildDiscounts, n => BuildDiscounts = n);

    private static bool UseOne(int count, Action<int> set)
    {
        if (count <= 0)
        {
            return false;
        }

        set(count - 1);
        return true;
    }

    // ---------- Saving ----------

    public MarketSnapshot ToSnapshot() => new(
        _boughtDay, _bought.ToList(),
        _doubleQuests.ToList(), FreeClearings, HarvestBoosts, BuildDiscounts,
        _extraDay, _extraRewards.ToList());

    public static MarketState FromSnapshot(MarketSnapshot? data)
    {
        var state = new MarketState();
        if (data is null)
        {
            return state;
        }

        state._boughtDay = data.BoughtDay?.Date;
        foreach (int index in data.Bought ?? new List<int>()) state._bought.Add(index);
        state._doubleQuests.AddRange((data.DoubleQuests ?? new List<QuestSize>()).Where(s => Enum.IsDefined(s)));
        state.FreeClearings = Math.Max(0, data.FreeClearings);
        state.HarvestBoosts = Math.Max(0, data.HarvestBoosts);
        state.BuildDiscounts = Math.Max(0, data.BuildDiscounts);
        state._extraDay = data.ExtraDay?.Date;
        state._extraRewards.AddRange((data.ExtraRewards ?? new List<QuestSize>()).Where(s => Enum.IsDefined(s)));
        return state;
    }
}