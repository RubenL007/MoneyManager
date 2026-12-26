using MoneyManager.Data.Models.Balance;

namespace MoneyManager.Data.Interface
{
    public interface IBalance
    {
        Task<bool> CreateBalanceAsync(BalanceModel balance, CancellationToken cancellationToken = default);
        string UpdateBalance(BalanceModel balance);
        BalanceModel GetBalance(Guid id);
        List<BalanceModel> SearchBalances();
        string DeleteBalance(Guid id);
    }
}