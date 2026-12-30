using Microsoft.Extensions.Time.Testing;
using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;
using TaskKeep.Core.Saving;

namespace TaskKeep.Core.Tests.Buildings;

public class BankTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero));

    private Town CreateTown(int bankLevel = 1)
    {
        var town = Town.FromSnapshot(
            new Town("Emberhold", new Ruler("Misi", RulerTitle.King), _clock).ToSnapshot() with { Gold = 100_000 },
            _clock);

        if (bankLevel > 0)
        {
            var bank = town.Build(BuildingType.Bank, town.FindFreePositionNearCenter()!.Value);
            while (bank.Level < bankLevel) town.UpgradeBuilding(bank.Id);
        }

        return town;
    }

    private void NextDay(Town town, int days = 1)
    {
        _clock.Advance(TimeSpan.FromDays(days));
        town.CheckDeadlines();   // what the app does all the time
    }

    // Completes this many quests and returns how many of them gave gold.
    private static int Complete(Town town, int count, QuestSize size = QuestSize.Small) =>
        Enumerable.Range(0, count).Count(_ => town.CompleteQuest(town.AddQuest("Quest", size).Id) > 0);

    [Fact]
    public void WithoutABank_NothingIsSaved()
    {
        var town = CreateTown(bankLevel: 0);

        NextDay(town);

        Assert.Equal(0, town.SavedRewards(QuestSize.Small));
        Assert.Equal(5, Complete(town, 8));
    }

    [Fact]
    public void NewBank_IsEmpty_AndFillsOverNight()
    {
        var town = CreateTown();
        Assert.Equal(0, town.SavedRewards(QuestSize.Small));

        Complete(town, 4);   // one of five is left over
        NextDay(town);
        Assert.Equal(1, town.SavedRewards(QuestSize.Small));

        NextDay(town);       // five left over, but only two fit
        Assert.Equal(2, town.SavedRewards(QuestSize.Small));
    }

    [Fact]
    public void BusyDay_IsPaidFromTheVault_AfterTheDailyLimit()
    {
        var town = CreateTown(bankLevel: 2);   // room for 4 small and 1 medium
        NextDay(town);

        Assert.Equal(5, Complete(town, 5));
        Assert.Equal(4, town.SavedRewards(QuestSize.Small));   // not touched yet

        Assert.Equal(4, Complete(town, 6));                    // 4 from the vault, then nothing
        Assert.Equal(0, town.SavedRewards(QuestSize.Small));

        Assert.Equal(3, Complete(town, 5, QuestSize.Medium));  // 2 + 1
    }

    [Fact]
    public void WhoUsesEverythingEveryDay_SavesNothing()
    {
        var town = CreateTown(bankLevel: 5);

        for (int day = 0; day < 3; day++)
        {
            Assert.Equal(5, Complete(town, 7));
            NextDay(town);
            Assert.Equal(0, town.SavedRewards(QuestSize.Small));
        }
    }

    [Fact]
    public void Habits_CountToo_AndCanBePaidFromTheVault()
    {
        var town = CreateTown();
        town.Build(BuildingType.Tavern, town.FindFreePositionNearCenter()!.Value);
        var habit = town.AddHabit("Drink water", QuestSize.Small);

        town.CompleteHabit(habit.Id);
        Complete(town, 3);
        NextDay(town);
        Assert.Equal(1, town.SavedRewards(QuestSize.Small));   // 5 − 1 habit − 3 quests

        Complete(town, 5);
        Assert.True(town.CompleteHabit(habit.Id) > 0);
        Assert.Equal(0, town.SavedRewards(QuestSize.Small));
    }

    [Fact]
    public void AfterAHoliday_TheVaultIsFull_ButNotMore()
    {
        var town = CreateTown(bankLevel: 5);

        NextDay(town, days: 400);

        foreach (var size in Enum.GetValues<QuestSize>())
        {
            Assert.Equal(town.VaultSize(size), town.SavedRewards(size));
        }

        Assert.Equal(10, town.SavedRewards(QuestSize.Small));
        Assert.Equal(4, town.SavedRewards(QuestSize.Medium));
        Assert.Equal(2, town.SavedRewards(QuestSize.Big));
    }

    [Fact]
    public void FinishedQuest_CantBePaidTwiceFromTheVault()
    {
        var town = CreateTown();
        NextDay(town);
        Complete(town, 5);
        var quest = town.AddQuest("Once", QuestSize.Small);
        town.CompleteQuest(quest.Id);

        Assert.Throws<InvalidOperationException>(() => town.CompleteQuest(quest.Id));
        Assert.Equal(1, town.SavedRewards(QuestSize.Small));
    }

    [Fact]
    public void Save_KeepsTheVault_AndOldSavesHaveNone()
    {
        var town = CreateTown();
        NextDay(town, days: 3);

        var loaded = Town.FromSnapshot(town.ToSnapshot(), _clock);
        Assert.Equal(2, loaded.SavedRewards(QuestSize.Small));

        var old = Town.FromSnapshot(CreateTown(bankLevel: 0).ToSnapshot() with { Version = 20, Bank = null }, _clock);
        Assert.Equal(0, old.SavedRewards(QuestSize.Small));
        Assert.Null(old.ToSnapshot().Bank);
    }

    [Fact]
    public void BrokenSave_CantHoldMoreThanTheBiggestBank()
    {
        var data = CreateTown().ToSnapshot() with { Bank = new BankSnapshot(_clock.GetLocalNow().Date, 9999, -5, 50) };

        var town = Town.FromSnapshot(data, _clock);

        Assert.Equal(10, town.SavedRewards(QuestSize.Small));
        Assert.Equal(0, town.SavedRewards(QuestSize.Medium));
        Assert.Equal(2, town.SavedRewards(QuestSize.Big));
    }
}
