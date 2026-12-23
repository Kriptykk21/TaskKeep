using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Quests;

public class QuestTests
{
    // A tiny stand-in for a real picture (pictures are stored as "data:image/jpeg;base64,..." text).
    private const string SomePicture = "data:image/jpeg;base64,AAAA";

    [Fact]
    public void NewQuest_IsNotCompleted()
    {
        // Arrange + Act
        var quest = new Quest("Learn C#", QuestSize.Medium);

        // Assert
        Assert.False(quest.IsCompleted);
        Assert.Null(quest.CompletedAt);
    }

    [Theory]
    [InlineData(QuestSize.Small, 10)]
    [InlineData(QuestSize.Medium, 25)]
    [InlineData(QuestSize.Big, 50)]
    public void Complete_GivesGoldBasedOnSize(QuestSize size, int expectedGold)
    {
        // Arrange
        var quest = new Quest("Any quest", size);

        // Act
        int gold = quest.Complete();

        // Assert
        Assert.Equal(expectedGold, gold);
    }

    [Fact]
    public void Complete_MarksQuestAsCompleted()
    {
        var quest = new Quest("Go to the gym", QuestSize.Big);

        quest.Complete();

        Assert.True(quest.IsCompleted);
        Assert.NotNull(quest.CompletedAt);
    }

    [Fact]
    public void Complete_Twice_Throws()
    {
        var quest = new Quest("Clean the kitchen", QuestSize.Small);
        quest.Complete();

        Assert.Throws<InvalidOperationException>(() => quest.Complete());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NewQuest_WithEmptyTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() => new Quest(title, QuestSize.Small));
    }

    [Fact]
    public void NewQuest_TrimsSpacesFromTitle()
    {
        var quest = new Quest("   Read a book   ", QuestSize.Medium);

        Assert.Equal("Read a book", quest.Title);
    }

    // ---------- Quest pictures ----------

    [Fact]
    public void NewQuest_WithoutPicture_HasNone()
    {
        var quest = new Quest("Read a book", QuestSize.Small);

        Assert.False(quest.HasPicture);
        Assert.Null(quest.Picture);
    }

    [Fact]
    public void NewQuest_WithPicture_KeepsIt()
    {
        var quest = new Quest("Paint the fence", QuestSize.Medium, SomePicture);

        Assert.True(quest.HasPicture);
        Assert.Equal(SomePicture, quest.Picture);
    }

    [Fact]
    public void NewQuest_WithEmptyPicture_HasNone()
    {
        var quest = new Quest("Paint the fence", QuestSize.Medium, "");

        Assert.False(quest.HasPicture);
    }

    [Fact]
    public void ChangePicture_AddsAndRemovesIt()
    {
        var quest = new Quest("Paint the fence", QuestSize.Medium);

        quest.ChangePicture(SomePicture);
        Assert.True(quest.HasPicture);

        quest.ChangePicture(null);
        Assert.False(quest.HasPicture);
    }

    [Fact]
    public void Picture_DoesNotChangeTheReward()
    {
        var quest = new Quest("Paint the fence", QuestSize.Medium, SomePicture);

        Assert.Equal(25, quest.Complete());
    }

    [Fact]
    public void Snapshot_RoundTrip_KeepsThePicture()
    {
        var original = new Quest("Paint the fence", QuestSize.Medium, SomePicture);

        var loaded = Quest.FromSnapshot(original.ToSnapshot());

        Assert.Equal(SomePicture, loaded.Picture);
    }

    [Fact]
    public void Town_AddQuest_WithPicture_KeepsIt()
    {
        var town = new Town("Emberhold", new Ruler("Misi", RulerTitle.King));

        var quest = town.AddQuest("Paint the fence", QuestSize.Medium, SomePicture);

        Assert.Equal(SomePicture, quest.Picture);
    }
}