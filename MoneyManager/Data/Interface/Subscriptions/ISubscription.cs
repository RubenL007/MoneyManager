using MoneyManager.Data.Models.Subscriptions;

namespace MoneyManager.Data.Interface.Subscriptions
{
    public interface ISubscription
    {
        string CreateSubscription(SubscriptionModel Subscription);
        string UpdateSubscription(SubscriptionModel Subscription);
        SubscriptionModel GetSubscription(Guid id);
        Task<List<SubscriptionModel>> SearchSubscriptionsAsync(CancellationToken cancellationToken = default);
        string DeleteSubscription(Guid id);

    }
}
