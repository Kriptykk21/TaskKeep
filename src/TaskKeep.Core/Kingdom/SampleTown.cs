using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Kingdom;

/// <summary>
/// A finished town for visitors, so they see in a few seconds what TaskKeep can become.
/// It is made like a loaded save, with dates around today, so harvests and habits are ready to try.
/// </summary>
public static class SampleTown
{
    private const int Size = 12;

    // The town plan, seen from above. X goes to the right, Y goes down. Every sign is one tile:
    //   # road   ~ pond   h house   t tree   b bush   r rock   . grass
    //   C Castle  T Tavern  B Blacksmith  M Market  L Library  F Farm  K Bank
    private static readonly string[] Plan =
    {
        "tb.t..r...tt",
        "t..T.h.K.h.t",
        ".##########.",
        ".h#h.##.h#h.",
        "B.#.C##~~#..",
        ".h#..##~~#F.",
        "M.####~~~#..",
        ".h#L.#hb.#h.",
        ".##########t",
        "..h.F.h.h..t",
        "t..b.....t.r",
        "tt.r.t..b.tt"
    };

    public static Town Create(TimeProvider? timeProvider = null)
    {
        var time = timeProvider ?? TimeProvider.System;
        return Town.FromSnapshot(CreateSnapshot(time.GetLocalNow().DateTime), time);
    }

    private static TownSnapshot CreateSnapshot(DateTime now)
    {
        var today = now.Date;
        var buildings = new List<BuildingSnapshot>();
        var obstacles = new List<ObstacleSnapshot>();
        var roads = new List<RoadSnapshot>();
        var ponds = new List<PondSnapshot>();
        int houses = 0;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                switch (Plan[y][x])
                {
                    case '#': roads.Add(new RoadSnapshot(x, y)); break;
                    case '~': ponds.Add(new PondSnapshot(x, y)); break;
                    case 't': AddObstacle(ObstacleKind.Tree, x, y); break;
                    case 'b': AddObstacle(ObstacleKind.Bush, x, y); break;
                    case 'r': AddObstacle(ObstacleKind.Rock, x, y); break;
                    case 'h':
                        AddBuilding(BuildingType.House, 1, x, y, turned: houses % 2 == 1, look: houses);
                        houses++;
                        break;
                    case 'C': AddBuilding(BuildingType.Castle, 5, x, y); break;
                    case 'T': AddBuilding(BuildingType.Tavern, 5, x, y); break;
                    case 'B': AddBuilding(BuildingType.Blacksmith, 5, x, y, turned: true); break;
                    case 'M': AddBuilding(BuildingType.Market, 5, x, y); break;
                    case 'L': AddBuilding(BuildingType.Library, 4, x, y); break;
                    case 'K': AddBuilding(BuildingType.Bank, 4, x, y, turned: true); break;
                    case 'F': AddBuilding(BuildingType.Farm, y == 5 ? 5 : 4, x, y); break;
                }
            }
        }

        void AddBuilding(BuildingType type, int level, int x, int y, bool turned = false, int look = 0) =>
            buildings.Add(new BuildingSnapshot(type, level, Guid.NewGuid(), x, y,
                type == BuildingType.Farm ? today.AddDays(-1) : null, turned, look % Building.HouseLooks));

        void AddObstacle(ObstacleKind kind, int x, int y) =>
            obstacles.Add(new ObstacleSnapshot(Guid.NewGuid(), kind, x, y, x * 5 + y * 3));

        return new TownSnapshot(
            TownSnapshot.CurrentVersion, "Emberhold", "Rowan", RulerTitle.Monarch, Gold: 640,
            CreateQuests(now), buildings, obstacles, CreateHabits(today),
            Perks: new List<Perk> { Perk.ExtraHands, Perk.BetterPlows },
            ObstaclesCleared: 23, HarvestsCollected: 41, BestHabitStreak: 12,
            Claimed: new List<Achievement> { Achievement.FirstSteps, Achievement.Builder, Achievement.Lakekeeper },
            ChosenTitle: Achievement.Builder,
            PomodorosCompleted: 18, FocusMinutesTotal: 450,
            // Nothing pops up by itself: visitors want to look around first.
            Announced: Enum.GetValues<Achievement>().ToList(),
            LastGreeting: today,
            Roads: roads, RoadLevel: 4, LandSize: Size, Ponds: ponds,
            Bank: new BankSnapshot(today, 5, 2, 1),
            Avatar: Avatar.DefaultFor(RulerTitle.Monarch).ToSnapshot());
    }

    private static List<QuestSnapshot> CreateQuests(DateTime now)
    {
        QuestSnapshot Active(string title, QuestSize size, DateTime? dueAt = null, params (string Title, bool Done)[] steps) =>
            new(Guid.NewGuid(), title, size, now.AddDays(-1), false, null, 0, DueAt: dueAt,
                Steps: steps.Length == 0 ? null : steps.Select(s => new QuestStepSnapshot(s.Title, s.Done)).ToList());

        QuestSnapshot Done(string title, QuestSize size, int daysAgo) =>
            new(Guid.NewGuid(), title, size, now.AddDays(-daysAgo - 1), true, now.Date.AddDays(-daysAgo).AddHours(17),
                size switch { QuestSize.Small => 10, QuestSize.Medium => 25, _ => 50 });

        return new List<QuestSnapshot>
        {
            Active("Clean the flat", QuestSize.Big, null, ("Kitchen", true), ("Bathroom", true), ("Vacuum the floor", false), ("Windows", false)),
            Active("Send the parcel", QuestSize.Small, now.Date.AddDays(2).AddHours(18)),
            Active("Read 20 pages", QuestSize.Medium),
            Active("Call grandma", QuestSize.Small),
            Done("Plan the week", QuestSize.Small, 3),
            Done("Learn a new song", QuestSize.Medium, 2),
            Done("Fix the bike", QuestSize.Big, 2),
            Done("Water the plants", QuestSize.Small, 1),
            Done("Bake bread", QuestSize.Medium, 1)
        };
    }

    private static List<HabitSnapshot> CreateHabits(DateTime today)
    {
        // The last planned day before today, so the streak is still alive.
        DateTime LastTime(WeekDays days)
        {
            var day = today.AddDays(-1);
            while (!days.Includes(day)) day = day.AddDays(-1);
            return day;
        }

        HabitSnapshot Create(string title, QuestSize size, WeekDays days, int streak) =>
            new(Guid.NewGuid(), title, size, today.AddDays(-30), LastTime(days), 10, streak, streak, (int)days);

        return new List<HabitSnapshot>
        {
            Create("Drink enough water", QuestSize.Small, WeekDays.All, 12),
            Create("Go for a run", QuestSize.Medium, WeekDays.Monday | WeekDays.Wednesday | WeekDays.Friday, 6)
        };
    }
}
