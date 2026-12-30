using MoneyManager.Data.Interface;
using MoneyManager.Data.Models;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services
{
    public class SellerService : ISeller
    {
        private readonly IMongoCollection<SellerModel> _sellersCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public SellerService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _sellersCollection = database.GetCollection<SellerModel>("Sellers");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        #region CreateSellerAsync
        public Task<ResponseData> CreateSellerAsync(SellerModel seller, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(seller.Name) is { } error) return ResponseData.Failure(error);

                seller.UserId = userId;
                await _sellersCollection.InsertOneAsync(seller, cancellationToken: cancellationToken);
                return new ResponseData();
            });
        #endregion

        #region UpdateSellerAsync
        public Task<ResponseData> UpdateSellerAsync(SellerModel seller, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(seller.Name) is { } error) return ResponseData.Failure(error);

                seller.UserId = userId;
                var result = await _sellersCollection.ReplaceOneAsync(
                    item => item.UserId == userId && item.Id == seller.Id, seller, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Seller not found.");
            });
        #endregion

        #region GetSellerAsync
        public Task<ResponseData<SellerModel>> GetSellerAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<SellerModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var item = await _sellersCollection.Find(s => s.UserId == userId
                                               && s.Id == id).FirstOrDefaultAsync(cancellationToken);
                return ResponseData<SellerModel>.Required(item, "Seller not found.");
            });
        #endregion

        public Task<ResponseData<List<SellerModel>>> SearchSellersAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<SellerModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var data = await _sellersCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<SellerModel>> { Data = data };
            });

        #region DeleteSellerAsync
        public Task<ResponseData> DeleteSellerAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _sellersCollection.DeleteOneAsync(item => item.UserId == userId && item.Id == id, cancellationToken: cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Seller not found.");
            });
        #endregion
    }
}
