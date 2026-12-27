using MoneyManager.Data.Models.Subscriptions;
using MongoDB.Bson;

namespace MoneyManager.Shared;

// Capture the persisted values, including nested lists, independently of the editable objects.
internal sealed class EditSnapshot<T>(Func<T, Guid> getId) where T : Tenantable
{
    private readonly Dictionary<Guid, BsonDocument> originals = new();

    public void Reset(IEnumerable<T> items)
    {
        originals.Clear();
        foreach (var item in items) Capture(item);
    }

    public void Capture(T item) => originals[getId(item)] = Values(item);

    public bool IsNew(T item) => !originals.ContainsKey(getId(item));

    public bool HasChanges(T item) =>
        !originals.TryGetValue(getId(item), out var original) || !original.Equals(Values(item));

    private static BsonDocument Values(T item)
    {
        var document = item.ToBsonDocument();
        // This flag depends on the clock. EndDate already captures the user's edit.
        if (item is SubscriptionModel) document.Remove(nameof(SubscriptionModel.IsTerminated));
        return document;
    }
}