using MoneyManager.Data.Models.Investments;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface.Investments
{
    public interface IInvestment
    {
        ResponseData CreateInvestment(InvestmentModel investment);
        ResponseData UpdateInvestment(InvestmentModel investment);
        ResponseData<InvestmentModel> GetInvestment(Guid id);
        ResponseData<List<InvestmentModel>> SearchInvestments();
        ResponseData DeleteInvestment(Guid id);
    }
}
