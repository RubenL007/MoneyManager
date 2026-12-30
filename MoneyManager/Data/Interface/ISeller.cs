using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface ISeller
    {
        Task<ResponseData> CreateSellerAsync(SellerModel seller, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateSellerAsync(SellerModel seller, CancellationToken cancellationToken = default);
        Task<ResponseData<SellerModel>> GetSellerAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<SellerModel>>> SearchSellersAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteSellerAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
