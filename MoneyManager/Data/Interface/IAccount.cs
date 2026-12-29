using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface IAccount
    {
        ResponseData CreateAccount(AccountModel account);
        ResponseData UpdateAccount(AccountModel account);
        ResponseData<AccountModel> GetAccount(Guid id);
        Task<ResponseData<List<AccountModel>>> SearchAccountsAsync(CancellationToken cancellationToken = default);
        ResponseData DeleteAccount(Guid id);
    }
}
