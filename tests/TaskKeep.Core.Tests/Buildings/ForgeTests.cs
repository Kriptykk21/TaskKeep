using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Buildings;

public class ForgeTests
{
    private static readonly GridPosition SmithSpot = new(4, 4);
    private static readonly GridPosition FarmSpot = new(3, 3);

    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    // Helper: does every quest that pays today (1 Big, 2 Medium, 5 Small = 150 gold), then moves to tomorrow.
    private static void EarnADay(Town town, FakeTimeProvider clock)
    {
        foreach (var (size, count) in new[] { (QuestSize.Big, 1), (QuestSize.Medium, 2), (QuestSize.Small, 5) })
        {
            for (int i = 0; i < count; i++)
            {
                var quest = town.AddQuest("Job", size);
                town.CompleteQuest(quest.Id);
            }
        }

        clock.Advance(TimeSpan.FromDays(1));
    }

    // Helper: builds a Blacksmith and upgrades it to the given level, earning gold as needed.
    private static Building BuildSmith(Town town, FakeTimeProvider clock, int level)
    {
        EarnADay(town, clock);
        var smith = town.Build(BuildingType.Blacksmith, SmithSpot);

        while (smith.Level < level)
        {
            while (!town.CanUpgrade(smith.Id))
            {
                EarnADay(town, clock);
            }

            town.UpgradeBuilding(smith.Id);
        }

        return smith;
    }

    // ---------- Buying ----------

    [Fact]
    public void WithoutBlacksmith_NothingCanBeForged()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        EarnADay(town, clock);

        Assert.Equal(0, town.ForgeLevel);
        Assert.False(town.CanBuyPerk(Perk.SharperAxes));
        Assert.Throws<InvalidOperationException>(() => town.BuyPerk(Perk.SharperAxes));
    }

    [Fact]
    public void BuyPerk_SpendsGold_AndKeepsIt()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 1);
        int goldBefore = town.Gold;

        town.BuyPerk(Perk.SharperAxes);

        Assert.True(town.HasPerk(Perk.SharperAxes));
        Assert.Equal(goldBefore - 40, town.Gold);
    }

    [Fact]
    public void BuyPerk_Twice_Throws()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 1);
        town.BuyPerk(Perk.SharperAxes);

        Assert.False(town.CanBuyPerk(Perk.SharperAxes));
        Assert.Throws<InvalidOperationException>(() => town.BuyPerk(Perk.SharperAxes));
    }

    [Fact]
    public void BuyPerk_NeedsTheRightBlacksmithLevel()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 1);
        EarnADay(town, clock);

        Assert.False(town.CanBuyPerk(Perk.ExtraHands));   // needs level 2
        Assert.Throws<InvalidOperationException>(() => town.BuyPerk(Perk.ExtraHands));
    }

    [Theory]
    [InlineData(Perk.SharperAxes, 1, 40)]
    [InlineData(Perk.ExtraHands, 2, 75)]
    [InlineData(Perk.BetterPlows, 3, 110)]
    [InlineData(Perk.StrongerCarts, 4, 150)]
    [InlineData(Perk.RoyalSeal, 5, 240)]
    public void EachPerk_HasALevelAndACost(Perk perk, int level, int cost)
    {
        Assert.Equal(level, Forge.RequiredLevel(perk));
        Assert.Equal(cost, Forge.Cost(perk));
    }

    // ---------- What the perks do ----------

    [Fact]
    public void SharperAxes_HalvesTheClearingCost()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 1);
        var tree = town.Obstacles.First(o => o.Kind == ObstacleKind.Tree);   // 15 normally

        town.BuyPerk(Perk.SharperAxes);
        int goldBefore = town.Gold;
        town.ClearObstacle(tree.Id);

        Assert.Equal(8, goldBefore - town.Gold);   // 7.5 rounds up to 8
    }

    [Fact]
    public void ExtraHands_GivesOneMoreSmallRewardPerDay()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 2);
        while (!town.CanBuyPerk(Perk.ExtraHands)) EarnADay(town, clock);

        town.BuyPerk(Perk.ExtraHands);

        Assert.Equal(6, town.DailyLimitFor(QuestSize.Small));
        Assert.Equal(2, town.DailyLimitFor(QuestSize.Medium));
        Assert.Equal(1, town.DailyLimitFor(QuestSize.Big));
    }

    [Fact]
    public void BetterPlows_MakeHarvestsBigger()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        EarnADay(town, clock);
        var farm = town.Build(BuildingType.Farm, FarmSpot);
        BuildSmith(town, clock, 3);
        while (!town.CanBuyPerk(Perk.BetterPlows)) EarnADay(town, clock);
        town.BuyPerk(Perk.BetterPlows);
        clock.Advance(TimeSpan.FromDays(1));

        Assert.Equal(6, town.HarvestAmountOf(farm));   // 5 × 1.25 = 6.25 → 6
        Assert.Equal(6, town.Harvest(farm.Id));
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsPerks()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        BuildSmith(town, clock, 1);
        town.BuyPerk(Perk.SharperAxes);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.True(loaded.HasPerk(Perk.SharperAxes));
        Assert.Single(loaded.Perks);
    }

    [Fact]
    public void OldSave_HasNoPerks()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var oldSave = town.ToSnapshot() with { Version = 7, Perks = null };

        Assert.Empty(Town.FromSnapshot(oldSave, clock).Perks);
    }
}