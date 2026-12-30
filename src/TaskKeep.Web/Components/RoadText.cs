namespace TaskKeep.Web.Components;

/// <summary>The names of the five kinds of roads.</summary>
public static class RoadText
{
    public static string Name(int level) => level switch
    {
        <= 1 => "Dirt roads",
        2 => "Stony roads",
        3 => "Gravel roads",
        4 => "Cobblestone roads",
        _ => "Royal stone roads"
    };
}
