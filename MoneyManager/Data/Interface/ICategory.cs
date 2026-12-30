using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface ICategory
    {
        Task<ResponseData> CreateCategoryAsync(CategoryModel category, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateCategoryAsync(CategoryModel category, CancellationToken cancellationToken = default);
        Task<ResponseData<CategoryModel>> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<CategoryModel>>> SearchCategoriesAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
