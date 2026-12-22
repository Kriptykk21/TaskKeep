using TaskKeep.Core.Buildings;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Kingdom;

public class Town
{
    public const int StartingGold = 50;

    // Private lists: only the Town can change them.
    private readonly List<Quest> _quests = new();
    private readonly List<Building> _buildings;

    public string Name { get; }
    public Ruler Ruler { get; }
    public int Gold { get; private set; }

    // Read-only views for everyone else.
    public IReadOnlyList<Quest> Quests => _quests;
    public IReadOnlyList<Building> Buildings => _buildings;

    public IEnumerable<Quest> ActiveQuests => _quests.Where(q => !q.IsCompleted);
    public IEnumerable<Quest> CompletedQuests => _quests.Where(q => q.IsCompleted);

    // For example "Queen Aura of Emberhold".
    public string FullTitle => $"{Ruler.DisplayName} of {Name}";

    public Town(string name, Ruler ruler)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A town needs a name.", nameof(name));
        }

        Name = name.Trim();
        Ruler = ruler ?? throw new ArgumentNullException(nameof(ruler));
        Gold = StartingGold;

        // Create one building of every type, all at level 0 (not built yet).
        _buildings = Enum.GetValues<BuildingType>()
            .Select(type => new Building(type))
            .ToList();
    }

    public Quest AddQuest(string title, QuestSize size)
    {
        var quest = new Quest(title, size);
        _quests.Add(quest);
        return quest;
    }

    // Completes a quest and adds its gold. Returns the gold earned.
    public int CompleteQuest(Guid questId)
    {
        var quest = _quests.FirstOrDefault(q => q.Id == questId)
            ?? throw new ArgumentException("No quest with this ID exists in this town.", nameof(questId));

        int reward = quest.Complete();
        Gold += reward;
        return reward;
    }

    public Building GetBuilding(BuildingType type) => _buildings.First(b => b.Type == type);

    // True if the building isn't maxed and the town has enough gold.
    public bool CanUpgrade(BuildingType type)
    {
        var building = GetBuilding(type);
        return building.NextUpgradeCost is int cost && Gold >= cost;
    }

    // Pays the gold and upgrades the building.
    public void UpgradeBuilding(BuildingType type)
    {
        var building = GetBuilding(type);

        if (building.NextUpgradeCost is not int cost)
        {
            throw new InvalidOperationException($"{type} is already at max level.");
        }

        if (Gold < cost)
        {
            throw new InvalidOperationException($"Not enough gold: {type} costs {cost}, you have {Gold}.");
        }

        Gold -= cost;
        building.Upgrade();
    }
}