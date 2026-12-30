using TaskKeep.Core.Buildings;
using TaskKeep.Core.Map;

namespace TaskKeep.Core.Kingdom;

/// <summary>What a villager is doing.</summary>
public enum VillagerActivity
{
    Strolling,  // walking around, or standing for a moment
    Fishing,    // standing next to the water with a fishing rod
    Caught,     // just caught a fish!
    Swimming    // in the water, only on summer days
}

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

    public VillagerActivity Activity { get; private set; }

    // The water tile the villager is fishing in, or null.
    public GridPosition? FishingSpot { get; private set; }

    // How many steps the activity still takes…
    internal int StepsLeft { get; private set; }

    // …and how many steps until they feel like doing something at the water again.
    internal int Rest { get; private set; }

    internal Villager(int id, int look, GridPosition position)
    {
        Id = id;
        Look = look;
        Position = position;
        Previous = position;
    }

    internal void WalkTo(GridPosition next)
    {
        LookAt(next);
        Previous = Position;
        Position = next;
    }

    internal void StandStill()
    {
        Previous = Position;
    }

    internal void StartFishing(GridPosition water, int steps)
    {
        StandStill();
        LookAt(water);
        Activity = VillagerActivity.Fishing;
        FishingSpot = water;
        StepsLeft = steps;
    }

    internal void CatchFish()
    {
        Activity = VillagerActivity.Caught;
        FishingSpot = null;
        StepsLeft = 1;
    }

    internal void StartSwimming(GridPosition water, int steps)
    {
        WalkTo(water);
        Activity = VillagerActivity.Swimming;
        StepsLeft = steps;
    }

    // Back to strolling. They don't want to fish or swim again right away.
    internal void Finish(int rest)
    {
        Activity = VillagerActivity.Strolling;
        FishingSpot = null;
        StepsLeft = 0;
        Rest = rest;
    }

    internal void CountDown()
    {
        StepsLeft = Math.Max(0, StepsLeft - 1);
        Rest = Math.Max(0, Rest - 1);
    }

    private void LookAt(GridPosition tile)
    {
        FacesLeft = tile.X - tile.Y < Position.X - Position.Y;
    }
}

/// <summary>
/// The people of the town. They come when there are buildings, walk from tile to tile
/// around buildings and trees, fish and swim in the ponds, and mostly go home at night.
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

    // Not everybody at once: somebody has to walk through the streets.
    public const int MaxFishing = 3;
    public const int MaxSwimming = 4;

    // From this far away (in tiles) villagers notice water and may walk towards it.
    private const int WaterInSight = 5;

    private readonly List<Villager> _villagers = new();
    private readonly Random _random;
    private readonly bool _withRuler;
    private int _nextId;

    public IReadOnlyList<Villager> Villagers => _villagers;

    // The ruler walks around too, by day and by night. null when nobody asked for one, or without any free tile.
    public Villager? Ruler { get; private set; }

    public IEnumerable<Villager> Everyone => Ruler is null ? _villagers : _villagers.Append(Ruler);

    // Tests pass a Random with a fixed seed, so they always get the same walk.
    public Townsfolk(Random? random = null, bool withRuler = false)
    {
        _random = random ?? new Random();
        _withRuler = withRuler;
    }

    // Two villagers per building and one per house. At night only a quarter of them is still out.
    public static int CountFor(Town town, DayPhase phase)
    {
        int houses = town.CountOf(BuildingType.House);
        int count = Math.Min(MaxWorkers, (town.Buildings.Count - houses) * 2) + Math.Min(MaxResidents, houses);
        return phase == DayPhase.Night ? (count + 3) / 4 : count;
    }

    // One moment in the town: villagers come, go, take a step or stand still. Called every few seconds.
    // swimming: true on summer days (see DayCycle.IsSwimmingTime).
    public void Step(Town town, DayPhase phase, bool swimming = false)
    {
        // Someone just built on their tile: they step aside (the tile isn't walkable anymore).
        _villagers.RemoveAll(v => !CanWalkOn(town, v.Position) && !IsSwimming(town, v) &&
            !FreeNeighbours(town, v.Position).Any());

        PlaceRuler(town);

        int wanted = CountFor(town, phase);
        while (_villagers.Count > wanted)
        {
            _villagers.RemoveAt(_villagers.Count - 1);
        }

        foreach (var villager in Everyone.ToList())
        {
            villager.CountDown();

            if (villager.Activity is VillagerActivity.Fishing or VillagerActivity.Caught)
            {
                Fish(town, villager, phase);
            }
            else if (IsSwimming(town, villager))
            {
                Swim(town, villager, swimming);
            }
            else if (!GoToTheWater(town, villager, phase, swimming))
            {
                Move(town, villager);
            }
        }

        // New villagers come out of a building, one per step, so they don't all appear at once.
        if (_villagers.Count < wanted && FindDoorstep(town) is GridPosition door)
        {
            _villagers.Add(new Villager(_nextId, _nextId % LookCount, door));
            _nextId++;
        }
    }

    // The ruler appears in the middle of the town, and again when somebody built on their tile.
    private void PlaceRuler(Town town)
    {
        if (!_withRuler)
        {
            return;
        }

        bool canStay = Ruler is not null &&
            (CanWalkOn(town, Ruler.Position) || IsSwimming(town, Ruler) || FreeNeighbours(town, Ruler.Position).Any());

        if (!canStay)
        {
            Ruler = town.Map.AllPositions()
                .Where(p => CanWalkOn(town, p) && _villagers.All(v => v.Position != p))
                .OrderBy(p => Math.Abs(p.X - town.Map.Size / 2) + Math.Abs(p.Y - town.Map.Size / 2))
                .Select(p => new Villager(RulerId, 0, p))
                .FirstOrDefault();
        }
    }

    // Villagers count from 0, so this number is never one of theirs.
    private const int RulerId = -1;

    // ---------- At the water ----------

    private static bool IsSwimming(Town town, Villager villager) =>
        villager.Activity == VillagerActivity.Swimming && town.IsWater(villager.Position);

    // Next to water, a villager sometimes starts to fish or goes for a swim. True when they did.
    private bool GoToTheWater(Town town, Villager villager, DayPhase phase, bool swimming)
    {
        // The pond was filled up while they were swimming: they just walk on.
        if (villager.Activity == VillagerActivity.Swimming)
        {
            villager.Finish(rest: 5);
        }

        if (villager.Rest > 0 || phase == DayPhase.Night || !CanWalkOn(town, villager.Position))
        {
            return false;
        }

        var water = WaterAround(town, villager.Position).ToList();
        if (water.Count == 0 || _random.Next(2) == 0)
        {
            return false;
        }

        var spot = water[_random.Next(water.Count)];

        if (swimming && _random.Next(3) > 0 &&
            _villagers.Count(v => v.Activity == VillagerActivity.Swimming) < MaxSwimming)
        {
            villager.StartSwimming(spot, steps: _random.Next(5, 11));
            return true;
        }

        if (_villagers.Count(v => v.FishingSpot is not null) < MaxFishing)
        {
            villager.StartFishing(spot, steps: _random.Next(5, 11));
            return true;
        }

        return false;
    }

    private void Fish(Town town, Villager villager, DayPhase phase)
    {
        bool canStay = phase != DayPhase.Night && CanWalkOn(town, villager.Position) &&
            (villager.FishingSpot is not GridPosition spot || town.IsWater(spot));

        if (canStay && villager.StepsLeft > 0)
        {
            villager.StandStill();
        }
        else if (canStay && villager.Activity == VillagerActivity.Fishing && _random.Next(3) > 0)
        {
            villager.CatchFish();   // two out of three times
        }
        else
        {
            villager.Finish(rest: _random.Next(8, 16));
            Move(town, villager);
        }
    }

    // Swims from water tile to water tile. When they've had enough (or summer is over), they go back to the land.
    private void Swim(Town town, Villager villager, bool swimming)
    {
        var shore = FreeNeighbours(town, villager.Position).ToList();

        if ((villager.StepsLeft == 0 || !swimming) && shore.Count > 0)
        {
            villager.WalkTo(shore[_random.Next(shore.Count)]);
            villager.Finish(rest: _random.Next(10, 20));
            return;
        }

        var water = WaterAround(town, villager.Position).ToList();
        if (water.Count == 0 || _random.Next(3) == 0)
        {
            villager.StandStill();
        }
        else
        {
            villager.WalkTo(water[_random.Next(water.Count)]);
        }
    }

    // The water tiles next to this one where nobody is swimming.
    private IEnumerable<GridPosition> WaterAround(Town town, GridPosition p) =>
        Around(p).Where(n => town.IsWater(n) && Everyone.All(v => v.Position != n));

    // How far it is to the closest water, or null when there is none in sight.
    private static int? DistanceToWater(Town town, GridPosition p)
    {
        int closest = town.Map.AllPositions().Where(town.IsWater)
            .Select(w => Math.Abs(w.X - p.X) + Math.Abs(w.Y - p.Y))
            .DefaultIfEmpty(int.MaxValue).Min();
        return closest <= WaterInSight ? closest : null;
    }

    // ---------- Walking ----------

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
        bool toTheWater = villager.Rest == 0 && options.Count > 0 && _random.Next(2) == 0 &&
            DistanceToWater(town, villager.Position) is not null;

        if (toTheWater)
        {
            // There's a pond over there. Let's have a look!
            options = new List<GridPosition>
            {
                options.MinBy(o => DistanceToWater(town, o) ?? int.MaxValue)
            };
        }
        else if (roads.Count > 0 && _random.NextDouble() < RoadLove)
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
    private IEnumerable<GridPosition> FreeNeighbours(Town town, GridPosition p) =>
        Around(p).Where(n => CanWalkOn(town, n) && Everyone.All(v => v.Position != n));

    private static GridPosition[] Around(GridPosition p) => new GridPosition[]
    {
        new(p.X + 1, p.Y), new(p.X - 1, p.Y), new(p.X, p.Y + 1), new(p.X, p.Y - 1)
    };

    // A free tile next to a random building, or null if every building is closed in.
    private GridPosition? FindDoorstep(Town town)
    {
        var doorsteps = town.Buildings.SelectMany(b => FreeNeighbours(town, b.Position)).ToList();
        return doorsteps.Count == 0 ? null : doorsteps[_random.Next(doorsteps.Count)];
    }
}