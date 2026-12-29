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

        #region CreateSubscription(SubscriptionModel subscription)
        public ResponseData CreateSubscription(SubscriptionModel subscription) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var validation = EntryValidation.ValidateSubscription(subscription);
                if (!validation.Success) return validation;

                subscription.UserId = userId;
                _subscriptionsCollection.InsertOne(subscription);
                return new ResponseData();
            });
        #endregion

        #region UpdateSubscription(SubscriptionModel Subscription)
        public ResponseData UpdateSubscription(SubscriptionModel subscription) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var validation = EntryValidation.ValidateSubscription(subscription);
                if (!validation.Success) return validation;

                subscription.UserId = userId;
                var result = _subscriptionsCollection.ReplaceOne(
                    item => item.UserId == userId && item.Id == subscription.Id, subscription);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Subscription not found.");
            });
        #endregion

        #region SubscriptionModel GetSubscription(Guid id)
        public ResponseData<SubscriptionModel> GetSubscription(Guid id) =>
            _operations.Run<ResponseData<SubscriptionModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _subscriptionsCollection.Find(a => a.UserId == userId
                                                       && a.Id == id).FirstOrDefault();
                return ResponseData<SubscriptionModel>.Required(item, "Subscription not found.");
            });
        #endregion

        public Task<ResponseData<List<SubscriptionModel>>> SearchSubscriptionsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<SubscriptionModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync();
                var data = await _subscriptionsCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<SubscriptionModel>> { Data = data };
            });

        #region DeleteSubscription(Guid id)
        public ResponseData DeleteSubscription(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _subscriptionsCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Subscription not found.");
            });
        #endregion
    }
}
