using TaskKeep.Core.Map;

namespace TaskKeep.Web.Components;

/// <summary>Which picture to show for trees, bushes, rocks and lake plants.</summary>
public static class NatureArt
{
    // How many pictures there are of each kind (tree-0 … tree-10, and so on).
    private const int Trees = 11;
    private const int Bushes = 2;
    private const int Rocks = 4;
    private const int Plants = 3;

    private const string Folder = "images/buildings/nature";

    // The variant can be any number; % (remainder) keeps it inside the pictures we have.
    public static string ObstacleImage(ObstacleKind kind, int variant) => kind switch
    {
        ObstacleKind.Tree => $"{Folder}/tree-{variant % Trees}.webp",
        ObstacleKind.Bush => $"{Folder}/bush-{variant % Bushes}.webp",
        ObstacleKind.Rock => $"{Folder}/rock-{variant % Rocks}.webp",
        _ => ""
    };

    public static string PlantImage(int variant) => $"{Folder}/plant-{variant % Plants}.webp";

    public static string LakeImage => $"{Folder}/lake.webp";

    // A small symbol to show when the pictures aren't available (e.g. on the live site).
    public static string Symbol(ObstacleKind kind) => kind switch
    {
        ObstacleKind.Tree => "🌳",
        ObstacleKind.Bush => "🌿",
        ObstacleKind.Rock => "🪨",
        _ => "?"
    };
}
