using MoneyManager.Data.Models.Balance;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface IBalance
    {
        Task<ResponseData> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default);
        Task<ResponseData<BalanceModel>> GetBalanceAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<BalanceModel>>> SearchBalancesAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteBalanceAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
