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
    int GoldEarned,
    string? ProofPhoto = null);   // NEW in version 2. Old saves don't have it, so it defaults to null.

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
    // Version 1: first release. Version 2: added photo proof on quests.
    public const int CurrentVersion = 2;
}