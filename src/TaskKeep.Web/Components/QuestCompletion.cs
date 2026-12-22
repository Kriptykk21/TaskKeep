using TaskKeep.Core.Quests;

namespace TaskKeep.Web.Components;

// What a QuestCard sends to the page: which quest, and an optional proof photo.
public record QuestCompletion(Quest Quest, string? Photo);