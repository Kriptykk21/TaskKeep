using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Map;

public class PondTests
{
    private static readonly GridPosition Middle = new(3, 3);
    private static readonly GridPosition OldPond = new(0, 7);   // the pond that is always there

    // A new town has 50 gold: enough for 5 pond tiles.
    private static Town CreateTown() =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King),
            new FakeTimeProvider(new DateTimeOffset(2026, 7, 10, 12, 0, 0, TimeSpan.Zero)));

    // Houses and a lake of 2 × 2 tiles in the middle.
    private static Town CreateTownWithLake()
    {
        var town = Town.FromSnapshot(CreateTown().ToSnapshot() with { Gold = 1000 });
        foreach (var tile in new GridPosition[] { new(3, 3), new(4, 3), new(3, 4), new(4, 4) }) town.BuildPond(tile);
        foreach (var tile in new GridPosition[] { new(2, 1), new(5, 1), new(1, 3), new(2, 6) }) town.Build(BuildingType.Farm, tile);
        return town;
    }

    // Runs the town for a while and looks at it after every step.
    private static void Live(Town town, DayPhase phase, bool swimming, Action<Townsfolk> look, int steps = 400)
    {
        var folk = new Townsfolk(new Random(42));
        for (int i = 0; i < steps; i++)
        {
            folk.Step(town, phase, swimming);
            look(folk);
        }
    }

    // ---------- Digging ----------

    [Fact]
    public void BuildPond_CostsGold_AndRemovingGivesItBack()
    {
        var town = CreateTown();

        town.BuildPond(Middle);
        Assert.True(town.IsWater(Middle));
        Assert.False(town.CanPlaceAt(Middle));
        Assert.Equal(Town.StartingGold - Town.PondCost, town.Gold);

        town.RemovePond(Middle);
        Assert.False(town.IsWater(Middle));
        Assert.True(town.CanPlaceAt(Middle));
        Assert.Equal(Town.StartingGold, town.Gold);
    }

    [Fact]
    public void TheOldPond_IsWater_ButCantBeRemoved()
    {
        var town = CreateTown();

        Assert.True(town.IsWater(OldPond));
        Assert.Throws<InvalidOperationException>(() => town.RemovePond(OldPond));
    }

    [Fact]
    public void BuildPond_OnSomethingElse_OrWithoutGold_Throws()
    {
        var town = CreateTown();
        town.BuildRoad(Middle);

        Assert.Throws<InvalidOperationException>(() => town.BuildPond(Middle));
        Assert.Throws<InvalidOperationException>(() => town.BuildPond(town.Obstacles.First().Position));

        foreach (var tile in town.FreePositions().Take(4).ToList()) town.BuildPond(tile);
        Assert.Throws<InvalidOperationException>(() => town.BuildPond(town.FreePositions().First()));
    }

    [Fact]
    public void Save_KeepsPonds_AndOldSavesHaveNone()
    {
        var town = CreateTown();
        town.BuildPond(Middle);

        Assert.Equal(Middle, Assert.Single(Backup.Read(Backup.Write(town)).Ponds));
        Assert.Empty(Town.FromSnapshot(town.ToSnapshot() with { Version = 17, Ponds = null }).Ponds);
    }

    // ---------- Fishing ----------

    [Fact]
    public void Villagers_Fish_NextToTheWater_AndCatchSomething()
    {
        var town = CreateTownWithLake();
        bool fished = false, caught = false;

        Live(town, DayPhase.Day, swimming: false, folk =>
        {
            foreach (var villager in folk.Villagers)
            {
                caught |= villager.Activity == VillagerActivity.Caught;

                if (villager.FishingSpot is GridPosition spot)
                {
                    fished = true;
                    Assert.True(town.IsWater(spot));
                    Assert.False(town.IsWater(villager.Position));
                    Assert.Equal(1, Math.Abs(spot.X - villager.Position.X) + Math.Abs(spot.Y - villager.Position.Y));
                }
            }

            Assert.True(folk.Villagers.Count(v => v.FishingSpot is not null) <= Townsfolk.MaxFishing);
        });

        Assert.True(fished);
        Assert.True(caught);
    }

    [Fact]
    public void AtNight_NobodyFishesOrSwims()
    {
        Live(CreateTownWithLake(), DayPhase.Night, swimming: false, folk =>
            Assert.All(folk.Villagers, v => Assert.Equal(VillagerActivity.Strolling, v.Activity)));
    }

    // ---------- Swimming ----------

    [Theory]
    [InlineData(5, 12, false)]
    [InlineData(6, 12, true)]
    [InlineData(8, 17, true)]
    [InlineData(8, 20, false)]    // too late in the evening
    [InlineData(9, 12, false)]
    [InlineData(12, 12, false)]
    public void SwimmingTime_IsOnSummerDays(int month, int hour, bool expected)
    {
        Assert.Equal(expected, DayCycle.IsSwimmingTime(new DateTime(2026, month, 15, hour, 0, 0)));
    }

    [Fact]
    public void Villagers_OnlySwim_WhenItIsTheSeason()
    {
        var town = CreateTownWithLake();

        Live(town, DayPhase.Day, swimming: false, folk =>
            Assert.All(folk.Villagers, v => Assert.False(town.IsWater(v.Position))));

        bool swam = false;
        Live(town, DayPhase.Day, swimming: true, folk =>
        {
            swam |= folk.Villagers.Any(v => town.IsWater(v.Position));
            Assert.All(folk.Villagers.Where(v => town.IsWater(v.Position)),
                v => Assert.Equal(VillagerActivity.Swimming, v.Activity));
            Assert.True(folk.Villagers.Count(v => town.IsWater(v.Position)) <= Townsfolk.MaxSwimming);
        });
        Assert.True(swam);
    }

    [Fact]
    public void Swimmers_ComeOut_WhenTheDayEnds()
    {
        var town = CreateTownWithLake();
        var folk = new Townsfolk(new Random(42));
        while (!folk.Villagers.Any(v => town.IsWater(v.Position))) folk.Step(town, DayPhase.Day, swimming: true);

        for (int i = 0; i < 30; i++) folk.Step(town, DayPhase.Dusk, swimming: false);

        Assert.All(folk.Villagers, v => Assert.False(town.IsWater(v.Position)));
    }

    [Fact]
    public void FillingUpThePond_WhileSomebodySwims_IsNoProblem()
    {
        var town = CreateTownWithLake();
        var folk = new Townsfolk(new Random(42));
        while (!folk.Villagers.Any(v => town.IsWater(v.Position))) folk.Step(town, DayPhase.Day, swimming: true);

        foreach (var tile in town.Ponds.ToList()) town.RemovePond(tile);
        for (int i = 0; i < 10; i++) folk.Step(town, DayPhase.Day, swimming: true);

        Assert.All(folk.Villagers.Where(v => v.Activity == VillagerActivity.Swimming),
            v => Assert.True(town.IsWater(v.Position)));
    }
}
