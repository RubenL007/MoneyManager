using Microsoft.Extensions.Options;
using MoneyManager.Data.Interface;
using MoneyManager.Data.Models;
using MoneyManager.Data.Models.Balance;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services
{
    public class BalanceService : IBalance
    {
        private readonly IMongoCollection<BalanceModel> _balancesCollection;
        private readonly IUserAuthentication _userAuthentication;
        private IAccount AccountService;

        public BalanceService(IMongoClient mongoClient, IOptions<MongoDbSettings> settings, IUserAuthentication userAuthentication, IAccount accountService)
        {
            var database = mongoClient.GetDatabase(settings.Value.DatabaseName);
            _balancesCollection = database.GetCollection<BalanceModel>("Balances");
            _userAuthentication = userAuthentication;
            AccountService = accountService;
        }

        public async Task<bool> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            var start = new DateTime(balance.Date.Year, balance.Date.Month, 1);
            var end = start.AddMonths(1);
            var exists = await _balancesCollection.Find(b => b.UserId == userId &&
                (b.Id == balance.Id || (b.Date >= start && b.Date < end))).AnyAsync(cancellationToken);
            if (exists) return false;

            balance.Accounts = await AccountService.SearchAccountsAsync(cancellationToken);
            balance.UserId = userId;
            await _balancesCollection.InsertOneAsync(balance, cancellationToken: cancellationToken);
            return true;
        }

        #region UpdateBalance(BalanceModel balance)
        public string UpdateBalance(BalanceModel balance)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_balancesCollection.Find(a => a.UserId == userId
                                           && a.Id == balance.Id).Any())
            {
                balance.UserId = userId;
                _balancesCollection.ReplaceOne(a => a.UserId == userId 
                                                 && a.Id == balance.Id, balance);
                return "Balance updated sucessfully.";
            }
            else
            {
                return "The balance could not be found.";
            }
        }
        #endregion

        #region BalanceModel GetBalance(Guid id)
        public BalanceModel GetBalance(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _balancesCollection.Find(a => a.UserId == userId
                                              && a.Id == id).FirstOrDefault();
        }
        #endregion

        #region List<BalanceModel> SearchBalances()
        public List<BalanceModel> SearchBalances()
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _balancesCollection.Find(a => a.UserId == userId).ToList().OrderByDescending(b => b.Date).ToList();
        }
        #endregion

        #region DeleteBalance(Guid id)
        public string DeleteBalance(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_balancesCollection.Find(a => a.UserId == userId 
                                           && a.Id == id).Any())
            {
                _balancesCollection.DeleteOne(a => a.UserId == userId 
                                                && a.Id == id);
                return "Deleted with success.";
            }
            else
            {
                return "The balance could not be found.";
            }
        } 
        #endregion
    }
}
