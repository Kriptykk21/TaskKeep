using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Quests;

public class FocusTests
{
    private static readonly GridPosition LibrarySpot = new(4, 4);

    private static FakeTimeProvider CreateClock() =>
        new(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));

    // A town with a level-1 Library (one Big and one Medium quest pay for it).
    private static Town CreateTownWithLibrary(FakeTimeProvider clock)
    {
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King), clock);
        foreach (var size in new[] { QuestSize.Big, QuestSize.Medium })
        {
            var quest = town.AddQuest("Job", size);
            town.CompleteQuest(quest.Id);            // 50 + 50 + 25 = 125
        }
        town.Build(BuildingType.Library, LibrarySpot); // 125 − 70 = 55
        return town;
    }

    private static void Wait(FakeTimeProvider clock, int minutes) =>
        clock.Advance(TimeSpan.FromMinutes(minutes));

    // ---------- Starting ----------

    [Fact]
    public void WithoutLibrary_FocusIsLocked()
    {
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King));

        Assert.Equal(0, town.LibraryLevel);
        Assert.Throws<InvalidOperationException>(() => town.StartFocus(FocusPreset.Classic));
    }

    [Fact]
    public void LevelOneLibrary_AllowsOnlyClassic()
    {
        var town = CreateTownWithLibrary(CreateClock());

        Assert.True(town.CanUsePreset(FocusPreset.Classic));
        Assert.False(town.CanUsePreset(FocusPreset.Quick));
        Assert.Throws<InvalidOperationException>(() => town.StartFocus(FocusPreset.Deep));
    }

    [Theory]
    [InlineData(FocusPreset.Classic, 25, 5, 15)]
    [InlineData(FocusPreset.Quick, 15, 3, 10)]
    [InlineData(FocusPreset.Deep, 50, 10, 20)]
    [InlineData(FocusPreset.Marathon, 90, 20, 30)]
    public void Presets_HaveTheirLengths(FocusPreset preset, int focus, int shortBreak, int longBreak)
    {
        Assert.Equal((focus, shortBreak, longBreak), FocusPresets.Lengths(preset));
    }

    [Fact]
    public void StartFocus_OnAQuest_UsesItsTitle()
    {
        var town = CreateTownWithLibrary(CreateClock());
        var quest = town.AddQuest("Write the essay", QuestSize.Big);

        var session = town.StartFocus(FocusPreset.Classic, questId: quest.Id);

        Assert.Equal("Write the essay", session.Label);
        Assert.Equal(FocusPhase.Focus, session.Phase);
    }

    [Fact]
    public void StartFocus_OnAnUnknownQuest_Throws()
    {
        var town = CreateTownWithLibrary(CreateClock());

        Assert.Throws<ArgumentException>(() => town.StartFocus(FocusPreset.Classic, questId: Guid.NewGuid()));
    }

    // ---------- The rhythm ----------

    [Fact]
    public void AfterFocus_ComesABreak_ThenReady()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);

        Wait(clock, 25);
        Assert.Equal(new[] { FocusPhase.Focus }, town.UpdateFocus().ToArray());
        Assert.Equal(FocusPhase.Break, town.Focus!.Phase);

        Wait(clock, 5);
        town.UpdateFocus();
        Assert.Equal(FocusPhase.Ready, town.Focus.Phase);
        Assert.Equal(1, town.PomodorosCompleted);
        Assert.Equal(25, town.FocusMinutesTotal);
    }

    [Fact]
    public void EveryFourthRound_GetsALongBreak()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);

        for (int round = 1; round <= 3; round++)
        {
            Wait(clock, 25 + 5);
            town.UpdateFocus();
            town.StartNextFocusRound();
        }

        Wait(clock, 25);
        town.UpdateFocus();

        Assert.Equal(FocusPhase.LongBreak, town.Focus!.Phase);
        Assert.Equal(TimeSpan.FromMinutes(15), town.Focus.Remaining(town.Now));
    }

    [Fact]
    public void ClosedApp_CatchesUp_WhenOpenedAgain()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);

        Wait(clock, 120);   // the phone was locked for two hours
        var ended = town.UpdateFocus();

        Assert.Equal(new[] { FocusPhase.Focus, FocusPhase.Break }, ended.ToArray());
        Assert.Equal(FocusPhase.Ready, town.Focus!.Phase);   // it waits for you, it doesn't run on
        Assert.Equal(1, town.PomodorosCompleted);
    }

    [Fact]
    public void Pause_StopsTheClock()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);

        Wait(clock, 10);
        town.PauseFocus();
        Wait(clock, 60);
        town.UpdateFocus();

        Assert.Equal(FocusPhase.Focus, town.Focus!.Phase);
        Assert.Equal(TimeSpan.FromMinutes(15), town.Focus.Remaining(town.Now));

        town.ResumeFocus();
        Wait(clock, 15);
        town.UpdateFocus();
        Assert.Equal(FocusPhase.Break, town.Focus.Phase);
    }

    [Fact]
    public void StartNextRound_BeforeTheBreakEnds_Throws()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);
        Wait(clock, 25);

        Assert.Throws<InvalidOperationException>(() => town.StartNextFocusRound());
    }

    [Fact]
    public void StopFocus_EndsTheSession_ButKeepsFinishedRounds()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);
        Wait(clock, 26);

        town.StopFocus();

        Assert.Null(town.Focus);
        Assert.Equal(1, town.PomodorosCompleted);
    }

    [Fact]
    public void FocusRounds_CountForTheFocusedAchievement()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);

        for (int round = 0; round < 10; round++)
        {
            Wait(clock, 25);                                              // focus
            town.UpdateFocus();
            Wait(clock, town.Focus!.Phase == FocusPhase.LongBreak ? 15 : 5); // short or long break
            town.UpdateFocus();
            town.StartNextFocusRound();
        }

        Assert.True(town.IsAchieved(Achievement.Focused));
    }

    // ---------- Saving ----------

    [Fact]
    public void SaveAndLoad_KeepsTheRunningSession()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        town.StartFocus(FocusPreset.Classic);
        Wait(clock, 10);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), clock);

        Assert.NotNull(loaded.Focus);
        Assert.Equal(TimeSpan.FromMinutes(15), loaded.Focus!.Remaining(loaded.Now));
    }

    [Fact]
    public void OldSave_HasNoSession()
    {
        var clock = CreateClock();
        var town = CreateTownWithLibrary(clock);
        var oldSave = town.ToSnapshot() with { Version = 11, Focus = null, PomodorosCompleted = 0 };

        var loaded = Town.FromSnapshot(oldSave, clock);

        Assert.Null(loaded.Focus);
        Assert.Equal(0, loaded.PomodorosCompleted);
    }
}