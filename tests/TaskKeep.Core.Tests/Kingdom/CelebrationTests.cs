using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Kingdom;

public class CelebrationTests
{
    private static Town CreateTown() =>
        new("Emberhold", new Ruler("Misi", RulerTitle.King),
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero)));

    private static void CompleteAQuest(Town town)
    {
        var quest = town.AddQuest("Job", QuestSize.Small);
        town.CompleteQuest(quest.Id);
    }

    [Fact]
    public void NewTown_HasNothingToCelebrate()
    {
        var town = CreateTown();

        Assert.Empty(town.TakeNewAchievements());
    }

    [Fact]
    public void ReachedAchievement_IsReturnedOnce()
    {
        var town = CreateTown();
        CompleteAQuest(town);

        Assert.Equal(new[] { Achievement.FirstSteps }, town.TakeNewAchievements().ToArray());
        Assert.Empty(town.TakeNewAchievements());   // the second time it's not new anymore
    }

    [Fact]
    public void SaveAndLoad_RemembersWhatWasCelebrated()
    {
        var town = CreateTown();
        CompleteAQuest(town);
        town.TakeNewAchievements();

        var loaded = Town.FromSnapshot(town.ToSnapshot());

        Assert.Empty(loaded.TakeNewAchievements());
    }

    [Fact]
    public void NotYetCelebrated_IsStillNewAfterLoading()
    {
        var town = CreateTown();
        CompleteAQuest(town);   // reached, but the app didn't celebrate it yet

        var loaded = Town.FromSnapshot(town.ToSnapshot());

        Assert.Equal(new[] { Achievement.FirstSteps }, loaded.TakeNewAchievements().ToArray());
    }

    [Fact]
    public void OldSave_DoesNotCelebrateOldAchievements()
    {
        var town = CreateTown();
        CompleteAQuest(town);
        var oldSave = town.ToSnapshot() with { Version = 12, Announced = null };

        var loaded = Town.FromSnapshot(oldSave);

        Assert.Empty(loaded.TakeNewAchievements());
    }
}