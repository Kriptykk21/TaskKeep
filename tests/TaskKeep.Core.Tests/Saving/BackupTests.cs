using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Saving;

public class BackupTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero));

    private static Town CreateTown(string name = "Emberhold")
    {
        var town = new Town(name, new Ruler("Misi", RulerTitle.King), Clock);
        town.Build(BuildingType.Farm, town.FindFreePositionNearCenter()!.Value);
        town.AddQuest("Water the plants", QuestSize.Small);
        return town;
    }

    [Fact]
    public void WriteAndRead_GivesTheSameTown()
    {
        var town = CreateTown();

        var loaded = Backup.Read(Backup.Write(town), Clock);

        Assert.Equal(town.FullTitle, loaded.FullTitle);
        Assert.Equal(town.Gold, loaded.Gold);
        Assert.Equal(town.Buildings[0].Position, loaded.Buildings[0].Position);
        Assert.Equal("Water the plants", Assert.Single(loaded.Quests).Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{\"name\":\"some other app\",\"version\":\"1.0\"}")]
    public void OtherFiles_AreRefused(string text)
    {
        Assert.Throws<BackupException>(() => Backup.Read(text));
    }

    [Fact]
    public void BackupFromANewerApp_IsRefused()
    {
        string text = Backup.Write(CreateTown())
            .Replace($"\"Version\":{TownSnapshot.CurrentVersion}", "\"Version\":9999");

        var error = Assert.Throws<BackupException>(() => Backup.Read(text));
        Assert.Contains("newer", error.Message);
    }

    [Theory]
    [InlineData("Emberhold", "TaskKeep-Emberhold-2026-12-30.json")]
    [InlineData("Aura & Misi's Town", "TaskKeep-AuraMisisTown-2026-12-30.json")]
    [InlineData("???", "TaskKeep-Kingdom-2026-12-30.json")]
    public void FileName_IsSafe(string townName, string expected)
    {
        Assert.Equal(expected, Backup.FileNameFor(CreateTown(townName)));
    }
}
