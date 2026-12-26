using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Buildings;

/// <summary>The kinds of deals the Market can offer.</summary>
public enum DealKind
{
    DoubleQuest,    // your next quest of a size gives double gold
    ExtraReward,    // +1 reward of a size, today only
    FreeClearing,   // your next tree, bush or rock is cleared for free
    GoldenHarvest,  // your next harvest gives double
    BuildDiscount   // your next new building costs 25% less
}

/// <summary>One deal on today's Market stall. Size is only used by DoubleQuest and ExtraReward.</summary>
public record Deal(DealKind Kind, QuestSize? Size, int Price);

/// <summary>
/// Makes the Market's deals for a day. The deals look random, but they are worked out from the
/// date and the town's name, so they stay the same all day (even after closing the app) and
/// nothing has to be saved. A better Market offers more deals, and cheaper ones.
/// </summary>
public static class MarketDeals
{
    public const double BuildDiscountRate = 0.25;
    private const double DiscountPerLevel = 0.05;   // 5% cheaper per Market level above 1

    public static IReadOnlyList<Deal> For(DateTime day, int marketLevel, string townName)
    {
        if (marketLevel <= 0)
        {
            return Array.Empty<Deal>();
        }

        int count = marketLevel >= 3 ? 3 : 2;
        uint hash = Mix(StableHash(townName) ^ (uint)DateOnly.FromDateTime(day).DayNumber);

        var kinds = Enum.GetValues<DealKind>().ToList();
        var deals = new List<Deal>();

        for (int i = 0; i < count; i++)
        {
            // Pick a kind that isn't on the stall yet.
            hash = Mix(hash + (uint)i);
            var kind = kinds[(int)(hash % (uint)kinds.Count)];
            kinds.Remove(kind);

            hash = Mix(hash);
            QuestSize? size = kind is DealKind.DoubleQuest or DealKind.ExtraReward
                ? (QuestSize)(hash % 3)
                : null;

            deals.Add(new Deal(kind, size, PriceFor(kind, size, marketLevel)));
        }

        return deals;
    }

    public static int PriceFor(DealKind kind, QuestSize? size, int marketLevel)
    {
        int basePrice = (kind, size) switch
        {
            (DealKind.DoubleQuest, QuestSize.Small) => 6,
            (DealKind.DoubleQuest, QuestSize.Medium) => 15,
            (DealKind.DoubleQuest, QuestSize.Big) => 30,
            (DealKind.ExtraReward, QuestSize.Small) => 4,
            (DealKind.ExtraReward, QuestSize.Medium) => 10,
            (DealKind.ExtraReward, QuestSize.Big) => 20,
            (DealKind.FreeClearing, _) => 6,
            (DealKind.GoldenHarvest, _) => 5,
            (DealKind.BuildDiscount, _) => 15,
            _ => 10
        };

        double discount = 1 - DiscountPerLevel * (Math.Clamp(marketLevel, 1, 5) - 1);
        return Math.Max(1, (int)Math.Round(basePrice * discount, MidpointRounding.AwayFromZero));
    }

    // string.GetHashCode() changes every time the app starts, so we use our own, stable hash.
    private static uint StableHash(string text)
    {
        uint hash = 2166136261;
        foreach (char c in text)
        {
            hash = (hash ^ c) * 16777619;
        }
        return hash;
    }

    // Stirs the bits of a number, so nearby days give very different deals.
    private static uint Mix(uint h)
    {
        unchecked
        {
            h ^= h >> 16;
            h *= 0x7feb352d;
            h ^= h >> 15;
            h *= 0x846ca68b;
            h ^= h >> 16;
            return h;
        }
    }
}