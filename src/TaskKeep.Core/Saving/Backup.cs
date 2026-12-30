using System.Text.Json;
using TaskKeep.Core.Kingdom;

namespace TaskKeep.Core.Saving;

/// <summary>Thrown when a backup file can't be used. The message is written for the player.</summary>
public class BackupException : Exception
{
    public BackupException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}

/// <summary>
/// Turns a town into the text of a backup file, and back again.
/// It is the same JSON as the normal save, so every old backup keeps working like every old save.
/// </summary>
public static class Backup
{
    public static string Write(Town town) => JsonSerializer.Serialize(town.ToSnapshot());

    public static Town Read(string text, TimeProvider? timeProvider = null)
    {
        TownSnapshot? data;

        try
        {
            data = JsonSerializer.Deserialize<TownSnapshot>(text);
        }
        catch (JsonException ex)
        {
            throw new BackupException("This file isn't a TaskKeep backup.", ex);
        }

        // Other JSON files can be read without an error, but then the important parts are missing.
        if (data is null || data.Version < 1 || string.IsNullOrWhiteSpace(data.Name) ||
            data.Quests is null || data.Buildings is null)
        {
            throw new BackupException("This file isn't a TaskKeep backup.");
        }

        if (data.Version > TownSnapshot.CurrentVersion)
        {
            throw new BackupException("This backup comes from a newer TaskKeep. Update the app first, then try again.");
        }

        try
        {
            return Town.FromSnapshot(data, timeProvider);
        }
        catch (Exception ex) when (ex is ArgumentException or NullReferenceException or InvalidOperationException)
        {
            throw new BackupException("This backup is damaged and can't be loaded.", ex);
        }
    }

    // "TaskKeep-Emberhold-2026-12-30.json". Characters that files can't have are left out.
    public static string FileNameFor(Town town)
    {
        string name = new(town.Name.Where(char.IsLetterOrDigit).ToArray());
        return $"TaskKeep-{(name.Length > 0 ? name : "Kingdom")}-{town.Now:yyyy-MM-dd}.json";
    }
}
