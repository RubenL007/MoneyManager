using MoneyManager.Data.Models.Balance;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface IBalance
    {
        Task<ResponseData> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default);
        ResponseData<BalanceModel> GetBalance(Guid id);
        ResponseData<List<BalanceModel>> SearchBalances();
        ResponseData DeleteBalance(Guid id);
    }
}
