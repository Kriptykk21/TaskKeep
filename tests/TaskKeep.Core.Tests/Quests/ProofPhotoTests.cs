using System.Text.Json;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Quests;

public class ProofPhotoTests
{
    private const string FakePhoto = "data:image/jpeg;base64,AAAA";

    private static Town CreateTown() => new("Emberhold", new Ruler("Misi", RulerTitle.King));

    [Theory]
    [InlineData(QuestSize.Small, 2)]
    [InlineData(QuestSize.Medium, 5)]
    [InlineData(QuestSize.Big, 10)]
    public void ProofBonus_Is20PercentOfReward(QuestSize size, int expectedBonus)
    {
        var quest = new Quest("Any quest", size);

        Assert.Equal(expectedBonus, quest.ProofBonus);
    }

    [Fact]
    public void CompleteQuest_WithPhoto_GivesBonusGold()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Go to the gym", QuestSize.Big);

        int earned = town.CompleteQuest(quest.Id, FakePhoto);

        Assert.Equal(60, earned);
        Assert.Equal(110, town.Gold);
    }

    [Fact]
    public void CompleteQuest_WithPhoto_SavesThePhoto()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Clean the kitchen", QuestSize.Small);

        town.CompleteQuest(quest.Id, FakePhoto);

        Assert.True(quest.HasProof);
        Assert.Equal(FakePhoto, quest.ProofPhoto);
    }

    [Fact]
    public void CompleteQuest_WithoutPhoto_HasNoProof()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Read a book", QuestSize.Medium);

        int earned = town.CompleteQuest(quest.Id);

        Assert.Equal(25, earned);
        Assert.False(quest.HasProof);
    }

    [Fact]
    public void CompleteQuest_WithPhotoOverLimit_GivesNoGoldButKeepsPhoto()
    {
        var town = CreateTown();
        var first = town.AddQuest("First big task", QuestSize.Big);
        var second = town.AddQuest("Second big task", QuestSize.Big);
        town.CompleteQuest(first.Id);

        int earned = town.CompleteQuest(second.Id, FakePhoto);

        Assert.Equal(0, earned);
        Assert.True(second.HasProof);
    }

    [Fact]
    public void RoundTrip_KeepsPhoto()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Go for a run", QuestSize.Small);
        town.CompleteQuest(quest.Id, FakePhoto);

        var loaded = Town.FromSnapshot(town.ToSnapshot());

        Assert.Equal(FakePhoto, loaded.Quests[0].ProofPhoto);
    }

    [Fact]
    public void OldSaveWithoutPhotoField_StillLoads()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Old quest", QuestSize.Small);
        town.CompleteQuest(quest.Id);

        // Simulate a version 1 save: remove the ProofPhoto field from the JSON.
        string json = JsonSerializer.Serialize(town.ToSnapshot())
            .Replace(",\"ProofPhoto\":null", "");
        var loaded = Town.FromSnapshot(JsonSerializer.Deserialize<TownSnapshot>(json)!);

        Assert.Single(loaded.Quests);
        Assert.False(loaded.Quests[0].HasProof);
    }
}