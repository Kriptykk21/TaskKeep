using TaskKeep.Core.Buildings;
using TaskKeep.Core.Quests;

namespace TaskKeep.Web.Components;

/// <summary>The names and descriptions players see for the Market's deals and boosts.</summary>
public static class DealText
{
    public static string Name(Deal deal) => deal.Kind switch
    {
        DealKind.DoubleQuest => $"Double {deal.Size} reward",
        DealKind.ExtraReward => $"Extra {deal.Size} reward",
        DealKind.FreeClearing => "Woodcutters for hire",
        DealKind.GoldenHarvest => "Golden harvest",
        DealKind.BuildDiscount => "Builders' discount",
        _ => deal.Kind.ToString()
    };

    public static string Description(Deal deal) => deal.Kind switch
    {
        DealKind.DoubleQuest => $"Your next {deal.Size} quest gives double gold.",
        DealKind.ExtraReward => $"One more {deal.Size} quest pays gold today.",
        DealKind.FreeClearing => "Your next tree, bush or rock is cleared for free.",
        DealKind.GoldenHarvest => "Your next farm harvest gives double.",
        DealKind.BuildDiscount => "Your next new building costs 25% less.",
        _ => ""
    };

    // A short list of the boosts still waiting, e.g. "double Small quest, 1 free clearing".
    public static string Boosts(MarketState market)
    {
        var parts = new List<string>();
        parts.AddRange(market.DoubleQuests.Select(size => $"double {size} quest"));
        if (market.FreeClearings > 0) parts.Add($"{market.FreeClearings} free clearing{(market.FreeClearings == 1 ? "" : "s")}");
        if (market.HarvestBoosts > 0) parts.Add($"{market.HarvestBoosts} golden harvest{(market.HarvestBoosts == 1 ? "" : "s")}");
        if (market.BuildDiscounts > 0) parts.Add($"{market.BuildDiscounts} building discount{(market.BuildDiscounts == 1 ? "" : "s")}");
        return string.Join(", ", parts);
    }
}