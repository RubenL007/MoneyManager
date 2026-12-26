using MoneyManager.Data.Models;

namespace MoneyManager.Data.Interface
{
    public interface ICategory
    {
        string CreateCategory(CategoryModel category);
        string UpdateCategory(CategoryModel category);
        CategoryModel GetCategory(Guid id);
        Task<List<CategoryModel>> SearchCategoriesAsync(CancellationToken cancellationToken = default);
        string DeleteCategory(Guid id);
    }
}
