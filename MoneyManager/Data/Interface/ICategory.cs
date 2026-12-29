using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface ICategory
    {
        ResponseData CreateCategory(CategoryModel category);
        ResponseData UpdateCategory(CategoryModel category);
        ResponseData<CategoryModel> GetCategory(Guid id);
        Task<ResponseData<List<CategoryModel>>> SearchCategoriesAsync(CancellationToken cancellationToken = default);
        ResponseData DeleteCategory(Guid id);
    }
}
