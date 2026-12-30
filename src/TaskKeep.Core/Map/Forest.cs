namespace TaskKeep.Core.Map;

/// <summary>
/// The endless forest around the town: what grows on every tile outside the land.
/// The app draws it, and when the player buys more land, the same trees stand on it.
/// It uses a hash instead of Random, so every player sees the same forest every time.
/// </summary>
public static class Forest
{
    // What grows here, or null for plain grass. Variant can be any number: the drawing code
    // makes a picture out of it.
    public static (ObstacleKind Kind, int Variant)? At(GridPosition position)
    {
        uint hash = Hash(position);
        int variant = (int)(hash / 100);

        return (hash % 100) switch
        {
            < 28 => (ObstacleKind.Tree, variant),
            < 33 => (ObstacleKind.Rock, variant),
            < 41 => (ObstacleKind.Bush, variant),
            _ => null
        };
    }

    // Mixes x and y into a number that looks random but is always the same for the same tile.
    public static uint Hash(GridPosition position)
    {
        unchecked
        {
            uint h = (uint)(position.X * 73856093) ^ (uint)(position.Y * 19349663);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return h;
        }
    }
}
