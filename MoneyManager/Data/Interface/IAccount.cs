using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface IAccount
    {
        Task<ResponseData> CreateAccountAsync(AccountModel account, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateAccountAsync(AccountModel account, CancellationToken cancellationToken = default);
        Task<ResponseData<AccountModel>> GetAccountAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<AccountModel>>> SearchAccountsAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteAccountAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
