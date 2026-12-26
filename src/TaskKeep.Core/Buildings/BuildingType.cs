namespace TaskKeep.Core.Buildings;

// The kinds of buildings. New kinds are always added at the end,
// because saves store them as numbers (Farm = 0, Tavern = 1, …).
public enum BuildingType
{
    Farm,
    Tavern,
    Blacksmith,
    Market,
    Castle,
    Library     // NEW: unlocks focus sessions (Pomodoro)
}