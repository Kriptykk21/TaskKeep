using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Kingdom;

public class AvatarTests
{
    private static Town CreateTown(RulerTitle title = RulerTitle.King) => new("Emberhold", new Ruler("Misi", title));

    [Theory]
    [InlineData(RulerTitle.King)]
    [InlineData(RulerTitle.Queen)]
    [InlineData(RulerTitle.Monarch)]
    public void NewTown_StartsWithALookForItsTitle(RulerTitle title)
    {
        Assert.Equal(Avatar.DefaultFor(title), CreateTown(title).Avatar);
        Assert.True(Avatar.DefaultFor(title).Hat > 0);   // rulers wear something on their head
    }

    [Fact]
    public void Save_KeepsTheAvatar_AndOldSavesGetTheDefault()
    {
        var town = CreateTown(RulerTitle.Queen);
        var look = new Avatar { Skin = 5, Hair = 7, HairColour = 3, Beard = 1, Outfit = 3, Colour = 6, Hat = 4, Cape = 8, Glasses = true };
        town.ChangeAvatar(look);

        Assert.Equal(look, Backup.Read(Backup.Write(town)).Avatar);

        var old = Town.FromSnapshot(town.ToSnapshot() with { Version = 21, Avatar = null });
        Assert.Equal(Avatar.DefaultFor(RulerTitle.Queen), old.Avatar);
    }

    [Fact]
    public void ChoicesThatDontExist_BecomeTheFirstOne()
    {
        var town = CreateTown();

        town.ChangeAvatar(new Avatar { Skin = 99, Hat = -1, Cape = Avatar.Capes, Hair = 2 });

        Assert.Equal(new Avatar { Hair = 2 }, town.Avatar);
    }

    [Fact]
    public void Random_OnlyMakesValidAvatars()
    {
        var random = new Random(42);

        for (int i = 0; i < 200; i++)
        {
            var avatar = Avatar.Random(random);
            Assert.Equal(avatar, Avatar.FromSnapshot(avatar.ToSnapshot()));
        }
    }

    // ---------- The ruler walks through the town ----------

    [Fact]
    public void Ruler_IsThere_EvenInAnEmptyTownAtNight()
    {
        var town = CreateTown();
        var folk = new Townsfolk(new Random(42), withRuler: true);

        folk.Step(town, DayPhase.Night);

        Assert.NotNull(folk.Ruler);
        Assert.Empty(folk.Villagers);
        Assert.Equal(folk.Ruler, Assert.Single(folk.Everyone));
    }

    [Fact]
    public void Ruler_NeverSharesATileWithAVillager()
    {
        var town = SampleTown.Create();
        var folk = new Townsfolk(new Random(42), withRuler: true);

        for (int i = 0; i < 300; i++)
        {
            folk.Step(town, DayPhase.Day, swimming: true);
            var positions = folk.Everyone.Select(v => v.Position).ToList();
            Assert.Equal(positions.Count, positions.Distinct().Count());
        }
    }

    [Fact]
    public void Ruler_StepsAside_WhenSomethingIsBuiltOnTheirTile()
    {
        var town = CreateTown();
        var folk = new Townsfolk(new Random(42), withRuler: true);
        folk.Step(town, DayPhase.Day);
        town.Build(BuildingType.Farm, folk.Ruler!.Position);

        folk.Step(town, DayPhase.Day);

        Assert.True(town.CanPlaceAt(folk.Ruler!.Position));
    }

    // ---------- The sample town ----------

    [Fact]
    public void SampleTown_IsComplete()
    {
        var town = SampleTown.Create();

        Assert.Equal(12, town.Map.Size);
        Assert.All(Enum.GetValues<BuildingType>(), type => Assert.True(town.CountOf(type) > 0));
        Assert.True(town.Roads.Count >= 30);
        Assert.Equal(7, town.Ponds.Count);
        Assert.NotEmpty(town.ActiveQuests);
        Assert.NotEmpty(town.ReadyHarvests);
        Assert.Empty(town.TakeNewAchievements());   // nothing pops up
        Assert.All(town.Habits, h => Assert.True(town.HabitStreak(h.Id) > 0));
    }
}
