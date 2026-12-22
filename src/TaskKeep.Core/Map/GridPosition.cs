namespace TaskKeep.Core.Map;

/// <summary>
/// A tile on the town map. X goes down-right on screen, Y goes down-left.
/// (0, 0) is the top corner.
/// </summary>
public readonly record struct GridPosition(int X, int Y);