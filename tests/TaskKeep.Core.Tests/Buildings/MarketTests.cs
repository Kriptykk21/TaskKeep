using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Buildings;

public class MarketTests
{
    private static readonly GridPosition MarketSpot = new(4, 4);
    private static readonly GridPosition FarmSpot = new(3, 3);

    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    // A town with a level-1 Market and 120 gold left.
    private static Town CreateTownWithMarket(FakeTimeProvider clock)
    {
        var town = CreateTown(clock);
        foreach (var size in new[] { QuestSize.Big, QuestSize.Medium, QuestSize.Medium, QuestSize.Small, QuestSize.Small })
        {
            var quest = town.AddQuest("Job", size);
            town.CompleteQuest(quest.Id);            // 50 + 50 + 25 + 25 + 10 + 10 = 170
        }
        town.Build(BuildingType.Market, MarketSpot);  // 170 − 80 = 90
        return town;
    }

    // Moves the clock day by day until today's stall has a deal of this kind (and size), then returns its place.
    private static int WaitForDeal(Town town, FakeTimeProvider clock, DealKind kind, QuestSize? size = null)
    {
        for (int day = 0; day < 365; day++)
        {
            var deals = town.TodaysDeals;
            for (int i = 0; i < deals.Count; i++)
            {
                if (deals[i].Kind == kind && (size is null || deals[i].Size == size))
                {
                    return i;
                }
            }

            clock.Advance(TimeSpan.FromDays(1));
        }

        throw new InvalidOperationException($"No {kind} deal showed up in a year.");
    }

    // ---------- The stall ----------

    [Fact]
    public void WithoutMarket_ThereAreNoDeals()
    {
        var town = CreateTown(CreateClock());

        Assert.Empty(town.TodaysDeals);
        Assert.Throws<InvalidOperationException>(() => town.BuyDeal(0));
    }

    [Fact]
    public void LevelOneMarket_HasTwoDifferentDeals()
    {
        var town = CreateTownWithMarket(CreateClock());

        var deals = town.TodaysDeals;

        Assert.Equal(2, deals.Count);
        Assert.NotEqual(deals[0].Kind, deals[1].Kind);
    }

    [Fact]
    public void Deals_StayTheSameAllDay()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        var morning = town.TodaysDeals;

        clock.Advance(TimeSpan.FromHours(8));

        Assert.Equal(morning, town.TodaysDeals);
    }

    [Fact]
    public void Deals_ChangeFromDayToDay()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        var seen = new HashSet<string>();

        for (int day = 0; day < 10; day++)
        {
            seen.Add(string.Join(",", town.TodaysDeals));
            clock.Advance(TimeSpan.FromDays(1));
        }

        Assert.True(seen.Count > 1);
    }

    [Fact]
    public void HigherMarketLevel_MeansCheaperDeals()
    {
        int levelOne = MarketDeals.PriceFor(DealKind.DoubleQuest, QuestSize.Big, 1);
        int levelFive = MarketDeals.PriceFor(DealKind.DoubleQuest, QuestSize.Big, 5);

        Assert.Equal(30, levelOne);
        Assert.True(levelFive < levelOne);
    }

    // ---------- Buying ----------

    [Fact]
    public void BuyDeal_SpendsGold_OncePerDay()
    {
        var town = CreateTownWithMarket(CreateClock());
        var deal = town.TodaysDeals[0];

        town.BuyDeal(0);

        Assert.Equal(90 - deal.Price, town.Gold);
        Assert.True(town.IsDealBought(0));
        Assert.False(town.CanBuyDeal(0));
        Assert.Throws<InvalidOperationException>(() => town.BuyDeal(0));
    }

    [Fact]
    public void BoughtDeals_AreAvailableAgainTomorrow()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        town.BuyDeal(0);

        clock.Advance(TimeSpan.FromDays(1));

        Assert.False(town.IsDealBought(0));
    }

    // ---------- What the deals do ----------

    [Fact]
    public void DoubleQuest_DoublesTheNextQuestOfThatSize_Once()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        town.BuyDeal(WaitForDeal(town, clock, DealKind.DoubleQuest, QuestSize.Small));

        var first = town.AddQuest("Read", QuestSize.Small);
        var second = town.AddQuest("Read more", QuestSize.Small);

        Assert.Equal(20, town.CompleteQuest(first.Id));
        Assert.Equal(10, town.CompleteQuest(second.Id));
    }

    [Fact]
    public void ExtraReward_AddsOneRewardForToday()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        town.BuyDeal(WaitForDeal(town, clock, DealKind.ExtraReward, QuestSize.Big));

        Assert.Equal(2, town.DailyLimitFor(QuestSize.Big));
        clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(1, town.DailyLimitFor(QuestSize.Big));
    }

    [Fact]
    public void FreeClearing_MakesTheNextClearingFree()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        town.BuyDeal(WaitForDeal(town, clock, DealKind.FreeClearing));
        var rock = town.Obstacles.First(o => o.Kind == ObstacleKind.Rock);
        var tree = town.Obstacles.First(o => o.Kind == ObstacleKind.Tree);
        int goldBefore = town.Gold;

        Assert.Equal(0, town.ClearCostOf(rock));
        town.ClearObstacle(rock.Id);

        Assert.Equal(goldBefore, town.Gold);
        Assert.Equal(15, town.ClearCostOf(tree));   // only one free clearing
    }

    [Fact]
    public void GoldenHarvest_DoublesTheNextHarvest()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        var farm = town.Build(BuildingType.Farm, FarmSpot);   // 90 − 30 = 60
        town.BuyDeal(WaitForDeal(town, clock, DealKind.GoldenHarvest));
        clock.Advance(TimeSpan.FromDays(1));

        Assert.Equal(10, town.Harvest(farm.Id));   // 5 × 2
        clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(5, town.HarvestAmountOf(farm));
    }

    [Fact]
    public void BuildDiscount_MakesTheNextBuildingCheaper()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        town.BuyDeal(WaitForDeal(town, clock, DealKind.BuildDiscount));

        Assert.Equal(23, town.BuildCost(BuildingType.Farm));   // 30 × 0.75 = 22.5 → 23
        town.Build(BuildingType.Farm, FarmSpot);
        Assert.Equal(45, town.BuildCost(BuildingType.Farm));   // discount used up
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsBoughtDealsAndBoosts()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        int index = WaitForDeal(town, clock, DealKind.FreeClearing);
        town.BuyDeal(index);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.True(loaded.IsDealBought(index));
        Assert.Equal(1, loaded.Market.FreeClearings);
    }

    [Fact]
    public void OldSave_HasNoBoosts()
    {
        var clock = CreateClock();
        var town = CreateTownWithMarket(clock);
        var oldSave = town.ToSnapshot() with { Version = 9, Market = null };

        var loaded = Town.FromSnapshot(oldSave, clock);

        Assert.False(loaded.Market.HasBoosts);
    }
}