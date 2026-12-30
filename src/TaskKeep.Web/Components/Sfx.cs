using Microsoft.JSInterop;

namespace TaskKeep.Web.Components;

/// <summary>The sound effects of the game. The names match the sounds in taskkeep.js.</summary>
public enum Sound
{
    Tap,
    Coin,
    Build,
    Upgrade,
    Harvest,
    Clear,
    Error,
    Fail,
    Fanfare,
    Chime,

    // Celebrations
    LevelUp,
    Masterwork,
    Streak,
    Coins,
    First,

    // The advisor says good morning, and mumbles while he talks
    Greet,
    Babble
}

/// <summary>
/// Plays sound effects through taskkeep.js. If sound doesn't work (old browser, the script is
/// missing), the game simply stays quiet: a sound must never break a button.
/// </summary>
public static class Sfx
{
    public static async Task PlayAsync(IJSRuntime js, Sound sound)
    {
        try
        {
            // "Coin" → "coin", the name used in taskkeep.js.
            await js.InvokeVoidAsync("taskKeep.play", sound.ToString().ToLowerInvariant());
        }
        catch (JSException)
        {
            // No sound, no problem.
        }
    }

    // Is the sound switched off on this device? (It's remembered in the browser, not in the save.)
    public static async Task<bool> IsMutedAsync(IJSRuntime js)
    {
        try
        {
            return await js.InvokeAsync<bool>("taskKeep.isMuted");
        }
        catch (JSException)
        {
            return false;
        }
    }

    // The background music has its own switch.
    public static async Task<bool> IsMusicOnAsync(IJSRuntime js)
    {
        try
        {
            return await js.InvokeAsync<bool>("taskKeep.isMusicOn");
        }
        catch (JSException)
        {
            return false;
        }
    }

    // Switches the music on or off and returns true when it is on now.
    public static async Task<bool> ToggleMusicAsync(IJSRuntime js)
    {
        try
        {
            return await js.InvokeAsync<bool>("taskKeep.toggleMusic");
        }
        catch (JSException)
        {
            return false;
        }
    }

    // Switches the sound on or off and returns true when it is now muted.
    public static async Task<bool> ToggleMuteAsync(IJSRuntime js)
    {
        try
        {
            return await js.InvokeAsync<bool>("taskKeep.toggleMute");
        }
        catch (JSException)
        {
            return false;
        }
    }
}