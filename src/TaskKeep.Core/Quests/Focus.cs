using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Quests;

/// <summary>Which part of a Pomodoro round a focus session is in.</summary>
public enum FocusPhase
{
    Focus,      // working
    Break,      // short break
    LongBreak,  // long break after every 4th round
    Ready       // waiting for the player to start the next round
}

/// <summary>The lengths a focus session can use. Better Libraries unlock more of them.</summary>
public enum FocusPreset
{
    Classic,    // 25 / 5 / 15
    Quick,      // 15 / 3 / 10
    Deep,       // 50 / 10 / 20
    Marathon,   // 90 / 20 / 30
    Custom      // the player picks the minutes
}

/// <summary>The rules of the focus presets: lengths and the Library level they need.</summary>
public static class FocusPresets
{
    public const int RoundsBeforeLongBreak = 4;
    public const int MinMinutes = 1;
    public const int MaxMinutes = 180;

    public static int RequiredLevel(FocusPreset preset) => preset switch
    {
        FocusPreset.Classic => 1,
        FocusPreset.Quick => 2,
        FocusPreset.Deep => 3,
        FocusPreset.Marathon => 4,
        FocusPreset.Custom => 5,
        _ => int.MaxValue
    };

    // (focus, short break, long break) in minutes. Custom has no fixed lengths.
    public static (int Focus, int Break, int LongBreak) Lengths(FocusPreset preset) => preset switch
    {
        FocusPreset.Classic => (25, 5, 15),
        FocusPreset.Quick => (15, 3, 10),
        FocusPreset.Deep => (50, 10, 20),
        FocusPreset.Marathon => (90, 20, 30),
        _ => (25, 5, 15)
    };
}

/// <summary>
/// One running Pomodoro session. It doesn't count seconds: it remembers when the current phase
/// started (and how long it was paused), and works out the rest from "now". That way it stays
/// right even when the app was closed or the phone was locked.
/// </summary>
public class FocusSession
{
    public Guid? QuestId { get; private init; }
    public Guid? HabitId { get; private init; }
    public string Label { get; private init; } = "";
    public FocusPreset Preset { get; private init; }

    public int FocusMinutes { get; private init; }
    public int BreakMinutes { get; private init; }
    public int LongBreakMinutes { get; private init; }

    public FocusPhase Phase { get; private set; }
    public DateTime PhaseStartedAt { get; private set; }
    public DateTime? PausedAt { get; private set; }
    public TimeSpan PausedTotal { get; private set; }

    // Focus rounds finished in this session.
    public int RoundsDone { get; private set; }

    public bool IsPaused => PausedAt is not null;

    private FocusSession()
    {
    }

    internal static FocusSession Start(string label, FocusPreset preset, int focus, int shortBreak, int longBreak,
        DateTime now, Guid? questId = null, Guid? habitId = null) => new()
        {
            Label = label,
            Preset = preset,
            FocusMinutes = focus,
            BreakMinutes = shortBreak,
            LongBreakMinutes = longBreak,
            QuestId = questId,
            HabitId = habitId,
            Phase = FocusPhase.Focus,
            PhaseStartedAt = now
        };

    public TimeSpan PhaseLength => TimeSpan.FromMinutes(Phase switch
    {
        FocusPhase.Focus => FocusMinutes,
        FocusPhase.Break => BreakMinutes,
        FocusPhase.LongBreak => LongBreakMinutes,
        _ => 0
    });

    // How long the current phase has been running, not counting pauses.
    public TimeSpan Elapsed(DateTime now) => ((PausedAt ?? now) - PhaseStartedAt) - PausedTotal;

    public TimeSpan Remaining(DateTime now)
    {
        var left = PhaseLength - Elapsed(now);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    // 0.0 at the start of the phase, 1.0 at the end (for the progress ring).
    public double Progress(DateTime now) =>
        PhaseLength <= TimeSpan.Zero ? 1 : Math.Clamp(Elapsed(now) / PhaseLength, 0, 1);

    // ---------- Changed by the Town ----------

    internal void Pause(DateTime now)
    {
        if (!IsPaused && Phase != FocusPhase.Ready)
        {
            PausedAt = now;
        }
    }

    internal void Resume(DateTime now)
    {
        if (PausedAt is DateTime paused)
        {
            PausedTotal += now - paused;
            PausedAt = null;
        }
    }

    internal void StartNextRound(DateTime now)
    {
        if (Phase != FocusPhase.Ready)
        {
            throw new InvalidOperationException("The current round isn't over yet.");
        }

        Phase = FocusPhase.Focus;
        PhaseStartedAt = now;
        PausedTotal = TimeSpan.Zero;
        PausedAt = null;
    }

    // Moves on to the next phase(s) when their time is up, and returns the phases that ended.
    // Focus → break (by itself) → Ready (waits for the player). A long break after every 4th round.
    internal IReadOnlyList<FocusPhase> Advance(DateTime now)
    {
        var ended = new List<FocusPhase>();

        while (Phase != FocusPhase.Ready && !IsPaused && Elapsed(now) >= PhaseLength)
        {
            // The exact moment this phase ended, so a long-closed app catches up correctly.
            var endedAt = PhaseStartedAt + PausedTotal + PhaseLength;
            ended.Add(Phase);

            if (Phase == FocusPhase.Focus)
            {
                RoundsDone++;
                Phase = RoundsDone % FocusPresets.RoundsBeforeLongBreak == 0 ? FocusPhase.LongBreak : FocusPhase.Break;
            }
            else
            {
                Phase = FocusPhase.Ready;
            }

            PhaseStartedAt = endedAt;
            PausedTotal = TimeSpan.Zero;
        }

        return ended;
    }

    // ---------- Saving ----------

    public FocusSnapshot ToSnapshot() => new(
        QuestId, HabitId, Label, Preset, FocusMinutes, BreakMinutes, LongBreakMinutes,
        Phase, PhaseStartedAt, PausedAt, PausedTotal.Ticks, RoundsDone);

    public static FocusSession? FromSnapshot(FocusSnapshot? data)
    {
        if (data is null || data.FocusMinutes <= 0)
        {
            return null;
        }

        return new FocusSession
        {
            QuestId = data.QuestId,
            HabitId = data.HabitId,
            Label = data.Label ?? "",
            Preset = data.Preset,
            FocusMinutes = data.FocusMinutes,
            BreakMinutes = Math.Max(0, data.BreakMinutes),
            LongBreakMinutes = Math.Max(0, data.LongBreakMinutes),
            Phase = Enum.IsDefined(data.Phase) ? data.Phase : FocusPhase.Ready,
            PhaseStartedAt = data.PhaseStartedAt,
            PausedAt = data.PausedAt,
            PausedTotal = TimeSpan.FromTicks(Math.Max(0, data.PausedTicks)),
            RoundsDone = Math.Max(0, data.RoundsDone)
        };
    }
}