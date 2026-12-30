using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;

namespace TaskKeep.Core.Kingdom;

/// <summary>One villager walking around the town. Only decoration: villagers are not saved.</summary>
public class Villager
{
    public int Id { get; }

    // Which picture to show. Only the drawing code cares about it.
    public int Look { get; }

    public GridPosition Position { get; private set; }

    // Where the villager came from. Drawing needs it, and it stops them from walking back and forth.
    public GridPosition Previous { get; private set; }

    public bool IsWalking => Position != Previous;

    // True when the last walk went to the left on screen (X goes down-right, Y goes down-left).
    public bool FacesLeft { get; private set; }

    internal Villager(int id, int look, GridPosition position)
    {
        Id = id;
        Look = look;
        Position = position;
        Previous = position;
    }

    internal void WalkTo(GridPosition next)
    {
        FacesLeft = next.X - next.Y < Position.X - Position.Y;
        Previous = Position;
        Position = next;
    }

    internal void StandStill()
    {
        Previous = Position;
    }
}

/// <summary>
/// The people of the town. They come when there are buildings, walk from tile to tile
/// around buildings, trees and water, and mostly go home at night.
/// </summary>
public class Townsfolk
{
    // Up to 8 people work in the buildings, and up to 6 more live in houses.
    public const int MaxWorkers = 8;
    public const int MaxResidents = 6;
    public const int MaxVillagers = MaxWorkers + MaxResidents;
    public const int LookCount = 6;

    // How often villagers choose a road when they can: 85% of the time.
    private const double RoadLove = 0.85;

    private readonly List<Villager> _villagers = new();
    private readonly Random _random;
    private int _nextId;

    public IReadOnlyList<Villager> Villagers => _villagers;

    // Tests pass a Random with a fixed seed, so they always get the same walk.
    public Townsfolk(Random? random = null)
    {
        _random = random ?? new Random();
    }

    // Two villagers per building and one per house. At night only a quarter of them is still out.
    public static int CountFor(Town town, DayPhase phase)
    {
        int houses = town.CountOf(BuildingType.House);
        int count = Math.Min(MaxWorkers, (town.Buildings.Count - houses) * 2) + Math.Min(MaxResidents, houses);
        return phase == DayPhase.Night ? (count + 3) / 4 : count;
    }

    // One moment in the town: villagers come, go, take a step or stand still. Called every few seconds.
    public void Step(Town town, DayPhase phase)
    {
        // Someone just built on their tile: they step aside (the tile isn't walkable anymore).
        _villagers.RemoveAll(v => !CanWalkOn(town, v.Position) && !FreeNeighbours(town, v.Position).Any());

        int wanted = CountFor(town, phase);
        while (_villagers.Count > wanted)
        {
            _villagers.RemoveAt(_villagers.Count - 1);
        }

        foreach (var villager in _villagers)
        {
            Move(town, villager);
        }

        // New villagers come out of a building, one per step, so they don't all appear at once.
        if (_villagers.Count < wanted && FindDoorstep(town) is GridPosition door)
        {
            _villagers.Add(new Villager(_nextId, _nextId % LookCount, door));
            _nextId++;
        }
    }

    private void Move(Town town, Villager villager)
    {
        bool mustMove = !CanWalkOn(town, villager.Position);

        // Now and then they stop for a moment.
        if (!mustMove && _random.Next(4) == 0)
        {
            villager.StandStill();
            return;
        }

        var options = FreeNeighbours(town, villager.Position).ToList();

        // Don't turn around right away, unless it's a dead end.
        if (options.Count > 1)
        {
            options.Remove(villager.Previous);
        }

        // Nobody likes wet shoes: most of the time they take the road, if there is one.
        var roads = options.Where(town.HasRoad).ToList();
        if (roads.Count > 0 && _random.NextDouble() < RoadLove)
        {
            options = roads;
        }

        if (options.Count == 0)
        {
            villager.StandStill();
        }
        else
        {
            villager.WalkTo(options[_random.Next(options.Count)]);
        }
    }

    // Villagers walk on roads and free grass: no water, no buildings, no trees, bushes or rocks.
    private static bool CanWalkOn(Town town, GridPosition position) =>
        town.HasRoad(position) || town.CanPlaceAt(position);

    // The free tiles next to this one where no other villager stands.
    private IEnumerable<GridPosition> FreeNeighbours(Town town, GridPosition p)
    {
        GridPosition[] around = { new(p.X + 1, p.Y), new(p.X - 1, p.Y), new(p.X, p.Y + 1), new(p.X, p.Y - 1) };
        return around.Where(n => CanWalkOn(town, n) && _villagers.All(v => v.Position != n));
    }

    // A free tile next to a random building, or null if every building is closed in.
    private GridPosition? FindDoorstep(Town town)
    {
        var doorsteps = town.Buildings.SelectMany(b => FreeNeighbours(town, b.Position)).ToList();
        return doorsteps.Count == 0 ? null : doorsteps[_random.Next(doorsteps.Count)];
    }
}