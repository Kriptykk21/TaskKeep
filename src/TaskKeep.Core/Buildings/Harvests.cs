namespace TaskKeep.Core.Buildings;

/// <summary>
/// Which buildings give a daily harvest, and how much gold it is worth.
/// For now only the Farm produces; later the Market (or others) can be added here.
/// </summary>
public static class Harvests
{
    // Gold per daily harvest, by building level (index 0 = level 1).
    private static readonly int[] FarmGold = { 5, 8, 12, 17, 24 };

    public static int AmountFor(BuildingType type, int level)
    {
        if (level < 1)
        {
            return 0;
        }

        return type switch
        {
            BuildingType.Farm => FarmGold[Math.Min(level, FarmGold.Length) - 1],
            _ => 0
        };
    }

    // True for building types that give a daily harvest.
    public static bool Produces(BuildingType type) => AmountFor(type, 1) > 0;
}