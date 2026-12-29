using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface ISeller
    {
        ResponseData CreateSeller(SellerModel seller);
        ResponseData UpdateSeller(SellerModel seller);
        ResponseData<SellerModel> GetSeller(Guid id);
        Task<ResponseData<List<SellerModel>>> SearchSellersAsync(CancellationToken cancellationToken = default);
        ResponseData DeleteSeller(Guid id);
    }
}
