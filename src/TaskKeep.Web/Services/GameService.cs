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

    public async Task StartNewGameAsync(string rulerName, RulerTitle title, string townName)
    {
        Town = new Town(townName, new Ruler(rulerName, title));
        await SaveAsync();
    }

    // Writes the current town into the browser's localStorage as JSON.
    // Returns false if saving failed, for example when the device storage is full.
    public async Task<bool> SaveAsync()
    {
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
        Town = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", SaveKey);
    }
}