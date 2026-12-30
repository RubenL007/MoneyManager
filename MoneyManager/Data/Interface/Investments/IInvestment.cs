using MoneyManager.Data.Models.Investments;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface.Investments
{
    public interface IInvestment
    {
        Task<ResponseData> CreateInvestmentAsync(InvestmentModel investment, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateInvestmentAsync(InvestmentModel investment, CancellationToken cancellationToken = default);
        Task<ResponseData<InvestmentModel>> GetInvestmentAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<InvestmentModel>>> SearchInvestmentsAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteInvestmentAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
