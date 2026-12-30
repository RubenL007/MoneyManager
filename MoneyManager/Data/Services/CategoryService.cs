using MoneyManager.Data.Interface;
using MoneyManager.Data.Models;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services
{
    public class CategoryService : ICategory
    {
        private readonly IMongoCollection<CategoryModel> _categoriesCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public CategoryService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _categoriesCollection = database.GetCollection<CategoryModel>("Categories");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        #region CreateCategoryAsync
        public Task<ResponseData> CreateCategoryAsync(CategoryModel category, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(category.Name) is { } error) return ResponseData.Failure(error);

                category.UserId = userId;
                await _categoriesCollection.InsertOneAsync(category, cancellationToken: cancellationToken);
                return new ResponseData();
            });
        #endregion

        #region UpdateCategoryAsync
        public Task<ResponseData> UpdateCategoryAsync(CategoryModel category, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(category.Name) is { } error) return ResponseData.Failure(error);

                category.UserId = userId;
                var result = await _categoriesCollection.ReplaceOneAsync(
                    item => item.UserId == userId && item.Id == category.Id, category, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Category not found.");
            });
        #endregion

        #region GetCategoryAsync
        public Task<ResponseData<CategoryModel>> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<CategoryModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var item = await _categoriesCollection.Find(c => c.UserId == userId
                                                  && c.Id == id).FirstOrDefaultAsync(cancellationToken);
                return ResponseData<CategoryModel>.Required(item, "Category not found.");
            });
        #endregion

        public Task<ResponseData<List<CategoryModel>>> SearchCategoriesAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<CategoryModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var data = await _categoriesCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<CategoryModel>> { Data = data };
            });

        #region DeleteCategoryAsync
        public Task<ResponseData> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _categoriesCollection.DeleteOneAsync(item => item.UserId == userId && item.Id == id, cancellationToken: cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Category not found.");
            });
        #endregion
    }
}
