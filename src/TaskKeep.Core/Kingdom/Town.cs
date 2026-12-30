using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Kingdom;

public class Town
{
    public const int StartingGold = 50;

    // Each copy you already own of a type makes the next one 50% of the base price dearer.
    // Farms: 30 → 45 → 60 → 75 …
    public const double CopyCostStep = 0.5;

    // What one road tile costs. Removing it gives all of it back.
    public const int RoadCost = 5;

    // What one pond tile costs. Filling it up again gives all of it back.
    public const int PondCost = 10;

    // Better roads need at least this many buildings (houses don't count).
    public const int BuildingsForBetterRoads = 3;

    // Private lists: only the Town can change them.
    private readonly List<Quest> _quests = new();
    private readonly List<Building> _buildings = new();
    private readonly List<Obstacle> _obstacles = new();
    private readonly HashSet<GridPosition> _roads = new();
    private readonly HashSet<GridPosition> _ponds = new();
    private readonly List<Habit> _habits = new();
    private readonly HashSet<Perk> _perks = new();
    private readonly HashSet<Achievement> _claimed = new();
    private readonly HashSet<Achievement> _announced = new();
    private MarketState _market = new();
    private BankVault _bank = new();

    // The clock. Real time in the app, a fake clock in tests.
    private readonly TimeProvider _time;

    public string Name { get; }
    public Ruler Ruler { get; }

    // How the ruler looks. Can be changed at any time, for free.
    public Avatar Avatar { get; private set; }

    public void ChangeAvatar(Avatar avatar)
    {
        // Through the save format and back: that way only choices that exist can get in.
        Avatar = Avatar.FromSnapshot(avatar.ToSnapshot());
    }
    public int Gold { get; private set; }

    // The ground the buildings stand on.
    public TownMap Map { get; private set; } = TownMap.CreateDefault();

    // Read-only views for everyone else.
    public IReadOnlyList<Quest> Quests => _quests;
    public IReadOnlyList<Building> Buildings => _buildings;
    public IReadOnlyList<Obstacle> Obstacles => _obstacles;
    public IReadOnlyCollection<GridPosition> Roads => _roads;
    public IReadOnlyCollection<GridPosition> Ponds => _ponds;
    public IReadOnlyList<Habit> Habits => _habits;
    public IReadOnlyCollection<Perk> Perks => _perks;
    public IReadOnlyCollection<Achievement> Claimed => _claimed;

    // Market deals bought and boosts waiting (read-only from outside: only the Town changes it).
    public MarketState Market => _market;

    // Lifetime counts that can't be worked out from the lists (cleared obstacles are gone, for example).
    public int ObstaclesCleared { get; private set; }
    public int HarvestsCollected { get; private set; }
    public int BestHabitStreak { get; private set; }

    // Lifetime focus numbers (Pomodoro).
    public int PomodorosCompleted { get; private set; }
    public int FocusMinutesTotal { get; private set; }

    // The running focus session, or null.
    public FocusSession? Focus { get; private set; }

    // The day the advisor last greeted the ruler, or null if never.
    public DateTime? LastGreeting { get; private set; }

    // True on the first visit of a day: time for the advisor's morning greeting.
    public bool NeedsGreeting => LastGreeting is not DateTime last || last.Date < Today;

    // Called when the greeting is shown, so it only comes once a day.
    public void MarkGreeted()
    {
        LastGreeting = Today;
    }

    // The achievement whose title is shown in the banner, or null for none.
    public Achievement? ChosenTitle { get; private set; }

    public IEnumerable<Quest> ActiveQuests => _quests.Where(q => q.IsActive);
    public IEnumerable<Quest> CompletedQuests => _quests.Where(q => q.IsCompleted);
    public IEnumerable<Quest> FailedQuests => _quests.Where(q => q.IsFailed);

    // For example "Queen Aura of Emberhold", or with a title: "Queen Aura the Builder of Emberhold".
    public string FullTitle => ChosenTitle is Achievement title
        ? $"{Ruler.DisplayName} {Achievements.Title(title)} of {Name}"
        : $"{Ruler.DisplayName} of {Name}";

    private DateTime Today => _time.GetLocalNow().Date;

    // The town's "now" (real time in the app, the fake clock in tests). Used for quest timers.
    public DateTime Now => _time.GetLocalNow().DateTime;

    // A new town starts with the wild land: trees, bushes and rocks to clear.
    public Town(string name, Ruler ruler, TimeProvider? timeProvider = null)
        : this(name, ruler, timeProvider, addWilderness: true)
    {
    }

    // Private: loading a save uses this with addWilderness: false, because the save has its own.
    private Town(string name, Ruler ruler, TimeProvider? timeProvider, bool addWilderness)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A town needs a name.", nameof(name));
        }

        Name = name.Trim();
        Ruler = ruler ?? throw new ArgumentNullException(nameof(ruler));
        Avatar = Avatar.DefaultFor(Ruler.Title);
        Gold = StartingGold;
        _time = timeProvider ?? TimeProvider.System;

        // No buildings yet, but the land is wild.
        if (addWilderness)
        {
            AddWilderness();
        }
    }

    // ---------- Quests ----------

    // The picture is optional: it is shown on the quest's poster.
    // dueAt is optional too: a time limit. If it runs out before the quest is done, the quest fails.
    public Quest AddQuest(string title, QuestSize size, string? picture = null, DateTime? dueAt = null)
    {
        if (dueAt is DateTime due && due <= Now)
        {
            throw new ArgumentException("The time limit must be in the future.", nameof(dueAt));
        }

        var quest = new Quest(title, size, picture, dueAt);
        _quests.Add(quest);
        return quest;
    }

    public Quest GetQuest(Guid questId) =>
        _quests.FirstOrDefault(q => q.Id == questId)
        ?? throw new ArgumentException("No quest with this ID exists in this town.", nameof(questId));

    // Takes a quest off the board, for example because of a typo or because it isn't needed anymore.
    // Only active ones: what is done (or failed) is part of the story, and counts for achievements.
    public void RemoveQuest(Guid questId)
    {
        var quest = GetQuest(questId);

        if (!quest.IsActive)
        {
            throw new InvalidOperationException("Only quests that are still on the board can be taken down.");
        }

        _quests.Remove(quest);
    }

    // How many quests and habits of this size have given gold today. Both share the daily limits.
    public int RewardedToday(QuestSize size) => RewardedOn(size, Today);

    private int RewardedOn(QuestSize size, DateTime day) =>
        _quests.Count(q => q.Size == size && q.GoldEarned > 0 && q.CompletedAt?.Date == day) +
        _habits.Count(h => h.Size == size && h.LastGold > 0 && h.IsDoneOn(day));

    // How many quests of this size may give gold today: the normal limit plus a Market deal.
    public int DailyLimitFor(QuestSize size) => NormalLimitFor(size) + _market.ExtraRewardsOn(size, Today);

    // The limit of a normal day: the rules plus forge upgrades.
    private int NormalLimitFor(QuestSize size) => DailyLimits.For(size) + size switch
    {
        QuestSize.Small when HasPerk(Perk.ExtraHands) => 1,
        QuestSize.Medium when HasPerk(Perk.StrongerCarts) => 1,
        QuestSize.Big when HasPerk(Perk.RoyalSeal) => 1,
        _ => 0
    };

    // How many more quests of this size can still give gold today.
    public int RemainingRewardsToday(QuestSize size) =>
        Math.Max(0, DailyLimitFor(size) - RewardedToday(size));

    // ---------- The Bank: unused paid quests for busy days ----------

    // The level of the town's best Bank (0 without one). More level = a bigger vault.
    public int BankLevel => LevelOfBest(BuildingType.Bank);

    // How many paid quests of this size are in the vault. They are used when today's limit is reached.
    public int SavedRewards(QuestSize size) => BankLevel == 0 ? 0 : _bank.Saved(size);

    public int VaultSize(QuestSize size) => BankVault.Capacity(BankLevel, size);

    // Puts away what was left over on the past days. Has to run before the first quest or habit of a new day,
    // because a habit only remembers its last time. The app calls it (through CheckDeadlines) all the time.
    public void CatchUpBank() =>
        _bank.CatchUp(Today, BankLevel, (size, day) => Math.Max(0, NormalLimitFor(size) - RewardedOn(size, day)));

    // True if a quest or habit of this size may be paid now: from today's limit, or else from the vault.
    private bool UsePaidQuest(QuestSize size) =>
        RemainingRewardsToday(size) > 0 || (BankLevel > 0 && _bank.Take(size));

    private int LevelOfBest(BuildingType type) =>
        _buildings.Where(b => b.Type == type).Select(b => b.Level).DefaultIfEmpty(0).Max();

    // Completes a quest. Gives gold only if today's limit for its size isn't reached, or the Bank can pay it.
    // An optional photo as proof adds 20% bonus gold.
    public int CompleteQuest(Guid questId, string? proofPhoto = null)
    {
        var quest = _quests.FirstOrDefault(q => q.Id == questId)
            ?? throw new ArgumentException("No quest with this ID exists in this town.", nameof(questId));

        // Too late: the time ran out, so the quest fails instead of being completed.
        if (quest.IsOverdue(Now))
        {
            quest.Fail(quest.DueAt!.Value);
            throw new InvalidOperationException($"Time's up! \"{quest.Title}\" has failed.");
        }

        // Already done or failed? Then stop here, before the Bank pays for nothing.
        if (!quest.IsActive)
        {
            quest.Complete();   // throws, and says why
        }

        CatchUpBank();
        bool rewardAllowed = UsePaidQuest(quest.Size);
        int reward = quest.Complete(_time.GetLocalNow().DateTime, rewardAllowed, proofPhoto);

        // A "double gold" deal from the Market for this size doubles the whole reward.
        if (reward > 0 && _market.UseDoubleQuest(quest.Size))
        {
            reward *= 2;
        }

        Gold += reward;
        return reward;
    }

    // Fails every quest whose time ran out, and returns them (so the app can tell the player).
    // The app calls this when a page opens and while the quest board is open.
    public IReadOnlyList<Quest> CheckDeadlines()
    {
        CatchUpBank();

        var overdue = _quests.Where(q => q.IsOverdue(Now)).ToList();

        foreach (var quest in overdue)
        {
            quest.Fail(quest.DueAt!.Value);
        }

        return overdue;
    }

    // ---------- Daily habits (unlocked by the Tavern) ----------

    // How many habits the town can keep: the level of its best Tavern (0 without a Tavern).
    public int HabitSlots =>
        _buildings.Where(b => b.Type == BuildingType.Tavern).Select(b => b.Level).DefaultIfEmpty(0).Max();

    public bool CanAddHabit => _habits.Count < HabitSlots;

    public Habit GetHabit(Guid habitId) =>
        _habits.FirstOrDefault(h => h.Id == habitId)
        ?? throw new ArgumentException("No habit with this ID exists in this town.", nameof(habitId));

    // days: when the habit is planned. Normally every day.
    public Habit AddHabit(string title, QuestSize size, WeekDays days = WeekDays.All)
    {
        if (HabitSlots == 0)
        {
            throw new InvalidOperationException("Build a Tavern first: it unlocks daily habits.");
        }

        if (!CanAddHabit)
        {
            throw new InvalidOperationException(
                $"Your Tavern has room for {HabitSlots} habit{(HabitSlots == 1 ? "" : "s")}. Upgrade it to keep more.");
        }

        var habit = new Habit(title, size, days);
        _habits.Add(habit);
        return habit;
    }

    public void RemoveHabit(Guid habitId)
    {
        _habits.Remove(GetHabit(habitId));
    }

    public bool IsHabitDoneToday(Guid habitId) => GetHabit(habitId).IsDoneOn(Today);

    // False on a rest day.
    public bool IsHabitPlannedToday(Guid habitId) => GetHabit(habitId).IsPlannedOn(Today);

    public int HabitStreak(Guid habitId) => GetHabit(habitId).CurrentStreak(Today);

    // Does today's habit: gives gold if today's limit for its size isn't reached yet, and grows the streak.
    public int CompleteHabit(Guid habitId)
    {
        var habit = GetHabit(habitId);

        if (habit.IsDoneOn(Today))
        {
            throw new InvalidOperationException("You already did this habit today. Come back tomorrow!");
        }

        if (!habit.IsPlannedOn(Today))
        {
            throw new InvalidOperationException("Today is a rest day for this habit. Enjoy it!");
        }

        CatchUpBank();
        int gold = UsePaidQuest(habit.Size) ? habit.GoldReward : 0;
        habit.MarkDone(Today, gold);
        Gold += gold;
        BestHabitStreak = Math.Max(BestHabitStreak, habit.Streak);
        return gold;
    }

    // ---------- Buildings: finding them ----------

    public Building GetBuilding(Guid buildingId) =>
        _buildings.FirstOrDefault(b => b.Id == buildingId)
        ?? throw new ArgumentException("No building with this ID exists in this town.", nameof(buildingId));

    // The building standing on this tile, or null if the tile is empty.
    public Building? BuildingAt(GridPosition position) =>
        _buildings.FirstOrDefault(b => b.Position == position);

    // How many buildings of this type the town already has.
    public int CountOf(BuildingType type) => _buildings.Count(b => b.Type == type);

    // ---------- Buildings: placing ----------

    // True if a building may stand here: on the map, not water, no building, no tree/bush/rock, no road and no pond.
    public bool CanPlaceAt(GridPosition position) =>
        Map.IsBuildableGround(position) &&
        BuildingAt(position) is null &&
        ObstacleAt(position) is null &&
        !HasRoad(position) &&
        !HasPond(position);

    // Every free tile, e.g. to light them up in placement mode.
    public IEnumerable<GridPosition> FreePositions() => Map.AllPositions().Where(CanPlaceAt);

    // ---------- Buildings: building new ones ----------

    // What the next building of this type costs. Grows with each copy you own,
    // and is 25% cheaper while a Market "build discount" is waiting.
    // Houses always cost the same, so you can build whole streets of them.
    public int BuildCost(BuildingType type)
    {
        if (type == BuildingType.House)
        {
            return Building.BaseCostFor(type);
        }

        double cost = Building.BaseCostFor(type) * (1 + CopyCostStep * CountOf(type));

        if (_market.BuildDiscounts > 0)
        {
            cost *= 1 - MarketDeals.BuildDiscountRate;
        }

        return (int)Math.Round(cost, MidpointRounding.AwayFromZero);
    }

    public bool CanAfford(BuildingType type) => Gold >= BuildCost(type);

    // Pays the gold and puts a new level-1 building on the tile.
    // turned: true builds it facing the other way. look: which picture (only for houses).
    public Building Build(BuildingType type, GridPosition position, bool turned = false, int look = 0)
    {
        if (!CanPlaceAt(position))
        {
            throw new InvalidOperationException("You can't build there. Pick a free grass tile.");
        }

        int cost = BuildCost(type);
        if (Gold < cost)
        {
            throw new InvalidOperationException($"Not enough gold: a {type} costs {cost}, you have {Gold}.");
        }

        Gold -= cost;

        // Uses the Market's discount if there was one. A cheap house doesn't waste it.
        if (type != BuildingType.House)
        {
            _market.UseBuildDiscount();
        }

        var building = new Building(type, position, turned, look);

        // A new farm needs a day to grow: its first harvest is ready tomorrow.
        if (building.Produces)
        {
            building.MarkHarvested(Today);
        }

        _buildings.Add(building);
        ImproveRoads();

        if (type == BuildingType.Bank)
        {
            _bank.Open(Today);
        }

        return building;
    }

    // ---------- Houses ----------

    // Gives a house the next picture. Free.
    public void ChangeHouseLook(Guid buildingId) => GetHouse(buildingId).ChangeLook();

    // Takes a house away and gives all its gold back, so you can rebuild your streets as you like.
    public void RemoveHouse(Guid buildingId)
    {
        var house = GetHouse(buildingId);
        _buildings.Remove(house);
        Gold += BuildCost(BuildingType.House);
    }

    private Building GetHouse(Guid buildingId)
    {
        var building = GetBuilding(buildingId);
        return building.Type == BuildingType.House
            ? building
            : throw new InvalidOperationException($"Your {building.Type} is not a house.");
    }

    // ---------- Buildings: moving and upgrading ----------

    // Moves a building to another free tile. Moving is free.
    public void MoveBuilding(Guid buildingId, GridPosition to)
    {
        var building = GetBuilding(buildingId);

        if (building.Position == to)
        {
            return; // already there, nothing to do
        }

        if (!CanPlaceAt(to))
        {
            throw new InvalidOperationException("You can't move it there. Pick a free grass tile.");
        }

        building.MoveTo(to);
    }

    // Turns a building around, so it faces the other way. Turning is free.
    public void TurnBuilding(Guid buildingId) => GetBuilding(buildingId).Turn();

    // ---------- Roads ----------

    // How good the roads look: 1 = dirt, 5 = fine stone slabs.
    // It never goes down again, not even when you build something new at level 1.
    public int RoadLevel { get; private set; } = 1;

    // The level that all buildings have reached together: the lowest one counts. Houses don't.
    public int SharedBuildingLevel
    {
        get
        {
            var levels = _buildings.Where(b => b.HasLevels).Select(b => b.Level).ToList();
            return levels.Count >= BuildingsForBetterRoads ? levels.Min() : 1;
        }
    }

    // Called after building and upgrading.
    private void ImproveRoads()
    {
        RoadLevel = Math.Max(RoadLevel, SharedBuildingLevel);
    }

    public bool HasRoad(GridPosition position) => _roads.Contains(position);

    // Pays the gold and puts a road on a free tile.
    public void BuildRoad(GridPosition position)
    {
        if (!CanPlaceAt(position))
        {
            throw new InvalidOperationException("You can't put a road there. Pick a free grass tile.");
        }

        if (Gold < RoadCost)
        {
            throw new InvalidOperationException($"Not enough gold: a road tile costs {RoadCost}, you have {Gold}.");
        }

        Gold -= RoadCost;
        _roads.Add(position);
    }

    // Takes a road tile away and gives its gold back, so trying things out costs nothing.
    public void RemoveRoad(GridPosition position)
    {
        if (!_roads.Remove(position))
        {
            throw new InvalidOperationException("There is no road on this tile.");
        }

        Gold += RoadCost;
    }

    // ---------- Ponds ----------

    // A pond the player has dug. The little pond that is always there doesn't count: it can't be removed.
    public bool HasPond(GridPosition position) => _ponds.Contains(position);

    // Any water: the player's ponds and the one that was always there.
    public bool IsWater(GridPosition position) =>
        HasPond(position) || (Map.IsInside(position) && Map.TerrainAt(position) == Terrain.Water);

    // Pays the gold and digs a pond on a free tile. Ponds next to each other become a lake.
    public void BuildPond(GridPosition position)
    {
        if (!CanPlaceAt(position))
        {
            throw new InvalidOperationException("You can't dig a pond there. Pick a free grass tile.");
        }

        if (Gold < PondCost)
        {
            throw new InvalidOperationException($"Not enough gold: a pond tile costs {PondCost}, you have {Gold}.");
        }

        Gold -= PondCost;
        _ponds.Add(position);
    }

    // Fills a pond tile up again and gives its gold back.
    public void RemovePond(GridPosition position)
    {
        if (!_ponds.Remove(position))
        {
            throw new InvalidOperationException("There is no pond of yours on this tile.");
        }

        Gold += PondCost;
    }

    // True if the building isn't maxed and the town has enough gold.
    public bool CanUpgrade(Guid buildingId)
    {
        var building = GetBuilding(buildingId);
        return building.NextUpgradeCost is int cost && Gold >= cost;
    }

    // Pays the gold and upgrades the building.
    public void UpgradeBuilding(Guid buildingId)
    {
        var building = GetBuilding(buildingId);

        if (building.NextUpgradeCost is not int cost)
        {
            throw new InvalidOperationException($"{building.Type} is already at max level.");
        }

        if (Gold < cost)
        {
            throw new InvalidOperationException($"Not enough gold: the upgrade costs {cost}, you have {Gold}.");
        }

        Gold -= cost;
        CatchUpBank();   // the past nights count with the old size of the vault
        building.Upgrade();
        ImproveRoads();
    }

    // ---------- Achievements and titles (claimed at the Castle) ----------

    // The level of the town's best Castle (0 without one). It decides which tiers can be claimed.
    public int CastleLevel =>
        _buildings.Where(b => b.Type == BuildingType.Castle).Select(b => b.Level).DefaultIfEmpty(0).Max();

    // How far along an achievement is: the current number, capped at the goal.
    public int ProgressOf(Achievement achievement)
    {
        int current = achievement switch
        {
            Achievement.FirstSteps or Achievement.Diligent or Achievement.Legendary =>
                _quests.Count(q => q.IsCompleted),
            Achievement.Builder => _buildings.Count(b => b.HasLevels),
            Achievement.Woodcutter => ObstaclesCleared,
            Achievement.Steadfast or Achievement.Unshakable => BestHabitStreak,
            Achievement.Farmer => HarvestsCollected,
            Achievement.Brave => _quests.Count(q => q.IsCompleted && q.Size == QuestSize.Big),
            // Only the first 8 × 8 tiles count, so buying new land never takes this away.
            Achievement.TamerOfTheWild => ObstaclesCleared > 0 && !_obstacles.Any(o =>
                o.Position.X < TownMap.DefaultSize && o.Position.Y < TownMap.DefaultSize) ? 1 : 0,
            Achievement.Magnificent => Building.TypesWithLevels
                .Count(type => _buildings.Any(b => b.Type == type && b.IsMaxLevel)),
            Achievement.Focused or Achievement.Wise => PomodorosCompleted,
            Achievement.Neighbourly => CountOf(BuildingType.House),
            Achievement.Pathfinder => _roads.Count,
            Achievement.Roadmaster => RoadLevel,
            Achievement.Lakekeeper => _ponds.Count,
            Achievement.Explorer or Achievement.Great => (Map.Size - TownMap.DefaultSize) / TownMap.SizeStep,
            Achievement.Punctual => _quests.Count(q => q.IsCompleted && q.DueAt is not null),
            Achievement.Honest => _quests.Count(q => q.IsCompleted && q.HasProof),
            _ => 0
        };

        return Math.Min(current, Achievements.Goal(achievement));
    }

    public bool IsAchieved(Achievement achievement) =>
        ProgressOf(achievement) >= Achievements.Goal(achievement);

    public bool IsClaimed(Achievement achievement) => _claimed.Contains(achievement);

    // Achievements that were reached but not celebrated yet. Each one is returned only once,
    // so the app shows its celebration once, the moment it is reached.
    public IReadOnlyList<Achievement> TakeNewAchievements()
    {
        var fresh = Enum.GetValues<Achievement>()
            .Where(a => IsAchieved(a) && !_announced.Contains(a))
            .ToList();

        _announced.UnionWith(fresh);
        return fresh;
    }

    public bool CanClaim(Achievement achievement) =>
        IsAchieved(achievement) && !IsClaimed(achievement) && CastleLevel >= Achievements.Tier(achievement);

    // How many achievements are waiting to be claimed right now (for the 👑 bubble over the Castle).
    public int ClaimableCount => Enum.GetValues<Achievement>().Count(CanClaim);

    // Claims an achievement: gives its gold and unlocks its title.
    public int Claim(Achievement achievement)
    {
        if (IsClaimed(achievement))
        {
            throw new InvalidOperationException("You already claimed this achievement.");
        }

        if (!IsAchieved(achievement))
        {
            throw new InvalidOperationException("You haven't reached this achievement yet.");
        }

        int tier = Achievements.Tier(achievement);
        if (CastleLevel < tier)
        {
            throw new InvalidOperationException(CastleLevel == 0
                ? "Build a Castle first: achievements are claimed there."
                : $"Claiming this needs a level {tier} Castle.");
        }

        int reward = Achievements.Reward(achievement);
        Gold += reward;
        _claimed.Add(achievement);
        return reward;
    }

    // Shows a claimed achievement's title in the banner (null = no title).
    public void ChooseTitle(Achievement? achievement)
    {
        if (achievement is Achievement a && !IsClaimed(a))
        {
            throw new InvalidOperationException("Claim this achievement first to use its title.");
        }

        ChosenTitle = achievement;
    }

    // ---------- Focus sessions (Pomodoro, unlocked by the Library) ----------

    // The level of the town's best Library (0 without one). It decides which presets can be used.
    public int LibraryLevel =>
        _buildings.Where(b => b.Type == BuildingType.Library).Select(b => b.Level).DefaultIfEmpty(0).Max();

    public bool CanUsePreset(FocusPreset preset) => LibraryLevel >= FocusPresets.RequiredLevel(preset);

    // Starts a focus session, on a quest, a habit, or on nothing (questId and habitId both null).
    // Custom minutes are only used with the Custom preset. A running session is replaced.
    public FocusSession StartFocus(FocusPreset preset, Guid? questId = null, Guid? habitId = null,
        int customFocus = 25, int customBreak = 5)
    {
        if (LibraryLevel == 0)
        {
            throw new InvalidOperationException("Build a Library first: it unlocks focus sessions.");
        }

        if (!CanUsePreset(preset))
        {
            throw new InvalidOperationException($"This preset needs a level {FocusPresets.RequiredLevel(preset)} Library.");
        }

        string label = "Free focus";
        if (questId is Guid qid)
        {
            var quest = _quests.FirstOrDefault(q => q.Id == qid && q.IsActive)
                ?? throw new ArgumentException("That quest isn't on the board.", nameof(questId));
            label = quest.Title;
        }
        else if (habitId is Guid hid)
        {
            label = GetHabit(hid).Title;
        }

        var (focus, shortBreak, longBreak) = FocusPresets.Lengths(preset);
        if (preset == FocusPreset.Custom)
        {
            focus = Math.Clamp(customFocus, FocusPresets.MinMinutes, FocusPresets.MaxMinutes);
            shortBreak = Math.Clamp(customBreak, FocusPresets.MinMinutes, FocusPresets.MaxMinutes);
            longBreak = Math.Min(FocusPresets.MaxMinutes, shortBreak * 3);
        }

        Focus = FocusSession.Start(label, preset, focus, shortBreak, longBreak, Now, questId, habitId);
        return Focus;
    }

    // Moves the session on when a phase's time is up, and counts finished focus rounds.
    // Returns the phases that ended (the app plays a chime for them). Call it often while focusing.
    public IReadOnlyList<FocusPhase> UpdateFocus()
    {
        if (Focus is null)
        {
            return Array.Empty<FocusPhase>();
        }

        var ended = Focus.Advance(Now);
        int rounds = ended.Count(p => p == FocusPhase.Focus);
        PomodorosCompleted += rounds;
        FocusMinutesTotal += rounds * Focus.FocusMinutes;
        return ended;
    }

    public void PauseFocus() => RunningFocus().Pause(Now);

    public void ResumeFocus() => RunningFocus().Resume(Now);

    public void StartNextFocusRound()
    {
        UpdateFocus();
        RunningFocus().StartNextRound(Now);
    }

    // Ends the session. Finished rounds stay counted.
    public void StopFocus()
    {
        UpdateFocus();
        Focus = null;
    }

    private FocusSession RunningFocus() =>
        Focus ?? throw new InvalidOperationException("There is no focus session running.");

    // ---------- The Market's daily deals ----------

    // The level of the town's best Market (0 without one). More level = more and cheaper deals.
    public int MarketLevel =>
        _buildings.Where(b => b.Type == BuildingType.Market).Select(b => b.Level).DefaultIfEmpty(0).Max();

    // Today's deals. They are worked out from the date, so they stay the same all day.
    public IReadOnlyList<Deal> TodaysDeals => MarketDeals.For(Today, MarketLevel, Name);

    public bool IsDealBought(int index) => _market.IsBought(index, Today);

    public bool CanBuyDeal(int index)
    {
        var deals = TodaysDeals;
        return index >= 0 && index < deals.Count && !IsDealBought(index) && Gold >= deals[index].Price;
    }

    // Pays for one of today's deals and adds its boost.
    public void BuyDeal(int index)
    {
        var deals = TodaysDeals;

        if (deals.Count == 0)
        {
            throw new InvalidOperationException("Build a Market first: it has new deals every day.");
        }

        if (index < 0 || index >= deals.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "There is no such deal today.");
        }

        if (IsDealBought(index))
        {
            throw new InvalidOperationException("You already bought this deal today.");
        }

        var deal = deals[index];
        if (Gold < deal.Price)
        {
            throw new InvalidOperationException($"Not enough gold: this deal costs {deal.Price}, you have {Gold}.");
        }

        Gold -= deal.Price;
        _market.Apply(deal, index, Today);
    }

    // ---------- The forge (unlocked by the Blacksmith) ----------

    // The level of the town's best Blacksmith (0 without one). It decides which perks can be forged.
    public int ForgeLevel =>
        _buildings.Where(b => b.Type == BuildingType.Blacksmith).Select(b => b.Level).DefaultIfEmpty(0).Max();

    public bool HasPerk(Perk perk) => _perks.Contains(perk);

    public bool CanBuyPerk(Perk perk) =>
        !HasPerk(perk) && ForgeLevel >= Forge.RequiredLevel(perk) && Gold >= Forge.Cost(perk);

    // Pays the gold and adds the perk for good.
    public void BuyPerk(Perk perk)
    {
        if (HasPerk(perk))
        {
            throw new InvalidOperationException("You already have this upgrade.");
        }

        if (ForgeLevel < Forge.RequiredLevel(perk))
        {
            throw new InvalidOperationException(ForgeLevel == 0
                ? "Build a Blacksmith first: it unlocks the forge."
                : $"This upgrade needs a level {Forge.RequiredLevel(perk)} Blacksmith.");
        }

        int cost = Forge.Cost(perk);
        if (Gold < cost)
        {
            throw new InvalidOperationException($"Not enough gold: this upgrade costs {cost}, you have {Gold}.");
        }

        Gold -= cost;
        _perks.Add(perk);
    }

    // ---------- Daily harvest ----------

    // True when this building produces and hasn't been harvested today.
    // Missed days don't pile up: there is at most one harvest waiting.
    public bool IsHarvestReady(Guid buildingId) => IsHarvestReady(GetBuilding(buildingId));

    private bool IsHarvestReady(Building building) =>
        building.Produces &&
        (building.LastHarvest is not DateTime last || last.Date < Today);

    // Every building with a harvest waiting, e.g. to show a bubble over it.
    public IEnumerable<Building> ReadyHarvests => _buildings.Where(IsHarvestReady);

    // Collects today's harvest: adds the gold and returns how much it was.
    public int Harvest(Guid buildingId)
    {
        var building = GetBuilding(buildingId);

        if (!IsHarvestReady(building))
        {
            throw new InvalidOperationException(building.Produces
                ? $"Your {building.Type} was already harvested today. Come back tomorrow!"
                : $"A {building.Type} doesn't give a harvest.");
        }

        int gold = HarvestAmountOf(building);
        _market.UseHarvestBoost();    // uses the golden harvest if there was one
        Gold += gold;
        building.MarkHarvested(Today);
        HarvestsCollected++;
        return gold;
    }

    // What a building's harvest is worth for this town: with Better Plows if it has them,
    // and doubled while a Market "golden harvest" is waiting.
    public int HarvestAmountOf(Building building) =>
        WithHarvestBonus(building.HarvestAmount) * (_market.HarvestBoosts > 0 ? 2 : 1);

    public int WithHarvestBonus(int amount) => HasPerk(Perk.BetterPlows)
        ? (int)Math.Round(amount * (1 + Forge.HarvestBonus), MidpointRounding.AwayFromZero)
        : amount;

    // ---------- More land ----------

    // How big the land will be after the next step, or null when it can't grow anymore.
    public int? NextLandSize => Map.Size < TownMap.MaxSize ? Map.Size + TownMap.SizeStep : null;

    // What the next step costs. It's a goal to save for: about 2, 4 and 8 busy days.
    public int NextLandCost => LandCostFor(NextLandSize);

    // The Castle has to be this strong to protect the new land.
    public int NextLandCastleLevel => NextLandSize is int size
        ? (size - TownMap.DefaultSize) / TownMap.SizeStep + 1
        : 0;

    private static int LandCostFor(int? size) => size switch
    {
        10 => 200,
        12 => 500,
        14 => 1000,
        _ => 0
    };

    public bool CanExtendLand =>
        NextLandSize is not null && CastleLevel >= NextLandCastleLevel && Gold >= NextLandCost;

    // Pays the gold and makes the land bigger. Everything stays where it is.
    public void ExtendLand()
    {
        if (NextLandSize is not int size)
        {
            throw new InvalidOperationException("Your land can't grow any bigger.");
        }

        if (CastleLevel < NextLandCastleLevel)
        {
            throw new InvalidOperationException($"You need a level {NextLandCastleLevel} Castle to protect more land.");
        }

        if (Gold < NextLandCost)
        {
            throw new InvalidOperationException($"Not enough gold: the new land costs {NextLandCost}, you have {Gold}.");
        }

        Gold -= NextLandCost;
        int oldSize = Map.Size;
        Map = TownMap.Create(size);

        // The trees that stood outside now stand on the land. The first row was the open path
        // around the town, so there is always some free space right away.
        foreach (var position in Map.AllPositions().Where(p => Math.Max(p.X, p.Y) > oldSize))
        {
            if (Forest.At(position) is (ObstacleKind kind, int variant))
            {
                _obstacles.Add(new Obstacle(kind, position, variant));
            }
        }
    }

    // ---------- Obstacles: trees, bushes and rocks ----------

    public Obstacle GetObstacle(Guid obstacleId) =>
        _obstacles.FirstOrDefault(o => o.Id == obstacleId)
        ?? throw new ArgumentException("No obstacle with this ID exists in this town.", nameof(obstacleId));

    // The obstacle on this tile, or null if there is none.
    public Obstacle? ObstacleAt(GridPosition position) =>
        _obstacles.FirstOrDefault(o => o.Position == position);

    // What clearing costs for this town: free with a Market deal, half with Sharper Axes.
    public int ClearCostOf(Obstacle obstacle)
    {
        if (_market.FreeClearings > 0)
        {
            return 0;
        }

        return HasPerk(Perk.SharperAxes)
            ? (int)Math.Round(obstacle.ClearCost * Forge.ClearingDiscount, MidpointRounding.AwayFromZero)
            : obstacle.ClearCost;
    }

    public bool CanClear(Guid obstacleId) => Gold >= ClearCostOf(GetObstacle(obstacleId));

    // Pays the gold and removes the obstacle, so the tile can be built on.
    public void ClearObstacle(Guid obstacleId)
    {
        var obstacle = GetObstacle(obstacleId);
        int cost = ClearCostOf(obstacle);

        if (Gold < cost)
        {
            throw new InvalidOperationException(
                $"Not enough gold: clearing this {obstacle.Kind} costs {cost}, you have {Gold}.");
        }

        Gold -= cost;
        if (cost == 0)
        {
            _market.UseFreeClearing();
        }
        _obstacles.Remove(obstacle);
        ObstaclesCleared++;
    }

    // Puts the starting trees, bushes and rocks on every tile of the pattern that is still free.
    private void AddWilderness()
    {
        foreach (var (kind, position, variant) in Wilderness.Starting)
        {
            if (CanPlaceAt(position))
            {
                _obstacles.Add(new Obstacle(kind, position, variant));
            }
        }
    }

    // ---------- Saving ----------

    // Copy the whole town into save data.
    public TownSnapshot ToSnapshot() => new(
        TownSnapshot.CurrentVersion,
        Name,
        Ruler.Name,
        Ruler.Title,
        Gold,
        _quests.Select(q => q.ToSnapshot()).ToList(),
        _buildings.Select(b => b.ToSnapshot()).ToList(),
        _obstacles.Select(o => o.ToSnapshot()).ToList(),
        _habits.Select(h => h.ToSnapshot()).ToList(),
        _perks.ToList(),
        ObstaclesCleared,
        HarvestsCollected,
        BestHabitStreak,
        _claimed.ToList(),
        ChosenTitle,
        _market.ToSnapshot(),
        Focus?.ToSnapshot(),
        PomodorosCompleted,
        FocusMinutesTotal,
        _announced.ToList(),
        LastGreeting,
        _roads.Select(r => new RoadSnapshot(r.X, r.Y)).ToList(),
        RoadLevel,
        Map.Size,
        _ponds.Select(p => new PondSnapshot(p.X, p.Y)).ToList(),
        _bank.ToSnapshot(),
        Avatar.ToSnapshot());

    // Rebuild a whole town from save data. Also converts old saves (version 1 to 3).
    public static Town FromSnapshot(TownSnapshot data, TimeProvider? timeProvider = null)
    {
        var town = new Town(data.Name, new Ruler(data.RulerName, data.RulerTitle), timeProvider, addWilderness: false);
        town.Gold = data.Gold;
        if (data.Avatar is not null)
        {
            town.Avatar = Avatar.FromSnapshot(data.Avatar);
        }

        town.Map = TownMap.Create(data.LandSize);   // first the land, then everything on it
        town._quests.AddRange(data.Quests.Select(Quest.FromSnapshot));

        foreach (var saved in data.Buildings)
        {
            // Old saves (version 1–2) stored unbuilt buildings as level 0. Those don't exist anymore.
            if (saved.Level <= 0)
            {
                continue;
            }

            var building = Building.FromSnapshot(saved);

            // Old saves have no position, and a broken save could put two buildings on one tile.
            // In both cases: move the building to the free tile closest to the middle.
            if (!town.CanPlaceAt(building.Position))
            {
                if (town.FindFreePositionNearCenter() is not GridPosition free)
                {
                    continue; // the map is full; can't happen with 5 old buildings on 63 tiles
                }

                building.MoveTo(free);
            }

            town._buildings.Add(building);
        }

        town._habits.AddRange((data.Habits ?? new List<HabitSnapshot>()).Select(Habit.FromSnapshot));

        // Only perks that really exist (a broken save could hold any number).
        foreach (var perk in data.Perks ?? new List<Perk>())
        {
            if (Enum.IsDefined(perk))
            {
                town._perks.Add(perk);
            }
        }

        // Lifetime counts. Older saves start at 0, but the best streak can be read from the habits.
        town.ObstaclesCleared = Math.Max(0, data.ObstaclesCleared);
        town.HarvestsCollected = Math.Max(0, data.HarvestsCollected);
        town.BestHabitStreak = Math.Max(Math.Max(0, data.BestHabitStreak),
            town._habits.Select(h => h.BestStreak).DefaultIfEmpty(0).Max());

        foreach (var achievement in data.Claimed ?? new List<Achievement>())
        {
            if (Enum.IsDefined(achievement))
            {
                town._claimed.Add(achievement);
            }
        }

        town._market = MarketState.FromSnapshot(data.Market);
        town._bank = BankVault.FromSnapshot(data.Bank);
        town.Focus = FocusSession.FromSnapshot(data.Focus);
        town.PomodorosCompleted = Math.Max(0, data.PomodorosCompleted);
        town.FocusMinutesTotal = Math.Max(0, data.FocusMinutesTotal);
        town.LastGreeting = data.LastGreeting?.Date;

        // The chosen title only counts if it was really claimed.
        if (data.ChosenTitle is Achievement chosen && town._claimed.Contains(chosen))
        {
            town.ChosenTitle = chosen;
        }

        if (data.Version < 4)
        {
            // Saves from before version 4 had no wild land: give them the starting pattern,
            // but only on tiles their buildings don't already use.
            town.AddWilderness();
        }
        else
        {
            foreach (var saved in data.Obstacles ?? new List<ObstacleSnapshot>())
            {
                var obstacle = Obstacle.FromSnapshot(saved);

                // Skip broken data: off the map, on water, or on a tile that is already used.
                if (town.CanPlaceAt(obstacle.Position))
                {
                    town._obstacles.Add(obstacle);
                }
            }
        }

        // Roads and ponds come last: broken data (off the map, or under a building or tree) is skipped.
        foreach (var road in data.Roads ?? new List<RoadSnapshot>())
        {
            var position = new GridPosition(road.X, road.Y);
            if (town.CanPlaceAt(position))
            {
                town._roads.Add(position);
            }
        }

        foreach (var pond in data.Ponds ?? new List<PondSnapshot>())
        {
            var position = new GridPosition(pond.X, pond.Y);
            if (town.CanPlaceAt(position))
            {
                town._ponds.Add(position);
            }
        }

        // Older saves start at 1 and then get what their buildings have already earned.
        town.RoadLevel = Math.Clamp(data.RoadLevel, 1, Building.MaxLevel);
        town.ImproveRoads();

        // Achievements already celebrated. Saves from before version 13 never celebrated anything,
        // so everything they have already reached counts as celebrated (no flood of old celebrations).
        if (data.Version < 13)
        {
            town._announced.UnionWith(Enum.GetValues<Achievement>().Where(town.IsAchieved));
        }
        else
        {
            foreach (var achievement in data.Announced ?? new List<Achievement>())
            {
                if (Enum.IsDefined(achievement))
                {
                    town._announced.Add(achievement);
                }
            }
        }

        // The same for the ten achievements that came with version 19: no ten celebrations in a row.
        // The 👑 over the Castle still shows how many can be claimed.
        if (data.Version < 19)
        {
            town._announced.UnionWith(Enum.GetValues<Achievement>()
                .Where(a => a > Achievement.Focused && town.IsAchieved(a)));
        }

        return town;
    }

    // The free tile closest to the middle of the map, or null if the map is full.
    public GridPosition? FindFreePositionNearCenter()
    {
        double center = (Map.Size - 1) / 2.0;
        return FindFreePosition(center, center);
    }

    // The free tile closest to another tile, or null if the map is full.
    public GridPosition? FindFreePositionNear(GridPosition position) =>
        FindFreePosition(position.X, position.Y);

    private GridPosition? FindFreePosition(double x, double y) => FreePositions()
        .OrderBy(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y))
        .Select(p => (GridPosition?)p)
        .FirstOrDefault();
}