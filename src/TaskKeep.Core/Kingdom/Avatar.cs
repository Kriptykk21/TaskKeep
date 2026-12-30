using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Kingdom;

/// <summary>
/// How the ruler looks. Every part is a number: which one of the hairstyles, colours, hats and so on.
/// The drawing code knows what the numbers look like (see AvatarFigure.razor).
/// It's a record: to change one thing, make a copy with "avatar with { Hat = 2 }".
/// </summary>
public sealed record Avatar
{
    // How many choices there are of everything.
    public const int Skins = 8;
    public const int HairStyles = 8;
    public const int HairColours = 8;
    public const int Beards = 5;
    public const int Outfits = 5;
    public const int Colours = 8;
    public const int Hats = 8;
    public const int Capes = Colours + 1;   // 0 = no cape, then the colours

    public int Skin { get; init; }
    public int Hair { get; init; }
    public int HairColour { get; init; }
    public int Beard { get; init; }
    public int Outfit { get; init; }
    public int Colour { get; init; }
    public int Hat { get; init; }
    public int Cape { get; init; }
    public bool Glasses { get; init; }

    // What a new ruler looks like before the player changes anything.
    public static Avatar DefaultFor(RulerTitle title) => title switch
    {
        RulerTitle.King => new Avatar { Skin = 1, Hair = 1, HairColour = 2, Beard = 3, Outfit = 4, Colour = 0, Hat = 1, Cape = 1 },
        RulerTitle.Queen => new Avatar { Skin = 1, Hair = 2, HairColour = 1, Outfit = 2, Colour = 4, Hat = 1, Cape = 5 },
        _ => new Avatar { Skin = 2, Hair = 3, HairColour = 0, Outfit = 1, Colour = 2, Hat = 2, Cape = 3 }
    };

    // "Surprise me"
    public static Avatar Random(Random random) => new()
    {
        Skin = random.Next(Skins),
        Hair = random.Next(HairStyles),
        HairColour = random.Next(HairColours),
        Beard = random.Next(2) == 0 ? 0 : random.Next(Beards),
        Outfit = random.Next(Outfits),
        Colour = random.Next(Colours),
        Hat = random.Next(Hats),
        Cape = random.Next(2) == 0 ? 0 : random.Next(Capes),
        Glasses = random.Next(4) == 0
    };

    public AvatarSnapshot ToSnapshot() =>
        new(Skin, Hair, HairColour, Beard, Outfit, Colour, Hat, Cape, Glasses);

    // Numbers that don't exist (a broken save) become the first choice.
    public static Avatar FromSnapshot(AvatarSnapshot data) => new()
    {
        Skin = Valid(data.Skin, Skins),
        Hair = Valid(data.Hair, HairStyles),
        HairColour = Valid(data.HairColour, HairColours),
        Beard = Valid(data.Beard, Beards),
        Outfit = Valid(data.Outfit, Outfits),
        Colour = Valid(data.Colour, Colours),
        Hat = Valid(data.Hat, Hats),
        Cape = Valid(data.Cape, Capes),
        Glasses = data.Glasses
    };

    private static int Valid(int number, int count) => number >= 0 && number < count ? number : 0;
}
