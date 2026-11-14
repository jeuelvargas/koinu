using Koinu.Models;
using Koinu.Services;
using Microsoft.AspNetCore.Components;

namespace Koinu.Components;

/// <summary>
/// Base class for every signed-in page (Dashboard, Expenses, Savings, Goal Details...).
/// It loads the student first, then calls LoadAsync(), so each page only writes
/// its own loading code. Use it with:  @inherits AppPage
/// </summary>
public abstract class AppPage : ComponentBase
{
    [Inject] protected AppState State { get; set; } = default!;
    [Inject] protected ToastService Toast { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

    /// <summary>The signed-in student.</summary>
    protected UserProfile User => State.User!;

    /// <summary>False until the page data has loaded (show "Loading…" meanwhile).</summary>
    protected bool Ready { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        await State.EnsureLoadedAsync();
        if (State.User is null)
        {
            Nav.NavigateTo("/login");
            return;
        }
        await LoadAsync();
        Ready = true;
    }

    /// <summary>Load this page's data. Called again after saving to refresh the screen.</summary>
    protected abstract Task LoadAsync();

    /// <summary>Reloads this page AND the shared parts (sidebar, avatar).</summary>
    protected async Task ReloadAllAsync()
    {
        await State.RefreshAsync();
        await LoadAsync();
        StateHasChanged();
    }
}
