using MoneyManager.Data.Interface.Subscriptions;
using MoneyManager.Data.Models.Subscriptions;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services.Subscriptions
{
    public class SubscriptionService : ISubscription
    {
        private readonly IMongoCollection<SubscriptionModel> _subscriptionsCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public SubscriptionService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _subscriptionsCollection = database.GetCollection<SubscriptionModel>("Subscriptions");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        #region CreateSubscriptionAsync
        public Task<ResponseData> CreateSubscriptionAsync(SubscriptionModel subscription, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var validation = EntryValidation.ValidateSubscription(subscription);
                if (!validation.Success) return validation;

                subscription.UserId = userId;
                await _subscriptionsCollection.InsertOneAsync(subscription, cancellationToken: cancellationToken);
                return new ResponseData();
            });
        #endregion

        #region UpdateSubscriptionAsync
        public Task<ResponseData> UpdateSubscriptionAsync(SubscriptionModel subscription, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var validation = EntryValidation.ValidateSubscription(subscription);
                if (!validation.Success) return validation;

                subscription.UserId = userId;
                var result = await _subscriptionsCollection.ReplaceOneAsync(
                    item => item.UserId == userId && item.Id == subscription.Id, subscription, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Subscription not found.");
            });
        #endregion

        #region GetSubscriptionAsync
        public Task<ResponseData<SubscriptionModel>> GetSubscriptionAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<SubscriptionModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var item = await _subscriptionsCollection.Find(a => a.UserId == userId
                                                       && a.Id == id).FirstOrDefaultAsync(cancellationToken);
                return ResponseData<SubscriptionModel>.Required(item, "Subscription not found.");
            });
        #endregion

        public Task<ResponseData<List<SubscriptionModel>>> SearchSubscriptionsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<SubscriptionModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var data = await _subscriptionsCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<SubscriptionModel>> { Data = data };
            });

        #region DeleteSubscriptionAsync
        public Task<ResponseData> DeleteSubscriptionAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _subscriptionsCollection.DeleteOneAsync(item => item.UserId == userId && item.Id == id, cancellationToken: cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Subscription not found.");
            });
        #endregion
    }
}
