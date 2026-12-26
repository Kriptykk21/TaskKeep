using TaskKeep.Core.Map;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Buildings;

/// <summary>
/// One building standing on the town map. A building only exists once it is built,
/// so it always has a level from 1 to 5 and a position.
/// </summary>
public class Building
{
    public const int MaxLevel = 5;
    private const double CostGrowth = 1.5;

    // Every building gets its own ID, so two Farms can be told apart.
    public Guid Id { get; private init; } = Guid.NewGuid();

    public BuildingType Type { get; }

    // 1–5. Level 1 means "just built".
    public int Level { get; private set; } = 1;

    // Where the building stands on the map.
    public GridPosition Position { get; private set; }

    public bool IsMaxLevel => Level >= MaxLevel;

    // ---------- Daily harvest ----------

    // True for buildings that give gold once a day (the Farm).
    public bool Produces => Harvests.Produces(Type);

    // What today's harvest is worth at the current level (0 if it doesn't produce).
    public int HarvestAmount => Harvests.AmountFor(Type, Level);

    // What the harvest will be worth after the next upgrade (same as now at max level).
    public int NextHarvestAmount => Harvests.AmountFor(Type, Math.Min(Level + 1, MaxLevel));

    // The day of the last harvest, or null if it was never harvested.
    // Checking whether today's harvest is ready is the Town's job, because the Town knows the date.
    public DateTime? LastHarvest { get; private set; }

    public void MarkHarvested(DateTime day)
    {
        LastHarvest = day.Date;
    }

    public int BaseCost => BaseCostFor(Type);

    // What the first copy of a building type costs to build.
    public static int BaseCostFor(BuildingType type) => type switch
    {
        BuildingType.Farm => 30,
        BuildingType.Tavern => 50,
        BuildingType.Blacksmith => 60,
        BuildingType.Market => 80,
        BuildingType.Castle => 200,
        BuildingType.Library => 70,
        _ => 0
    };

    // What the next upgrade costs, or null if the building is already at max level.
    // Level 1 → 2 costs base × 1.5, level 2 → 3 costs base × 1.5², and so on.
    public int? NextUpgradeCost => IsMaxLevel
        ? null
        : (int)Math.Round(BaseCost * Math.Pow(CostGrowth, Level), MidpointRounding.AwayFromZero);

    public Building(BuildingType type, GridPosition position)
    {
        Type = type;
        Position = position;
    }

    // Raises the level by one. Paying for it is the Town's job, not the Building's.
    public void Upgrade()
    {
        if (IsMaxLevel)
        {
            throw new InvalidOperationException($"{Type} is already at max level.");
        }

        Level++;
    }

    // Moves the building. Checking that the new tile is free is the Town's job.
    public void MoveTo(GridPosition position)
    {
        Position = position;
    }

    // Copy this building into save data.
    public BuildingSnapshot ToSnapshot() => new(Type, Level, Id, Position.X, Position.Y, LastHarvest);

    // Rebuild a building from save data. Clamp keeps broken saves inside 1–5.
    // The Town checks afterwards that the position is really free.
    public static Building FromSnapshot(BuildingSnapshot data) =>
        new(data.Type, new GridPosition(data.X, data.Y))
        {
            Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
            Level = Math.Clamp(data.Level, 1, MaxLevel),
            LastHarvest = data.LastHarvest?.Date
        };
}