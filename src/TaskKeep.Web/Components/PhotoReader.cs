using Microsoft.AspNetCore.Components.Forms;

namespace TaskKeep.Web.Components;

/// <summary>
/// Turns a picked photo into a small JPEG stored as text ("data:image/jpeg;base64,…"),
/// so it can be saved in the phone's storage together with the game.
/// Used for quest pictures and for proof photos.
/// </summary>
public static class PhotoReader
{
    public static async Task<string> ToDataUrlAsync(IBrowserFile file, int maxSize)
    {
        // The browser shrinks the photo first, so a 4000 px phone photo becomes a few KB.
        var small = await file.RequestImageFileAsync("image/jpeg", maxSize, maxSize);

        await using var stream = small.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024);
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);

        return "data:image/jpeg;base64," + Convert.ToBase64String(memory.ToArray());
    }
}