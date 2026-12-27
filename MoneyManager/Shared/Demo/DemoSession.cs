using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Options;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Shared.Demo;

public sealed class DemoSession(
    IMongoClient client,
    IOptions<MongoDbSettings> settings,
    UserAuthenticationService authentication,
    ProtectedSessionStorage storage,
    ILogger<DemoSession> logger) : IUserAuthentication
{
    private const string Key = "MoneyManager.Demo";
    private sealed record Ticket(string Owner, Guid SessionId);
    private Ticket? current;
    private bool ready;

    public bool IsActive => current is not null;
    private string DatabaseName => settings.Value.DatabaseName;
    public IMongoDatabase Database => ready
        ? client.GetDatabase(IsActive ? DemoName : DatabaseName)
        : throw new InvalidOperationException("The data session has not been initialized.");

    private string DemoName => !string.IsNullOrWhiteSpace(DatabaseName)
        ? settings.Value.DemoDatabaseName
        : throw new InvalidOperationException("A database name is required.");

    public async Task InitializeAsync()
    {
        if (ready) return;
        var owner = await authentication.GetCurrentUserIdAsync();
        var result = await storage.GetAsync<Ticket>(Key);
        if (result.Success && result.Value is { } ticket && ticket.Owner == owner)
        {
            current = ticket;
        }
        ready = true;
    }

    public string GetCurrentUserId() => ResolveOwner(authentication.GetCurrentUserId());

    public async Task<string> GetCurrentUserIdAsync() =>
        ResolveOwner(await authentication.GetCurrentUserIdAsync());

    private string ResolveOwner(string owner)
    {
        if (!ready || (current is not null && current.Owner != owner))
            throw new UnauthorizedAccessException("Invalid data session.");

        return current is null ? owner : current.SessionId.ToString("N");
    }

    // Keep this circuit bound to its original database until the full page reload.
    public async Task StartAsync()
    {
        var owner = await authentication.GetCurrentUserIdAsync();
        ResolveOwner(owner);
        var next = new Ticket(owner, Guid.NewGuid());
        var database = client.GetDatabase(DemoName);
        try
        {
            await new DemoData().SeedAsync(database, next.SessionId);
            if (await authentication.GetCurrentUserIdAsync() != owner)
                throw new UnauthorizedAccessException("The authenticated user changed.");
            await storage.SetAsync(Key, next);
        }
        catch
        {
            await RemoveExamplesAsync(next.SessionId);
            throw;
        }

        if (current is not null) await RemoveExamplesAsync(current.SessionId);
    }

    public async Task ExitAsync()
    {
        if (current is null) return;
        await GetCurrentUserIdAsync();
        await storage.DeleteAsync(Key);
        await RemoveExamplesAsync(current.SessionId);
    }

    private async Task RemoveExamplesAsync(Guid sessionId)
    {
        try
        {
            var database = client.GetDatabase(DemoName);
            var filter = new MongoDB.Bson.BsonDocument(nameof(Tenantable.UserId), sessionId.ToString("N"));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            foreach (var name in DemoData.Collections)
            {
                await database.GetCollection<MongoDB.Bson.BsonDocument>(name).DeleteManyAsync(filter, timeout.Token);
            }
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException or OperationCanceledException)
        {
            logger.LogWarning("Demo cleanup failed ({ErrorType}).", ex.GetType().Name);
        }
    }
}
