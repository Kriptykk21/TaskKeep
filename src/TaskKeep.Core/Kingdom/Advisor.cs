using TaskKeep.Core.Buildings;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Kingdom;

/// <summary>What the advisor can tell you about in the morning report.</summary>
public enum AdvisorTopic
{
    HarvestReady,       // farms have gold waiting
    StreakAtRisk,       // a habit with a streak isn't done yet today
    DeadlineToday,      // quests that must be done today
    AchievementsToClaim,// achievements waiting at the Castle
    MarketDeals,        // the Market has today's deals and none are bought
    FocusWaiting,       // a focus session is running or waiting for the next round
    EmptyBoard,         // no quests on the board
    NoBuildings         // a brand new town
}

/// <summary>One line of the morning report. The app turns it into words.</summary>
/// <param name="Topic">What it's about.</param>
/// <param name="Count">How many (farms, quests, achievements, …).</param>
/// <param name="Name">A habit or quest title, when the note is about one thing.</param>
/// <param name="Number">An extra number, e.g. the streak length or the gold waiting.</param>
public record AdvisorNote(AdvisorTopic Topic, int Count = 0, string? Name = null, int Number = 0);

/// <summary>
/// The royal advisor: greets the ruler once a day and reports what needs attention.
/// Only facts live here (testable); the words are chosen by the app.
/// </summary>
public static class Advisor
{
    // At most this many notes, so the greeting stays short. The most important come first.
    public const int MaxNotes = 4;

    public static IReadOnlyList<AdvisorNote> Report(Town town)
    {
        var today = town.Now.Date;
        var notes = new List<AdvisorNote>();

        // 1. Deadlines today: the most urgent.
        var dueToday = town.ActiveQuests.Where(q => q.DueAt?.Date == today).ToList();
        if (dueToday.Count > 0)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.DeadlineToday, dueToday.Count,
                dueToday.Count == 1 ? dueToday[0].Title : null));
        }

        // 2. The longest streak that would break if today is skipped.
        var atRisk = town.Habits
            .Where(h => h.IsPlannedOn(today) && !h.IsDoneOn(today) && h.CurrentStreak(today) > 0)
            .OrderByDescending(h => h.CurrentStreak(today))
            .FirstOrDefault();
        if (atRisk is not null)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.StreakAtRisk, 1, atRisk.Title, atRisk.CurrentStreak(today)));
        }

        // 3. Gold waiting on the farms.
        var harvests = town.ReadyHarvests.ToList();
        if (harvests.Count > 0)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.HarvestReady, harvests.Count,
                Number: harvests.Sum(town.HarvestAmountOf)));
        }

        // 4. Achievements to claim.
        if (town.ClaimableCount > 0)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.AchievementsToClaim, town.ClaimableCount));
        }

        // 5. A focus session left waiting.
        if (town.Focus is not null)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.FocusWaiting, 1, town.Focus.Label));
        }

        // 6. Today's deals.
        int deals = town.TodaysDeals.Count;
        if (deals > 0 && !Enumerable.Range(0, deals).Any(town.IsDealBought))
        {
            notes.Add(new AdvisorNote(AdvisorTopic.MarketDeals, deals));
        }

        // 7. Getting started.
        if (town.Buildings.Count == 0)
        {
            notes.Add(new AdvisorNote(AdvisorTopic.NoBuildings));
        }
        else if (!town.ActiveQuests.Any())
        {
            notes.Add(new AdvisorNote(AdvisorTopic.EmptyBoard));
        }

        return notes.Take(MaxNotes).ToList();
    }
}