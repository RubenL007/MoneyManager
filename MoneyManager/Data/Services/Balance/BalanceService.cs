using MoneyManager.Data.Interface;
using MoneyManager.Data.Models.Balance;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;
using MoneyManager.Shared;

namespace MoneyManager.Data.Services
{
    public class BalanceService : IBalance
    {
        private readonly IMongoCollection<BalanceModel> _balancesCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;
        private IAccount AccountService;

        public BalanceService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication, IAccount accountService)
        {
            _balancesCollection = database.GetCollection<BalanceModel>("Balances");
            _operations = operations;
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

        public Task<ResponseData> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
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
                    return ResponseData.Failure("A balance already exists for this day.");

                await CreateDateIndexAsync(_balancesCollection, cancellationToken);
                var accounts = await AccountService.SearchAccountsAsync(cancellationToken);
                if (!accounts.Success) return accounts;
                if (accounts.Data is null) return ResponseData.Failure("Could not load accounts.");
                balance.Accounts = accounts.Data;
                balance.UserId = userId;
                try
                {
                    await _balancesCollection.InsertOneAsync(balance, cancellationToken: cancellationToken);
                    return new ResponseData();
                }
                catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    return ResponseData.Failure("A balance already exists for this day.");
                }
            });

        public Task<ResponseData> UpdateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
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
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Balance not found.");
            });

        #region BalanceModel GetBalance(Guid id)
        public ResponseData<BalanceModel> GetBalance(Guid id) =>
            _operations.Run<ResponseData<BalanceModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _balancesCollection.Find(a => a.UserId == userId
                                                  && a.Id == id).FirstOrDefault();
                return ResponseData<BalanceModel>.Required(item, "Balance not found.");
            });
        #endregion

        #region List<BalanceModel> SearchBalances()
        public ResponseData<List<BalanceModel>> SearchBalances() =>
            _operations.Run<ResponseData<List<BalanceModel>>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var data = _balancesCollection.Find(a => a.UserId == userId).ToList().OrderByDescending(b => b.Date.Date).ToList();
                return new ResponseData<List<BalanceModel>> { Data = data };
            });
        #endregion

        #region DeleteBalance(Guid id)
        public ResponseData DeleteBalance(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _balancesCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Balance not found.");
            });
        #endregion
    }
}
