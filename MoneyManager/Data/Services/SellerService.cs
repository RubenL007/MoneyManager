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
        private readonly IUserAuthentication _userAuthentication;

        public SellerService(IMongoDatabase database, IUserAuthentication userAuthentication)
        {
            _sellersCollection = database.GetCollection<SellerModel>("Sellers");

            _userAuthentication = userAuthentication;
        }

        #region CreateSeller(SellerModel seller)
        public string CreateSeller(SellerModel seller)
        {
            var userId = _userAuthentication.GetCurrentUserId();
            if (EntryValidation.Name(seller.Name) is { } error) return error;

            var sellerObj = _sellersCollection.Find(s => s.UserId == userId
                                                    && s.Id == seller.Id).FirstOrDefault();
            if (sellerObj == null)
            {
                seller.UserId = userId;
                _sellersCollection.InsertOne(seller);
                return "Seller saved sucessfully.";
            }
            else
            {
                return "An error has ocurred.";
            }
        }
        #endregion

        #region UpdateSeller(SellerModel seller)
        public string UpdateSeller(SellerModel seller)
        {
            var userId = _userAuthentication.GetCurrentUserId();
            if (EntryValidation.Name(seller.Name) is { } error) return error;

            if (_sellersCollection.Find(s => s.UserId == userId
                                        && s.Id == seller.Id).Any())
            {
                seller.UserId = userId;
                _sellersCollection.ReplaceOne(s => s.UserId == userId
                                              && s.Id == seller.Id, seller);
                return "Seller updated sucessfully.";
            }
            else
            {
                return "The seller could not be found.";
            }
        }
        #endregion

        #region SellerModel GetSeller(Guid id)
        public SellerModel GetSeller(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _sellersCollection.Find(s => s.UserId == userId
                                           && s.Id == id).FirstOrDefault();
        }
        #endregion

        public async Task<List<SellerModel>> SearchSellersAsync(CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            return await _sellersCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
        }

        #region DeleteSeller(Guid id)
        public string DeleteSeller(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_sellersCollection.Find(s => s.UserId == userId
                                        && s.Id == id).Any())
            {
                _sellersCollection.DeleteOne(s => s.UserId == userId
                                             && s.Id == id);
                return "Deleted with success.";
            }
            else
            {
                return "The seller could not be found.";
            }
        } 
        #endregion
    }
}
