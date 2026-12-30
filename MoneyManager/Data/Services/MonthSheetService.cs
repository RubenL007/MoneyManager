using MoneyManager.Data.Interface;
using MoneyManager.Data.Interface.Subscriptions;
using MoneyManager.Data.Models;
using MoneyManager.Data.Models.Configuration;
using MoneyManager.Data.Models.Subscriptions;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;
using IConfiguration = MoneyManager.Data.Interface.Configuration.IConfiguration;

namespace MoneyManager.Data.Services
{
    public class MonthSheetService : IMonthSheet
    {
        private readonly IMongoCollection<MonthSheetModel> _monthsCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;
        private readonly IConfiguration _configurationService;
        private readonly ISubscription _subscriptionService;
        private bool _indexReady;

        public MonthSheetService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication, IConfiguration configurationService, ISubscription subscriptionService)
        {
            _monthsCollection = database.GetCollection<MonthSheetModel>("MonthsSheets");
            _operations = operations;
            _userAuthentication = userAuthentication;
            _configurationService = configurationService;
            _subscriptionService = subscriptionService;
        }

        private async Task EnsurePeriodIndexAsync(CancellationToken cancellationToken)
        {
            if (_indexReady) return;

            await CreatePeriodIndexAsync(_monthsCollection, cancellationToken);
            _indexReady = true;
        }

        internal static async Task CreatePeriodIndexAsync(IMongoCollection<MonthSheetModel> months, CancellationToken cancellationToken)
        {
            var keys = Builders<MonthSheetModel>.IndexKeys.Ascending(m => m.UserId).Ascending(m => m.Period);
            var options = new CreateIndexOptions<MonthSheetModel>
            {
                Name = "UniqueUserPeriod",
                Unique = true,
                PartialFilterExpression = Builders<MonthSheetModel>.Filter.Exists(m => m.Period)
            };
            await months.Indexes.CreateOneAsync(new CreateIndexModel<MonthSheetModel>(keys, options),
                cancellationToken: cancellationToken);
        }

        private async Task<bool> HasLegacySheetAsync(string userId, MonthSheetModel sheet, CancellationToken cancellationToken)
        {
            // Older documents lack the normalized period. Compare their original civil dates.
            var filter = Builders<MonthSheetModel>.Filter;
            var dates = await _monthsCollection.Find(filter.Eq(m => m.UserId, userId)
                & filter.Ne(m => m.Id, sheet.Id) & filter.Exists(m => m.Period, false))
                .Project(m => m.Date).ToListAsync(cancellationToken);
            return dates.Any(date => date.Year == sheet.Date.Year && date.Month == sheet.Date.Month);
        }

        public Task<ResponseData> CreateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (sheet.HasInvalidDates()) return ResponseData.Failure("Check the dates of earnings and expenses.");
                if (await HasLegacySheetAsync(userId, sheet, cancellationToken)) return ResponseData.Failure("A sheet already exists for this month.");
                await EnsurePeriodIndexAsync(cancellationToken);

                var settings = await _configurationService.FindConfigurationAsync(cancellationToken);
                if (!settings.Success) return settings;
                var subscriptions = await _subscriptionService.SearchSubscriptionsAsync(cancellationToken);
                if (!subscriptions.Success) return subscriptions;
                if (subscriptions.Data is null) return ResponseData.Failure("Could not load subscriptions.");
                var configuration = settings.Data ?? new ConfigurationModel();
                sheet.UserId = userId;
                sheet.Revision = 1;
                sheet.Categories.AddRange(configuration.DefaultCategories);
                sheet.EstimatedEarned = configuration.DefaultEstimatedEarned;
                sheet.EstimatedSpent = configuration.DefaultEstimatedSpent;
                AddSubscriptionExpenses(sheet, subscriptions.Data);
                if (sheet.HasInvalidDates()) return ResponseData.Failure("Check the dates of earnings and expenses.");

                try
                {
                    await _monthsCollection.InsertOneAsync(sheet, cancellationToken: cancellationToken);
                    return new ResponseData();
                }
                catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    return ResponseData.Failure("A sheet already exists for this month.");
                }
            });

        public Task<ResponseData> UpdateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (sheet.HasInvalidDates()) return ResponseData.Failure("Check the dates of earnings and expenses.");
                await EnsurePeriodIndexAsync(cancellationToken);
                if (sheet.Revision is null && await HasLegacySheetAsync(userId, sheet, cancellationToken)) return ResponseData.Failure("A sheet already exists for this month.");

                var revision = sheet.Revision;
                var replacement = sheet.NextRevision(userId);
                var result = await _monthsCollection.ReplaceOneAsync(
                    m => m.UserId == userId && m.Id == sheet.Id && m.Revision == revision && m.Date == sheet.Date,
                    replacement, cancellationToken: cancellationToken);
                if (result.MatchedCount == 0) return ResponseData.Failure("This sheet changed or was deleted. Copy your edits before reloading.");

                sheet.UserId = userId;
                sheet.Revision = replacement.Revision;
                return new ResponseData();
            });

        public Task<ResponseData<MonthSheetModel>> GetMonthSheetAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<MonthSheetModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var item = await _monthsCollection.Find(m => m.UserId == userId && m.Id == id)
                    .FirstOrDefaultAsync(cancellationToken);
                return ResponseData<MonthSheetModel>.Required(item, "Month sheet not found.");
            });

        public Task<ResponseData<List<MonthSheetModel>>> SearchMonthSheetsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<MonthSheetModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var data = await _monthsCollection.Find(m => m.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<MonthSheetModel>> { Data = data };
            });

        public Task<ResponseData> DeleteMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _monthsCollection.DeleteOneAsync(
                    m => m.UserId == userId && m.Id == sheet.Id && m.Revision == sheet.Revision, cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("The sheet was changed or deleted. Reload to see the current list.");
            });

        internal static void AddSubscriptionExpenses(MonthSheetModel sheet, IEnumerable<SubscriptionModel> subscriptions)
        {
            const string categoryName = "Subscriptions";
            var category = sheet.Categories.FirstOrDefault(c => c.Name == categoryName);

            foreach (var subscription in subscriptions)
            {
                if (SubscriptionSchedule.GetChargeDate(subscription, sheet.Date) is not { } chargeDate)
                {
                    continue;
                }

                if (category is null)
                {
                    category = new CategoryModel { Name = categoryName, UserId = sheet.UserId };
                    sheet.Categories.Add(category);
                }

                category.Expenses.Add(new ExpenseModel
                {
                    Account = subscription.PaymentAccount,
                    BuyDate = chargeDate,
                    Name = subscription.Name,
                    Seller = subscription.Seller,
                    Spent = subscription.Value,
                    UserId = sheet.UserId
                });
            }
        }
    }
}
