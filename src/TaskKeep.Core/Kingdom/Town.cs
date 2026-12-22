using TaskKeep.Core.Buildings;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Kingdom;

public class Town
{
    public const int StartingGold = 50;

    // Private lists: only the Town can change them.
    private readonly List<Quest> _quests = new();
    private readonly List<Building> _buildings;

    // The clock. Real time in the app, a fake clock in tests.
    private readonly TimeProvider _time;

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

    private DateTime Today => _time.GetLocalNow().Date;

    public Town(string name, Ruler ruler, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A town needs a name.", nameof(name));
        }

        Name = name.Trim();
        Ruler = ruler ?? throw new ArgumentNullException(nameof(ruler));
        Gold = StartingGold;
        _time = timeProvider ?? TimeProvider.System;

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

    // How many quests of this size have given gold today.
    public int RewardedToday(QuestSize size) =>
        _quests.Count(q => q.Size == size && q.GoldEarned > 0 && q.CompletedAt?.Date == Today);

    // How many more quests of this size can still give gold today.
    public int RemainingRewardsToday(QuestSize size) =>
        Math.Max(0, DailyLimits.For(size) - RewardedToday(size));

    // Completes a quest. Gives gold only if today's limit for its size isn't reached.
    // An optional photo as proof adds 20% bonus gold.
    public int CompleteQuest(Guid questId, string? proofPhoto = null)
    {
        var quest = _quests.FirstOrDefault(q => q.Id == questId)
            ?? throw new ArgumentException("No quest with this ID exists in this town.", nameof(questId));

        bool rewardAllowed = RemainingRewardsToday(quest.Size) > 0;
        int reward = quest.Complete(_time.GetLocalNow().DateTime, rewardAllowed, proofPhoto);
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

    // NEW: copy the whole town into save data.
    public TownSnapshot ToSnapshot() => new(
        TownSnapshot.CurrentVersion,
        Name,
        Ruler.Name,
        Ruler.Title,
        Gold,
        _quests.Select(q => q.ToSnapshot()).ToList(),
        _buildings.Select(b => b.ToSnapshot()).ToList());

    // NEW: rebuild a whole town from save data.
    public static Town FromSnapshot(TownSnapshot data, TimeProvider? timeProvider = null)
    {
        var town = new Town(data.Name, new Ruler(data.RulerName, data.RulerTitle), timeProvider);
        town.Gold = data.Gold;
        town._quests.AddRange(data.Quests.Select(Quest.FromSnapshot));

        // Put each saved building in place of the new level-0 one.
        foreach (var saved in data.Buildings)
        {
            int index = town._buildings.FindIndex(b => b.Type == saved.Type);
            if (index >= 0)
            {
                town._buildings[index] = Building.FromSnapshot(saved);
            }
        }

        return town;
    }
}