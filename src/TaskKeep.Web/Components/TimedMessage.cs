namespace TaskKeep.Web.Components;

/// <summary>
/// A message that hides itself after a few seconds, like the gold bar after building or finishing a quest.
/// Showing a new message restarts the timer. Key changes every time, so the pop-in and fade-out
/// animations play again even when the same text is shown twice.
/// </summary>
public sealed class TimedMessage : IDisposable
{
    // How long a message stays. The CSS fade-out starts half a second before the end.
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(3.5);

    private readonly Func<Task> _redraw;
    private CancellationTokenSource? _timer;

    public string? Text { get; private set; }

    public int Key { get; private set; }

    // redraw: what the page does to update itself (usually () => InvokeAsync(StateHasChanged)).
    public TimedMessage(Func<Task> redraw)
    {
        _redraw = redraw;
    }

    // Shows a message (or hides it with null) and starts the countdown again.
    public void Show(string? text)
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;

        Text = text;
        Key++;

        if (text is not null)
        {
            _timer = new CancellationTokenSource();
            _ = HideLaterAsync(_timer.Token);
        }
    }

    private async Task HideLaterAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(Duration, token);
            Text = null;
            await _redraw();
        }
        catch (TaskCanceledException)
        {
            // A newer message came, or the page closed: that one has its own timer.
        }
        catch (ObjectDisposedException)
        {
            // The page was closed while waiting.
        }
    }

    public void Dispose()
    {
        _timer?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }
}