using MoneyManager.Data.Models;

namespace MoneyManager.Data.Interface
{
    public interface IAccount
    {
        string CreateAccount(AccountModel account);
        string UpdateAccount(AccountModel account);
        AccountModel GetAccount(Guid id);
        Task<List<AccountModel>> SearchAccountsAsync(CancellationToken cancellationToken = default);
        string DeleteAccount(Guid id);
    }
}