using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Tests.Quests;

public class QuestTests
{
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
}