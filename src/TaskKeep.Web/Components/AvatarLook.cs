using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Components;

/// <summary>What the numbers of an Avatar look like: the colours and the names of all choices.</summary>
public static class AvatarLook
{
    public static readonly string[] Skins =
        { "#fbe0c8", "#f0c090", "#e8b184", "#d99a6c", "#b87850", "#96603c", "#744527", "#54301c" };

    public static readonly string[] HairColours =
        { "#2a1820", "#4a2a20", "#7a4426", "#b06a34", "#e0b25a", "#b8412c", "#a9a4b4", "#f1eef4" };

    // Light and shade for clothes, hats and capes.
    public static readonly (string Name, string Light, string Shade)[] Colours =
    {
        ("Red", "#b5382f", "#8c2822"),
        ("Orange", "#d9822b", "#b0641c"),
        ("Green", "#5f8a3a", "#476a29"),
        ("Teal", "#2f8a86", "#216764"),
        ("Purple", "#7d4f9e", "#5d387a"),
        ("Blue", "#3f6fae", "#2d5388"),
        ("Black", "#4a4358", "#342e42"),
        ("White", "#ece4d4", "#c9bda6")
    };

    public static readonly string[] Hair =
        { "No hair", "Short", "Long", "Curls", "Ponytail", "Bun", "Wild", "Braid" };

    public static readonly string[] Beards = { "No beard", "Stubble", "Moustache", "Full beard", "Long beard" };

    public static readonly string[] Outfits = { "Tunic", "Robe", "Gown", "Armour", "Royal coat" };

    public static readonly string[] Hats =
        { "Nothing", "Crown", "Circlet", "Wizard hat", "Straw hat", "Helmet", "Hood", "Feather cap" };
}
