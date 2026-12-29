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

        #region CreateSeller(SellerModel seller)
        public ResponseData CreateSeller(SellerModel seller) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(seller.Name) is { } error) return ResponseData.Failure(error);

                seller.UserId = userId;
                _sellersCollection.InsertOne(seller);
                return new ResponseData();
            });
        #endregion

        #region UpdateSeller(SellerModel seller)
        public ResponseData UpdateSeller(SellerModel seller) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(seller.Name) is { } error) return ResponseData.Failure(error);

                seller.UserId = userId;
                var result = _sellersCollection.ReplaceOne(
                    item => item.UserId == userId && item.Id == seller.Id, seller);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Seller not found.");
            });
        #endregion

        #region SellerModel GetSeller(Guid id)
        public ResponseData<SellerModel> GetSeller(Guid id) =>
            _operations.Run<ResponseData<SellerModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _sellersCollection.Find(s => s.UserId == userId
                                               && s.Id == id).FirstOrDefault();
                return ResponseData<SellerModel>.Required(item, "Seller not found.");
            });
        #endregion

        public Task<ResponseData<List<SellerModel>>> SearchSellersAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<SellerModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync();
                var data = await _sellersCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<SellerModel>> { Data = data };
            });

        #region DeleteSeller(Guid id)
        public ResponseData DeleteSeller(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _sellersCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Seller not found.");
            });
        #endregion
    }
}
