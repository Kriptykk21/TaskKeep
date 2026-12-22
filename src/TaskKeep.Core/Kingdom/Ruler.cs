namespace TaskKeep.Core.Kingdom;

public class Ruler
{
    public string Name { get; }
    public RulerTitle Title { get; }

    // For example "Queen Aura" or "King Misi".
    public string DisplayName => $"{Title} {Name}";

    public Ruler(string name, RulerTitle title)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A ruler needs a name.", nameof(name));
        }

        Name = name.Trim();
        Title = title;
    }
}