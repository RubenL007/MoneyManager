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

        #region CreateAccountAsync
        public Task<ResponseData> CreateAccountAsync(AccountModel account, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(account.Name) is { } error) return ResponseData.Failure(error);

                account.UserId = userId;
                await _accountsCollection.InsertOneAsync(account, cancellationToken: cancellationToken);
                return new ResponseData();
            });
        #endregion

        #region UpdateAccountAsync
        public Task<ResponseData> UpdateAccountAsync(AccountModel account, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(account.Name) is { } error) return ResponseData.Failure(error);

                account.UserId = userId;
                var result = await _accountsCollection.ReplaceOneAsync(
                    item => item.UserId == userId && item.Id == account.Id, account, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Account not found.");
            });
        #endregion

        #region GetAccountAsync
        public Task<ResponseData<AccountModel>> GetAccountAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<AccountModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var item = await _accountsCollection.Find(a => a.UserId == userId
                                                && a.Id == id).FirstOrDefaultAsync(cancellationToken);
                return ResponseData<AccountModel>.Required(item, "Account not found.");
            });
        #endregion

        public Task<ResponseData<List<AccountModel>>> SearchAccountsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<AccountModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var data = await _accountsCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<AccountModel>> { Data = data };
            });

        #region DeleteAccountAsync
        public Task<ResponseData> DeleteAccountAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _accountsCollection.DeleteOneAsync(item => item.UserId == userId && item.Id == id, cancellationToken: cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Account not found.");
            });
        #endregion
    }
}
