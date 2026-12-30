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
    Library,    // unlocks focus sessions (Pomodoro)
    House,      // a home for villagers: cheap, no levels, in many looks
    Bank        // keeps unused paid quests for busy days
}