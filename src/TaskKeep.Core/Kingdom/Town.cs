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

    public IEnumerable<Quest> ActiveQuests => _quests.Where(q => !q.IsCompleted);
    public IEnumerable<Quest> CompletedQuests => _quests.Where(q => q.IsCompleted);

    // For example "Queen Aura of Emberhold".
    public string FullTitle => $"{Ruler.DisplayName} of {Name}";

    private DateTime Today => _time.GetLocalNow().Date;

    public Town(string name, Ruler ruler, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A town needs a name.", nameof(name));
        }

        Name = name.Trim();
        Ruler = ruler ?? throw new ArgumentNullException(nameof(ruler));
        Gold = StartingGold;
        _time = timeProvider ?? TimeProvider.System;
        // A new town has an empty field: no buildings yet.
    }

    // ---------- Quests ----------

    public Quest AddQuest(string title, QuestSize size)
    {
        var quest = new Quest(title, size);
        _quests.Add(quest);
        return quest;
    }

    // How many quests of this size have given gold today.
    public int RewardedToday(QuestSize size) =>
        _quests.Count(q => q.Size == size && q.GoldEarned > 0 && q.CompletedAt?.Date == Today);

    // How many more quests of this size can still give gold today.
    public int RemainingRewardsToday(QuestSize size) =>
        Math.Max(0, DailyLimits.For(size) - RewardedToday(size));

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

    // True if a building may stand here: on the map, not water, nothing there yet.
    public bool CanPlaceAt(GridPosition position) =>
        Map.IsBuildableGround(position) && BuildingAt(position) is null;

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

    // ---------- Saving ----------

    // Copy the whole town into save data.
    public TownSnapshot ToSnapshot() => new(
        TownSnapshot.CurrentVersion,
        Name,
        Ruler.Name,
        Ruler.Title,
        Gold,
        _quests.Select(q => q.ToSnapshot()).ToList(),
        _buildings.Select(b => b.ToSnapshot()).ToList());

    // Rebuild a whole town from save data. Also converts old saves (version 1 and 2).
    public static Town FromSnapshot(TownSnapshot data, TimeProvider? timeProvider = null)
    {
        var town = new Town(data.Name, new Ruler(data.RulerName, data.RulerTitle), timeProvider);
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