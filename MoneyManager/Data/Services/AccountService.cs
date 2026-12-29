using MoneyManager.Data.Interface;
using MoneyManager.Data.Models;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services
{
    public class AccountService : IAccount
    {
        private readonly IMongoCollection<AccountModel> _accountsCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public AccountService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _accountsCollection = database.GetCollection<AccountModel>("Accounts");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        #region CreateAccount(AccountModel account)
        public ResponseData CreateAccount(AccountModel account) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(account.Name) is { } error) return ResponseData.Failure(error);

                account.UserId = userId;
                _accountsCollection.InsertOne(account);
                return new ResponseData();
            });
        #endregion

        #region UpdateAccount(AccountModel account)
        public ResponseData UpdateAccount(AccountModel account) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(account.Name) is { } error) return ResponseData.Failure(error);

                account.UserId = userId;
                var result = _accountsCollection.ReplaceOne(
                    item => item.UserId == userId && item.Id == account.Id, account);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Account not found.");
            });
        #endregion

        #region AccountModel GetAccount(Guid id)
        public ResponseData<AccountModel> GetAccount(Guid id) =>
            _operations.Run<ResponseData<AccountModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _accountsCollection.Find(a => a.UserId == userId
                                                && a.Id == id).FirstOrDefault();
                return ResponseData<AccountModel>.Required(item, "Account not found.");
            });
        #endregion

        public Task<ResponseData<List<AccountModel>>> SearchAccountsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<AccountModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync();
                var data = await _accountsCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<AccountModel>> { Data = data };
            });

        #region DeleteAccount(Guid id)
        public ResponseData DeleteAccount(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _accountsCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Account not found.");
            });
        #endregion
    }
}
