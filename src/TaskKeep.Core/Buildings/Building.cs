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

    // How many different pictures there are for a House.
    public const int HouseLooks = 6;
    private const double CostGrowth = 1.5;

    // Every building gets its own ID, so two Farms can be told apart.
    public Guid Id { get; private init; } = Guid.NewGuid();

    public BuildingType Type { get; }

    // 1–5. Level 1 means "just built".
    public int Level { get; private set; } = 1;

    // Where the building stands on the map.
    public GridPosition Position { get; private set; }

    // True when the building is turned around: its picture is drawn mirrored.
    public bool IsTurned { get; private set; }

    // Which of the house pictures to show (0 to 5). Other buildings always have look 0.
    public int Look { get; private set; }

    // Houses are only there to live in: they have no levels.
    public bool HasLevels => TypeHasLevels(Type);

    public static bool TypeHasLevels(BuildingType type) => type != BuildingType.House;

    // The buildings with a job and five levels: everything except houses.
    public static IEnumerable<BuildingType> TypesWithLevels =>
        Enum.GetValues<BuildingType>().Where(TypeHasLevels);

    public bool IsMaxLevel => !HasLevels || Level >= MaxLevel;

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
        BuildingType.House => 20,
        BuildingType.Bank => 90,
        _ => 0
    };

    // What the next upgrade costs, or null if the building is already at max level.
    // Level 1 → 2 costs base × 1.5, level 2 → 3 costs base × 1.5², and so on.
    public int? NextUpgradeCost => IsMaxLevel
        ? null
        : (int)Math.Round(BaseCost * Math.Pow(CostGrowth, Level), MidpointRounding.AwayFromZero);

    public Building(BuildingType type, GridPosition position, bool turned = false, int look = 0)
    {
        Type = type;
        Position = position;
        IsTurned = turned;
        Look = ValidLook(type, look);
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

    // Turns the building around (and back again the next time).
    public void Turn()
    {
        IsTurned = !IsTurned;
    }

    // Shows the next house picture, and after the last one the first again.
    public void ChangeLook()
    {
        Look = ValidLook(Type, Look + 1);
    }

    private static int ValidLook(BuildingType type, int look) =>
        type == BuildingType.House ? Math.Abs(look % HouseLooks) : 0;

    // Copy this building into save data.
    public BuildingSnapshot ToSnapshot() => new(Type, Level, Id, Position.X, Position.Y, LastHarvest, IsTurned, Look);

    // Rebuild a building from save data. Clamp keeps broken saves inside 1–5.
    // The Town checks afterwards that the position is really free.
    public static Building FromSnapshot(BuildingSnapshot data) =>
        new(data.Type, new GridPosition(data.X, data.Y), data.Turned, data.Look)
        {
            Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
            Level = TypeHasLevels(data.Type) ? Math.Clamp(data.Level, 1, MaxLevel) : 1,
            LastHarvest = data.LastHarvest?.Date
        };
}