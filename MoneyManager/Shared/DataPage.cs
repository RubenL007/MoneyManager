using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MoneyManager.Shared;

public abstract class DataPage : ComponentBase, IDisposable
{
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private CancellationTokenSource? reads;
    private Guid? loadedId;
    protected virtual Guid? RecordId => null;
    protected bool Loading { get; private set; }
    protected bool Saving { get; private set; }
    protected CancellationToken ReadToken { get; private set; }

    protected abstract Task LoadAsync();

    protected sealed override async Task OnParametersSetAsync()
    {
        if (reads is not null && loadedId == RecordId) return;

        reads?.Cancel();
        reads?.Dispose();
        reads = new CancellationTokenSource();
        loadedId = RecordId;
        ReadToken = reads.Token;
        var token = ReadToken;
        Loading = true;
        try
        {
            await LoadAsync();
        }
        finally
        {
            if (!token.IsCancellationRequested) Loading = false;
        }
    }

    protected async Task<T> ReadAsync<T>(Func<CancellationToken, Task<T>> query)
    {
        var token = ReadToken;
        token.ThrowIfCancellationRequested();
        var result = await query(token);
        // A driver may finish a previous request just as the route changes.
        token.ThrowIfCancellationRequested();
        return result;
    }

    protected async Task<bool> ConfirmDeleteAsync(string target)
    {
        var token = ReadToken;
        var confirmed = await JS.InvokeAsync<bool>("confirm", token, $"Delete {target}?\nThis action cannot be undone.");
        return confirmed && !token.IsCancellationRequested;
    }

    protected async Task RunWriteAsync(Func<Task> write)
    {
        if (Loading || Saving || ReadToken.IsCancellationRequested) return;
        Saving = true;
        try
        {
            await write();
        }
        finally
        {
            Saving = false;
        }
    }

    public void Dispose()
    {
        reads?.Cancel();
        reads?.Dispose();
        reads = null;
        GC.SuppressFinalize(this);
    }
}
