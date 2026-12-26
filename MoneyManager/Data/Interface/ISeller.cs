using MoneyManager.Data.Models;

namespace MoneyManager.Data.Interface
{
    public interface ISeller
    {
        string CreateSeller(SellerModel seller);
        string UpdateSeller(SellerModel seller);
        SellerModel GetSeller(Guid id);
        Task<List<SellerModel>> SearchSellersAsync(CancellationToken cancellationToken = default);
        string DeleteSeller(Guid id);
    }
}
