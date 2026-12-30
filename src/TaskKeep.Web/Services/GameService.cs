using System.Text.Json;
using Microsoft.JSInterop;
using TaskKeep.Core.Kingdom;
using TaskKeep.Core.Saving;

namespace TaskKeep.Web.Services;

// Holds the one game that every page shares, and saves it on the device.
public class GameService
{
    private const string SaveKey = "taskkeep-save";
    private readonly IJSRuntime _js;

    // Blazor gives us IJSRuntime automatically (constructor injection).
    public GameService(IJSRuntime js)
    {
        _js = js;
    }

    public Town? Town { get; private set; }

    public bool HasTown => Town is not null;

    // ---------- Visiting the sample town ----------

    // The player's own town while they look at the sample town (null if they don't have one yet).
    private Town? _ownTown;

    public bool IsVisiting { get; private set; }

    // Does the player have a town of their own to go back to?
    public bool HasOwnTown => IsVisiting ? _ownTown is not null : HasTown;

    // Tells the layout to show or hide its "Sample town" bar.
    public event Action? VisitingChanged;

    // Shows the sample town. Nothing that happens there is saved, so the player's own town is safe.
    public void VisitSampleTown()
    {
        if (IsVisiting)
        {
            return;
        }

        _ownTown = Town;
        Town = SampleTown.Create();
        IsVisiting = true;
        VisitingChanged?.Invoke();
    }

    // Back to the player's own town, or to none.
    public void LeaveSampleTown()
    {
        if (!IsVisiting)
        {
            return;
        }

        Town = _ownTown;
        _ownTown = null;
        IsVisiting = false;
        VisitingChanged?.Invoke();
    }

    public async Task StartNewGameAsync(string rulerName, RulerTitle title, string townName, Avatar? avatar = null)
    {
        LeaveSampleTown();
        Town = new Town(townName, new Ruler(rulerName, title));
        if (avatar is not null)
        {
            Town.ChangeAvatar(avatar);
        }

        await SaveAsync();
    }

    // Writes the current town into the browser's localStorage as JSON.
    // Returns false if saving failed, for example when the device storage is full.
    public async Task<bool> SaveAsync()
    {
        // The sample town is never written over the player's own save.
        if (IsVisiting)
        {
            return true;
        }

        if (Town is null)
        {
            return false;
        }

        try
        {
            string json = JsonSerializer.Serialize(Town.ToSnapshot());
            await _js.InvokeVoidAsync("localStorage.setItem", SaveKey, json);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    // Reads the saved town, if there is one.
    public async Task LoadAsync()
    {
        string? json = await _js.InvokeAsync<string?>("localStorage.getItem", SaveKey);
        if (string.IsNullOrEmpty(json))
        {
            return;
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<TownSnapshot>(json);
            if (snapshot is not null)
            {
                Town = Town.FromSnapshot(snapshot);
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            // A broken save shouldn't crash the app: start fresh instead.
            Town = null;
        }
    }

    // Replaces the current town with one from a backup.
    // If it doesn't fit into the storage, the old town stays and this returns false.
    public async Task<bool> RestoreAsync(Town town)
    {
        LeaveSampleTown();
        var previous = Town;
        Town = town;

        if (await SaveAsync())
        {
            return true;
        }

        Town = previous;
        return false;
    }

    // Deletes the save and starts over.
    public async Task ResetAsync()
    {
        // Only the player's own town can be deleted, and only from there.
        if (IsVisiting)
        {
            return;
        }

        Town = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", SaveKey);
    }
}