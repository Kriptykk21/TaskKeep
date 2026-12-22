using System.Text.Json;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Saving;

public class SaveLoadTests
{
    // A town with some progress: gold spent, quests done, a building upgraded.
    private static Town CreatePlayedTown()
    {
        var town = new Town("Emberhold", new Ruler("Aura", RulerTitle.Queen));

        var done = town.AddQuest("Go to the gym", QuestSize.Big);
        town.AddQuest("Read a book", QuestSize.Small);
        town.CompleteQuest(done.Id);

        town.UpgradeBuilding(BuildingType.Farm);
        town.UpgradeBuilding(BuildingType.Farm);

        return town;
    }

    [Fact]
    public void RoundTrip_KeepsTownRulerAndGold()
    {
        var original = CreatePlayedTown();

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Name, loaded.Name);
        Assert.Equal(original.Ruler.Name, loaded.Ruler.Name);
        Assert.Equal(original.Ruler.Title, loaded.Ruler.Title);
        Assert.Equal(original.Gold, loaded.Gold);
    }

    [Fact]
    public void RoundTrip_KeepsQuests()
    {
        var original = CreatePlayedTown();

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Quests.Count, loaded.Quests.Count);
        for (int i = 0; i < original.Quests.Count; i++)
        {
            Assert.Equal(original.Quests[i].Id, loaded.Quests[i].Id);
            Assert.Equal(original.Quests[i].Title, loaded.Quests[i].Title);
            Assert.Equal(original.Quests[i].IsCompleted, loaded.Quests[i].IsCompleted);
            Assert.Equal(original.Quests[i].GoldEarned, loaded.Quests[i].GoldEarned);
        }
    }

    [Fact]
    public void RoundTrip_KeepsBuildingLevels()
    {
        var original = CreatePlayedTown();

        var loaded = Town.FromSnapshot(original.ToSnapshot());

        Assert.Equal(2, loaded.GetBuilding(BuildingType.Farm).Level);
        Assert.Equal(0, loaded.GetBuilding(BuildingType.Castle).Level);
    }

    [Fact]
    public void RoundTrip_ThroughJson_Works()
    {
        var original = CreatePlayedTown();

        // Turn it into JSON text and back, exactly like saving to the phone.
        string json = JsonSerializer.Serialize(original.ToSnapshot());
        var snapshot = JsonSerializer.Deserialize<TownSnapshot>(json)!;
        var loaded = Town.FromSnapshot(snapshot);

        Assert.Equal(original.Gold, loaded.Gold);
        Assert.Equal(original.Quests.Count, loaded.Quests.Count);
        Assert.Equal(2, loaded.GetBuilding(BuildingType.Farm).Level);
    }

    [Fact]
    public void FromSnapshot_WithBrokenLevel_ClampsToMax()
    {
        var broken = new BuildingSnapshot(BuildingType.Market, 99);

        var building = Building.FromSnapshot(broken);

        Assert.Equal(Building.MaxLevel, building.Level);
    }
}