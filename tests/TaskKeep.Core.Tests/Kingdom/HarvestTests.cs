using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class HarvestTests
{
    private static readonly GridPosition Middle = new(3, 3);

    // A fake clock that starts on a fixed morning, so the tests can move time forward.
    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(FakeTimeProvider clock) =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King), clock);

    // ---------- How much a harvest is worth ----------

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 8)]
    [InlineData(3, 12)]
    [InlineData(4, 17)]
    [InlineData(5, 24)]
    public void FarmHarvest_GrowsWithLevel(int level, int expectedGold)
    {
        Assert.Equal(expectedGold, Harvests.AmountFor(BuildingType.Farm, level));
    }

    [Theory]
    [InlineData(BuildingType.Tavern)]
    [InlineData(BuildingType.Blacksmith)]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.Castle)]
    public void OtherBuildings_DontProduce(BuildingType type)
    {
        Assert.False(Harvests.Produces(type));
        Assert.Equal(0, Harvests.AmountFor(type, 3));
    }

    // ---------- When it is ready ----------

    [Fact]
    public void NewFarm_IsNotReadyOnTheDayItIsBuilt()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);

        var farm = town.Build(BuildingType.Farm, Middle);

        Assert.False(town.IsHarvestReady(farm.Id));
        Assert.Empty(town.ReadyHarvests);
    }

    [Fact]
    public void NewFarm_IsReadyTheNextDay()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);

        clock.Advance(TimeSpan.FromDays(1));

        Assert.True(town.IsHarvestReady(farm.Id));
        Assert.Contains(farm, town.ReadyHarvests);
    }

    [Fact]
    public void Harvest_GivesGold_AndIsNotReadyAgainToday()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);   // 50 → 20 gold
        clock.Advance(TimeSpan.FromDays(1));

        int gold = town.Harvest(farm.Id);

        Assert.Equal(5, gold);
        Assert.Equal(25, town.Gold);
        Assert.False(town.IsHarvestReady(farm.Id));
    }

    [Fact]
    public void Harvest_Twice_OnTheSameDay_Throws()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);
        clock.Advance(TimeSpan.FromDays(1));
        town.Harvest(farm.Id);

        Assert.Throws<InvalidOperationException>(() => town.Harvest(farm.Id));
        Assert.Equal(25, town.Gold);
    }

    [Fact]
    public void MissedDays_DontPileUp()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);

        clock.Advance(TimeSpan.FromDays(5));
        town.Harvest(farm.Id);

        Assert.False(town.IsHarvestReady(farm.Id));   // one harvest, not five
    }

    [Fact]
    public void Harvest_UsesTheCurrentLevel()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);    // 50 → 20
        var quest = town.AddQuest("Big job", QuestSize.Big);
        town.CompleteQuest(quest.Id);                         // 20 → 70
        town.UpgradeBuilding(farm.Id);                        // 70 → 25, level 2
        clock.Advance(TimeSpan.FromDays(1));

        Assert.Equal(8, town.Harvest(farm.Id));
    }

    [Fact]
    public void Harvest_OnABuildingThatDoesntProduce_Throws()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var quest = town.AddQuest("Big job", QuestSize.Big);
        town.CompleteQuest(quest.Id);                         // 50 → 100
        var tavern = town.Build(BuildingType.Tavern, Middle);
        clock.Advance(TimeSpan.FromDays(1));

        Assert.False(town.IsHarvestReady(tavern.Id));
        Assert.Throws<InvalidOperationException>(() => town.Harvest(tavern.Id));
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsTheLastHarvestDay()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);
        clock.Advance(TimeSpan.FromDays(1));
        town.Harvest(farm.Id);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.False(loaded.IsHarvestReady(farm.Id));   // still harvested today
        clock.Advance(TimeSpan.FromDays(1));
        Assert.True(loaded.IsHarvestReady(farm.Id));    // ready again tomorrow
    }

    [Fact]
    public void OldSave_FarmWithoutHarvestDay_IsReadyRightAway()
    {
        var clock = CreateClock();
        var town = CreateTown(clock);
        var farm = town.Build(BuildingType.Farm, Middle);

        // Pretend this came from a version 5 save, which had no harvest day.
        var snapshot = town.ToSnapshot();
        var oldBuildings = snapshot.Buildings.Select(b => b with { LastHarvest = null }).ToList();
        var oldSave = snapshot with { Version = 5, Buildings = oldBuildings };

        var loaded = Town.FromSnapshot(oldSave, clock);

        Assert.True(loaded.IsHarvestReady(farm.Id));
    }
}