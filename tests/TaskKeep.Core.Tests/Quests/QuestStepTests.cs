using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Quests;

public class QuestStepTests
{
    private static Town CreateTown() => new("Emberhold", new Ruler("Misi", RulerTitle.King));

    private static Quest CreateQuest(params string[] steps)
    {
        var quest = new Quest("Clean the flat", QuestSize.Big);
        foreach (var step in steps) quest.AddStep(step);
        return quest;
    }

    [Fact]
    public void NewQuest_HasNoSteps()
    {
        var quest = CreateQuest();

        Assert.False(quest.HasSteps);
        Assert.False(quest.AllStepsDone);
    }

    [Fact]
    public void Steps_CanBeTicked_AndUntickedAgain()
    {
        var quest = CreateQuest(" Kitchen ", "Bathroom");
        Assert.Equal("Kitchen", quest.Steps[0].Title);

        quest.ToggleStep(0);
        Assert.Equal(1, quest.StepsDone);
        Assert.False(quest.AllStepsDone);

        quest.ToggleStep(1);
        Assert.True(quest.AllStepsDone);
        Assert.True(quest.IsActive);   // the quest itself is only done with the Done button

        quest.ToggleStep(0);
        Assert.False(quest.AllStepsDone);
    }

    [Fact]
    public void Steps_DontChangeTheReward()
    {
        Assert.Equal(CreateQuest().Complete(), CreateQuest("Kitchen", "Bathroom").Complete());
    }

    [Fact]
    public void AddStep_WithoutAName_OrTooMany_Throws()
    {
        var quest = CreateQuest();
        Assert.Throws<ArgumentException>(() => quest.AddStep("  "));

        for (int i = 0; i < Quest.MaxSteps; i++) quest.AddStep($"Step {i}");
        Assert.Throws<InvalidOperationException>(() => quest.AddStep("One too many"));
    }

    [Fact]
    public void FinishedQuest_CantBeChanged()
    {
        var quest = CreateQuest("Kitchen");
        quest.Complete();

        Assert.Throws<InvalidOperationException>(() => quest.ToggleStep(0));
        Assert.Throws<InvalidOperationException>(() => quest.AddStep("Bathroom"));
    }

    [Fact]
    public void Save_KeepsSteps_AndOldQuestsHaveNone()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Clean the flat", QuestSize.Big);
        quest.AddStep("Kitchen");
        quest.AddStep("Bathroom");
        quest.ToggleStep(1);

        var loaded = Backup.Read(Backup.Write(town)).Quests.Single();
        Assert.Equal("Kitchen, Bathroom", string.Join(", ", loaded.Steps.Select(s => s.Title)));
        Assert.False(loaded.Steps[0].IsDone);
        Assert.True(loaded.Steps[1].IsDone);

        Assert.False(Quest.FromSnapshot(quest.ToSnapshot() with { Steps = null }).HasSteps);
    }

    // ---------- Taking a quest down ----------

    [Fact]
    public void RemoveQuest_TakesItOffTheBoard()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Typo", QuestSize.Small);

        town.RemoveQuest(quest.Id);

        Assert.Empty(town.Quests);
        Assert.Equal(Town.StartingGold, town.Gold);
    }

    [Fact]
    public void RemoveQuest_WhenItIsDone_Throws()
    {
        var town = CreateTown();
        var quest = town.AddQuest("Done", QuestSize.Small);
        town.CompleteQuest(quest.Id);

        Assert.Throws<InvalidOperationException>(() => town.RemoveQuest(quest.Id));
        Assert.Single(town.Quests);
    }
}
