using System.Diagnostics.CodeAnalysis;
using Radzen;

namespace MoneyManager.Shared;

internal static class NotificationExtensions
{
    public static bool TryRead<T>(this NotificationService notifications, ResponseData<T> response,
        [NotNullWhen(true)] out T? data, out string? error) where T : class
    {
        if (notifications.ShowResponse(response) && response.Data is not null)
        {
            data = response.Data;
            error = null;
            return true;
        }

        data = null;
        error = response.Errors.FirstOrDefault() ?? "Could not load the requested data.";
        return false;
    }

    public static bool ShowResponse(this NotificationService notifications, ResponseData response)
    {
        foreach (var error in response.Errors)
            notifications.Notify(NotificationSeverity.Error, "Error", error, 5000);
        foreach (var warning in response.Warnings)
            notifications.Notify(NotificationSeverity.Warning, "Warning", warning, 5000);
        foreach (var message in response.InformationMessages)
            notifications.Notify(NotificationSeverity.Info, "Information", message, 5000);

        return response.Success;
    }
}