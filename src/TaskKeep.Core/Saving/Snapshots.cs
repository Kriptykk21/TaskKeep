using TaskKeep.Core.Buildings;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Quests;

namespace TaskKeep.Core.Saving;

// Simple data copies of the game, used only for saving and loading.

public record QuestSnapshot(
    Guid Id,
    string Title,
    QuestSize Size,
    DateTime CreatedAt,
    bool IsCompleted,
    DateTime? CompletedAt,
    int GoldEarned);

public record BuildingSnapshot(
    BuildingType Type,
    int Level);

public record TownSnapshot(
    int Version,
    string Name,
    string RulerName,
    RulerTitle RulerTitle,
    int Gold,
    List<QuestSnapshot> Quests,
    List<BuildingSnapshot> Buildings)
{
    public const int CurrentVersion = 1;
}