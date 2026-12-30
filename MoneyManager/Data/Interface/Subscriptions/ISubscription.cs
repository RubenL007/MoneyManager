using MoneyManager.Data.Models.Subscriptions;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface.Subscriptions
{
    public interface ISubscription
    {
        Task<ResponseData> CreateSubscriptionAsync(SubscriptionModel Subscription, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateSubscriptionAsync(SubscriptionModel Subscription, CancellationToken cancellationToken = default);
        Task<ResponseData<SubscriptionModel>> GetSubscriptionAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<SubscriptionModel>>> SearchSubscriptionsAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteSubscriptionAsync(Guid id, CancellationToken cancellationToken = default);

    }
}
