using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;

namespace TaskKeep.Core.Tests.Kingdom;

public class TownsfolkTests
{
    private static Town CreateTown() =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King),
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero)));

    private static Town CreateTownWithTavern()
    {
        var town = CreateTown();
        town.Build(BuildingType.Tavern, town.FindFreePositionNearCenter()!.Value);
        return town;
    }

    // A fixed seed: the "random" walk is the same in every test run.
    private static Townsfolk CreateFolk() => new(new Random(42));

    // ---------- Day and night ----------

    [Theory]
    [InlineData(4, DayPhase.Night)]
    [InlineData(5, DayPhase.Dawn)]
    [InlineData(8, DayPhase.Day)]
    [InlineData(17, DayPhase.Day)]
    [InlineData(18, DayPhase.Dusk)]
    [InlineData(21, DayPhase.Night)]
    public void PhaseAt_FollowsTheClock(int hour, DayPhase expected)
    {
        Assert.Equal(expected, DayCycle.PhaseAt(new DateTime(2026, 12, 28, hour, 0, 0)));
    }

    // ---------- How many ----------

    [Fact]
    public void EmptyTown_HasNoVillagers()
    {
        var folk = CreateFolk();

        folk.Step(CreateTown(), DayPhase.Day);

        Assert.Empty(folk.Villagers);
    }

    [Fact]
    public void VillagersCome_OnceThereIsABuilding()
    {
        var town = CreateTownWithTavern();
        var folk = CreateFolk();

        for (int i = 0; i < 5; i++) folk.Step(town, DayPhase.Day);

        Assert.Equal(2, folk.Villagers.Count);
    }

    [Fact]
    public void AtNight_MostGoHome()
    {
        var town = CreateTownWithTavern();
        var folk = CreateFolk();
        for (int i = 0; i < 5; i++) folk.Step(town, DayPhase.Day);

        folk.Step(town, DayPhase.Night);

        Assert.Single(folk.Villagers);
    }

    // ---------- Walking ----------

    [Fact]
    public void Villagers_OnlyWalkOnFreeTiles_OneStepAtATime()
    {
        var town = CreateTownWithTavern();
        var folk = CreateFolk();

        for (int i = 0; i < 300; i++)
        {
            folk.Step(town, DayPhase.Day);

            foreach (var villager in folk.Villagers)
            {
                int distance = Math.Abs(villager.Position.X - villager.Previous.X)
                             + Math.Abs(villager.Position.Y - villager.Previous.Y);

                Assert.True(town.CanPlaceAt(villager.Position));
                Assert.True(distance <= 1);
            }
        }
    }

    [Fact]
    public void Villagers_NeverShareATile()
    {
        var town = CreateTownWithTavern();
        var folk = CreateFolk();

        for (int i = 0; i < 300; i++)
        {
            folk.Step(town, DayPhase.Day);
            var positions = folk.Villagers.Select(v => v.Position).ToList();
            Assert.Equal(positions.Count, positions.Distinct().Count());
        }
    }

    [Fact]
    public void Villager_StepsAside_WhenSomethingIsBuiltOnTheirTile()
    {
        var town = CreateTownWithTavern();
        var folk = CreateFolk();
        folk.Step(town, DayPhase.Day);
        var tavern = town.Buildings[0];

        town.MoveBuilding(tavern.Id, folk.Villagers[0].Position);
        folk.Step(town, DayPhase.Day);

        Assert.All(folk.Villagers, v => Assert.NotEqual(tavern.Position, v.Position));
    }
}