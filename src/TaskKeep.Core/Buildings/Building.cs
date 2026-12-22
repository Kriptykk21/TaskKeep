using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Buildings;

public class Building
{
    public const int MaxLevel = 5;
    private const double CostGrowth = 1.5;

    public BuildingType Type { get; }

    // 0 = not built yet, 1–5 = built.
    public int Level { get; private set; }

    public bool IsBuilt => Level > 0;
    public bool IsMaxLevel => Level >= MaxLevel;

    // The cost of the first level, depending on the building type.
    public int BaseCost => Type switch
    {
        BuildingType.Farm => 30,
        BuildingType.Tavern => 50,
        BuildingType.Blacksmith => 60,
        BuildingType.Market => 80,
        BuildingType.Castle => 200,
        _ => 0
    };

    // What the next upgrade costs, or null if the building is already at max level.
    public int? NextUpgradeCost => IsMaxLevel
        ? null
        : (int)Math.Round(BaseCost * Math.Pow(CostGrowth, Level), MidpointRounding.AwayFromZero);

    public Building(BuildingType type)
    {
        Type = type;
        Level = 0;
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

    // NEW: copy this building into save data.
    public BuildingSnapshot ToSnapshot() => new(Type, Level);

    // NEW: rebuild a building from save data. Clamp keeps broken saves inside 0–5.
    public static Building FromSnapshot(BuildingSnapshot data) =>
        new(data.Type) { Level = Math.Clamp(data.Level, 0, MaxLevel) };
}