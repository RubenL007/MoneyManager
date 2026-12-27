using MoneyManager.Data.Interface;
using MoneyManager.Data.Models.Balance;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services
{
    public class BalanceService : IBalance
    {
        private readonly IMongoCollection<BalanceModel> _balancesCollection;
        private readonly IUserAuthentication _userAuthentication;
        private IAccount AccountService;

        public BalanceService(IMongoDatabase database, IUserAuthentication userAuthentication, IAccount accountService)
        {
            _balancesCollection = database.GetCollection<BalanceModel>("Balances");
            _userAuthentication = userAuthentication;
            AccountService = accountService;
        }

        internal static Task CreateDateIndexAsync(IMongoCollection<BalanceModel> balances, CancellationToken cancellationToken)
        {
            var keys = Builders<BalanceModel>.IndexKeys.Ascending(b => b.UserId).Ascending(b => b.Date);
            var options = new CreateIndexOptions<BalanceModel>
            {
                Name = "UniqueUserDate",
                Unique = true,
                PartialFilterExpression = Builders<BalanceModel>.Filter.Type(b => b.Date, MongoDB.Bson.BsonType.Document)
            };
            return balances.Indexes.CreateOneAsync(new CreateIndexModel<BalanceModel>(keys, options),
                cancellationToken: cancellationToken);
        }

        public async Task<bool> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            balance.Date = BalanceModel.NormalizeDate(balance.Date);
            // DateTimeOffset stores local ticks in the document or in the first item of a legacy array.
            var start = balance.Date.Ticks;
            var end = start + TimeSpan.TicksPerDay;
            var filter = Builders<BalanceModel>.Filter;
            FilterDefinition<BalanceModel> OnDay(string field) => filter.Gte(field, start) & filter.Lt(field, end);
            var sameDay = OnDay("Date.Ticks") | OnDay("Date.0");
            if (await _balancesCollection.Find(filter.Eq(b => b.UserId, userId) & sameDay).AnyAsync(cancellationToken))
                return false;

            await CreateDateIndexAsync(_balancesCollection, cancellationToken);
            balance.Accounts = await AccountService.SearchAccountsAsync(cancellationToken);
            balance.UserId = userId;
            try
            {
                await _balancesCollection.InsertOneAsync(balance, cancellationToken: cancellationToken);
                return true;
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                return false;
            }
        }

        public async Task<bool> UpdateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            var filter = Builders<BalanceModel>.Filter;
            var legacyDate = filter.Eq("Date.0", balance.Date.Ticks)
                & filter.Eq("Date.1", (int)balance.Date.Offset.TotalMinutes);
            var result = await _balancesCollection.UpdateOneAsync(
                filter.Eq(b => b.UserId, userId) & filter.Eq(b => b.Id, balance.Id)
                & (filter.Eq(b => b.Date, balance.Date) | legacyDate),
                Builders<BalanceModel>.Update.Set(b => b.Accounts, balance.Accounts),
                cancellationToken: cancellationToken);
            return result.MatchedCount == 1;
        }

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

            return _balancesCollection.Find(a => a.UserId == userId).ToList().OrderByDescending(b => b.Date.Date).ToList();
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
