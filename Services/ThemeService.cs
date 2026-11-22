using Microsoft.JSInterop;

namespace Koinu.Services;

/// <summary>
/// Light / dark mode for this browser tab. The choice is saved in the browser
/// (wwwroot/js/theme.js), so it stays after a reload.
/// Used by: MainLayout (moon/sun button) and Settings (Dark mode switch).
/// </summary>
public class ThemeService(IJSRuntime js)
{
    public bool IsDark { get; private set; }

    /// <summary>Fires when the theme changes so the layout and Settings both update.</summary>
    public event Action? Changed;

    private bool _loaded;

    /// <summary>Reads the saved choice. Call it after the first render (JavaScript isn't ready before).</summary>
    public async Task LoadAsync()
    {
        if (_loaded) return;
        IsDark = await js.InvokeAsync<string>("koinuTheme.get") == "dark";
        _loaded = true;
        Changed?.Invoke();
    }

    public async Task SetDarkAsync(bool dark)
    {
        IsDark = dark;
        await js.InvokeVoidAsync("koinuTheme.set", dark ? "dark" : "light");
        Changed?.Invoke();
    }

    public Task ToggleAsync() => SetDarkAsync(!IsDark);
}
