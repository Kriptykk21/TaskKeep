namespace TaskKeep.Core.Buildings;

/// <summary>The permanent upgrades the Blacksmith can forge. Each can be bought once.</summary>
public enum Perk
{
    SharperAxes,    // clearing trees, bushes and rocks costs half
    ExtraHands,     // +1 Small quest reward per day
    BetterPlows,    // farm harvests give 25% more
    StrongerCarts,  // +1 Medium quest reward per day
    RoyalSeal       // +1 Big quest reward per day
}

/// <summary>
/// The rules of the forge: which Blacksmith level each perk needs, what it costs,
/// and how strong the perks are. The Town uses these numbers when it pays out gold.
/// </summary>
public static class Forge
{
    public const double ClearingDiscount = 0.5;   // Sharper Axes: pay 50%
    public const double HarvestBonus = 0.25;      // Better Plows: +25%

    public static int RequiredLevel(Perk perk) => perk switch
    {
        Perk.SharperAxes => 1,
        Perk.ExtraHands => 2,
        Perk.BetterPlows => 3,
        Perk.StrongerCarts => 4,
        Perk.RoyalSeal => 5,
        _ => int.MaxValue
    };

    public static int Cost(Perk perk) => perk switch
    {
        Perk.SharperAxes => 40,
        Perk.ExtraHands => 75,
        Perk.BetterPlows => 110,
        Perk.StrongerCarts => 150,
        Perk.RoyalSeal => 240,
        _ => int.MaxValue
    };
}