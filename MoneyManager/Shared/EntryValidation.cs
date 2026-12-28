using MoneyManager.Data.Models.Subscriptions;

namespace MoneyManager.Shared;

internal static class EntryValidation
{
    internal static string? Name(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "Name is required." : null;

    internal static string? Subscription(SubscriptionModel item, string? field = null)
    {
        if ((field is null or nameof(item.Name)) && Name(item.Name) is { } error)
            return error;
        if ((field is null or nameof(item.RecurringInterval)) && item.RecurringInterval < 1)
            return "The interval must be at least 1.";
        if ((field is null or nameof(item.RenewalDate)) && item.RenewalDate == default)
            return "Renewal date is required.";
        if ((field is null or nameof(item.EndDate)) && item.EndDate?.Date < item.StartDate?.Date)
            return "End date cannot be before start date.";
        return null;
    }
}