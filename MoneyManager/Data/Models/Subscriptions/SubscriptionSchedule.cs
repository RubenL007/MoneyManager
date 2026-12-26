namespace MoneyManager.Data.Models.Subscriptions
{
    internal static class SubscriptionSchedule
    {
        public static DateTimeOffset? GetChargeDate(SubscriptionModel subscription, DateTimeOffset month)
        {
            DateTimeOffset charge;
            if (subscription.StartDate is { } start && start.Year == month.Year && start.Month == month.Month)
            {
                charge = start;
            }
            else
            {
                var renewal = subscription.RenewalDate;
                var months = (month.Year - renewal.Year) * 12 + month.Month - renewal.Month;
                var interval = subscription.RecurringUnit switch
                {
                    RecurringUnitEnum.Monthly => subscription.RecurringInterval,
                    RecurringUnitEnum.Yearly => 12L * subscription.RecurringInterval,
                    _ => 0
                };

                if (months < 0 || interval <= 0 || months % interval != 0) return null;

                // Always use the original day so a short month cannot shift later renewals.
                charge = renewal.AddMonths(months);
            }

            if (subscription.StartDate is { } first && charge.Date < first.Date) return null;
            if (subscription.EndDate is { } end && charge.Date > end.Date) return null;

            return charge;
        }
    }
}
