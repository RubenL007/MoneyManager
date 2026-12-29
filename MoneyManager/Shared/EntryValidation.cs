using MoneyManager.Data.Models.Subscriptions;

namespace MoneyManager.Shared;

internal static class EntryValidation
{
    internal static string? Name(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "Name is required." : null;

    internal static ResponseData ValidateSubscription(SubscriptionModel item)
    {
        var response = new ResponseData();
        foreach (var field in new[] { nameof(item.Name), nameof(item.RecurringInterval), nameof(item.RenewalDate), nameof(item.EndDate) })
        {
            if (Subscription(item, field) is { } error) response.Errors.Add(error);
        }
        return response;
    }

    internal static string? Subscription(SubscriptionModel item, string field)
    {
        if (field == nameof(item.Name) && Name(item.Name) is { } error)
            return error;
        if (field == nameof(item.RecurringInterval) && item.RecurringInterval < 1)
            return "The interval must be at least 1.";
        if (field == nameof(item.RenewalDate) && item.RenewalDate == default)
            return "Renewal date is required.";
        if (field == nameof(item.EndDate) && item.EndDate?.Date < item.StartDate?.Date)
            return "End date cannot be before start date.";
        return null;
    }
}