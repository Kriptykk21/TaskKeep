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

    // Private lists: only the Town can change them.
    private readonly List<Quest> _quests = new();
    private readonly List<Building> _buildings = new();
    private readonly List<Obstacle> _obstacles = new();
    private readonly List<Habit> _habits = new();
    private readonly HashSet<Perk> _perks = new();

    // The clock. Real time in the app, a fake clock in tests.
    private readonly TimeProvider _time;

    public string Name { get; }
    public Ruler Ruler { get; }
    public int Gold { get; private set; }

    // The ground the buildings stand on.
    public TownMap Map { get; } = TownMap.CreateDefault();

    // Read-only views for everyone else.
    public IReadOnlyList<Quest> Quests => _quests;
    public IReadOnlyList<Building> Buildings => _buildings;
    public IReadOnlyList<Obstacle> Obstacles => _obstacles;
    public IReadOnlyList<Habit> Habits => _habits;
    public IReadOnlyCollection<Perk> Perks => _perks;

    public IEnumerable<Quest> ActiveQuests => _quests.Where(q => !q.IsCompleted);
    public IEnumerable<Quest> CompletedQuests => _quests.Where(q => q.IsCompleted);

    // For example "Queen Aura of Emberhold".
    public string FullTitle => $"{Ruler.DisplayName} of {Name}";

    private DateTime Today => _time.GetLocalNow().Date;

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
    public Quest AddQuest(string title, QuestSize size, string? picture = null)
    {
        var quest = new Quest(title, size, picture);
        _quests.Add(quest);
        return quest;
    }

    // How many quests and habits of this size have given gold today. Both share the daily limits.
    public int RewardedToday(QuestSize size) =>
        _quests.Count(q => q.Size == size && q.GoldEarned > 0 && q.CompletedAt?.Date == Today) +
        _habits.Count(h => h.Size == size && h.LastGold > 0 && h.IsDoneOn(Today));

    // How many quests of this size may give gold per day: the normal limit plus forge upgrades.
    public int DailyLimitFor(QuestSize size) => DailyLimits.For(size) + size switch
    {
        QuestSize.Small when HasPerk(Perk.ExtraHands) => 1,
        QuestSize.Medium when HasPerk(Perk.StrongerCarts) => 1,
        QuestSize.Big when HasPerk(Perk.RoyalSeal) => 1,
        _ => 0
    };

    // How many more quests of this size can still give gold today.
    public int RemainingRewardsToday(QuestSize size) =>
        Math.Max(0, DailyLimitFor(size) - RewardedToday(size));

    // Completes a quest. Gives gold only if today's limit for its size isn't reached.
    // An optional photo as proof adds 20% bonus gold.
    public int CompleteQuest(Guid questId, string? proofPhoto = null)
    {
        var quest = _quests.FirstOrDefault(q => q.Id == questId)
            ?? throw new ArgumentException("No quest with this ID exists in this town.", nameof(questId));

        bool rewardAllowed = RemainingRewardsToday(quest.Size) > 0;
        int reward = quest.Complete(_time.GetLocalNow().DateTime, rewardAllowed, proofPhoto);
        Gold += reward;
        return reward;
    }

    // ---------- Daily habits (unlocked by the Tavern) ----------

    // How many habits the town can keep: the level of its best Tavern (0 without a Tavern).
    public int HabitSlots =>
        _buildings.Where(b => b.Type == BuildingType.Tavern).Select(b => b.Level).DefaultIfEmpty(0).Max();

    public bool CanAddHabit => _habits.Count < HabitSlots;

    public Habit GetHabit(Guid habitId) =>
        _habits.FirstOrDefault(h => h.Id == habitId)
        ?? throw new ArgumentException("No habit with this ID exists in this town.", nameof(habitId));

    public Habit AddHabit(string title, QuestSize size)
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

        var habit = new Habit(title, size);
        _habits.Add(habit);
        return habit;
    }

    public void RemoveHabit(Guid habitId)
    {
        _habits.Remove(GetHabit(habitId));
    }

    public bool IsHabitDoneToday(Guid habitId) => GetHabit(habitId).IsDoneOn(Today);

    public int HabitStreak(Guid habitId) => GetHabit(habitId).CurrentStreak(Today);

    // Does today's habit: gives gold if today's limit for its size isn't reached yet, and grows the streak.
    public int CompleteHabit(Guid habitId)
    {
        var habit = GetHabit(habitId);

        if (habit.IsDoneOn(Today))
        {
            throw new InvalidOperationException("You already did this habit today. Come back tomorrow!");
        }

        int gold = RemainingRewardsToday(habit.Size) > 0 ? habit.GoldReward : 0;
        habit.MarkDone(Today, gold);
        Gold += gold;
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

    // True if a building may stand here: on the map, not water, no building and no tree/bush/rock.
    public bool CanPlaceAt(GridPosition position) =>
        Map.IsBuildableGround(position) &&
        BuildingAt(position) is null &&
        ObstacleAt(position) is null;

    // Every free tile, e.g. to light them up in placement mode.
    public IEnumerable<GridPosition> FreePositions() => Map.AllPositions().Where(CanPlaceAt);

    // ---------- Buildings: building new ones ----------

    // What the next building of this type costs. Grows with each copy you own.
    public int BuildCost(BuildingType type) =>
        (int)Math.Round(Building.BaseCostFor(type) * (1 + CopyCostStep * CountOf(type)),
            MidpointRounding.AwayFromZero);

    public bool CanAfford(BuildingType type) => Gold >= BuildCost(type);

    // Pays the gold and puts a new level-1 building on the tile.
    public Building Build(BuildingType type, GridPosition position)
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
        var building = new Building(type, position);

        // A new farm needs a day to grow: its first harvest is ready tomorrow.
        if (building.Produces)
        {
            building.MarkHarvested(Today);
        }

        _buildings.Add(building);
        return building;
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
        building.Upgrade();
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
        Gold += gold;
        building.MarkHarvested(Today);
        return gold;
    }

    // What a building's harvest is worth for this town, with Better Plows if it has them.
    public int HarvestAmountOf(Building building) => WithHarvestBonus(building.HarvestAmount);

    public int WithHarvestBonus(int amount) => HasPerk(Perk.BetterPlows)
        ? (int)Math.Round(amount * (1 + Forge.HarvestBonus), MidpointRounding.AwayFromZero)
        : amount;

    // ---------- Obstacles: trees, bushes and rocks ----------

    public Obstacle GetObstacle(Guid obstacleId) =>
        _obstacles.FirstOrDefault(o => o.Id == obstacleId)
        ?? throw new ArgumentException("No obstacle with this ID exists in this town.", nameof(obstacleId));

    // The obstacle on this tile, or null if there is none.
    public Obstacle? ObstacleAt(GridPosition position) =>
        _obstacles.FirstOrDefault(o => o.Position == position);

    // What clearing costs for this town: half with Sharper Axes.
    public int ClearCostOf(Obstacle obstacle) => HasPerk(Perk.SharperAxes)
        ? (int)Math.Round(obstacle.ClearCost * Forge.ClearingDiscount, MidpointRounding.AwayFromZero)
        : obstacle.ClearCost;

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
        _obstacles.Remove(obstacle);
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
        _perks.ToList());

    // Rebuild a whole town from save data. Also converts old saves (version 1 to 3).
    public static Town FromSnapshot(TownSnapshot data, TimeProvider? timeProvider = null)
    {
        var town = new Town(data.Name, new Ruler(data.RulerName, data.RulerTitle), timeProvider, addWilderness: false);
        town.Gold = data.Gold;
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

        return town;
    }

    // The free tile closest to the middle of the map, or null if the map is full.
    public GridPosition? FindFreePositionNearCenter()
    {
        double center = (Map.Size - 1) / 2.0;

        return FreePositions()
            .OrderBy(p => Math.Abs(p.X - center) + Math.Abs(p.Y - center))
            .Select(p => (GridPosition?)p)
            .FirstOrDefault();
    }
}