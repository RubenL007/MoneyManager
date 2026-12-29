using MoneyManager.Data.Models.Subscriptions;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface.Subscriptions
{
    public interface ISubscription
    {
        ResponseData CreateSubscription(SubscriptionModel Subscription);
        ResponseData UpdateSubscription(SubscriptionModel Subscription);
        ResponseData<SubscriptionModel> GetSubscription(Guid id);
        Task<ResponseData<List<SubscriptionModel>>> SearchSubscriptionsAsync(CancellationToken cancellationToken = default);
        ResponseData DeleteSubscription(Guid id);

    }
}
