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

        #region CreateCategory(CategoryModel category)
        public ResponseData CreateCategory(CategoryModel category) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(category.Name) is { } error) return ResponseData.Failure(error);

                category.UserId = userId;
                _categoriesCollection.InsertOne(category);
                return new ResponseData();
            });
        #endregion

        #region UpdateCategory(CategoryModel category)
        public ResponseData UpdateCategory(CategoryModel category) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(category.Name) is { } error) return ResponseData.Failure(error);

                category.UserId = userId;
                var result = _categoriesCollection.ReplaceOne(
                    item => item.UserId == userId && item.Id == category.Id, category);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Category not found.");
            });
        #endregion

        #region CategoryModel GetCategory(Guid id)
        public ResponseData<CategoryModel> GetCategory(Guid id) =>
            _operations.Run<ResponseData<CategoryModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _categoriesCollection.Find(c => c.UserId == userId
                                                  && c.Id == id).FirstOrDefault();
                return ResponseData<CategoryModel>.Required(item, "Category not found.");
            });
        #endregion

        public Task<ResponseData<List<CategoryModel>>> SearchCategoriesAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<CategoryModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync();
                var data = await _categoriesCollection.Find(item => item.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<CategoryModel>> { Data = data };
            });

        #region DeleteCategory(Guid id)
        public ResponseData DeleteCategory(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _categoriesCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Category not found.");
            });
        #endregion
    }
}
