using Microsoft.Extensions.Options;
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
        private readonly IUserAuthentication _userAuthentication;
        private IConfiguration _configurationService;
        private ISubscription _subscriptionService;

        public MonthSheetService(IMongoClient mongoClient, IOptions<MongoDbSettings> settings, IUserAuthentication userAuthentication, IConfiguration configurationService, ISubscription subscriptionService)
        {
            var database = mongoClient.GetDatabase(settings.Value.DatabaseName);
            _monthsCollection = database.GetCollection<MonthSheetModel>("MonthsSheets");
            _userAuthentication = userAuthentication;
            _configurationService = configurationService;
            _subscriptionService = subscriptionService;
        }

        #region CreateMonthSheet(MonthSheetModel monthSheet)
        public string CreateMonthSheet(MonthSheetModel monthSheet)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            //fix DateTimeOffset error in mongo
            var start = new DateTime(monthSheet.Date.Year, monthSheet.Date.Month, 1);
            var end = start.AddMonths(1);

            var monthSheetObj = _monthsCollection.Find(m => m.UserId == userId
                                                         && m.Id == monthSheet.Id
                                                         || (m.UserId == userId && m.Date >= start && m.Date < end))
                                                 .FirstOrDefault();

            if (monthSheetObj == null)
            {
                ConfigurationModel configurationResponse = _configurationService.GetConfiguration();

                monthSheet.UserId = userId;
                if (configurationResponse.DefaultCategories.Any()) monthSheet.Categories.AddRange(configurationResponse.DefaultCategories);
                monthSheet.EstimatedEarned = configurationResponse.DefaultEstimatedEarned;
                monthSheet.EstimatedSpent = configurationResponse.DefaultEstimatedSpent;

                AddSubscriptionExpenses(monthSheet, _subscriptionService.SearchSubscriptions());
                _monthsCollection.InsertOne(monthSheet);
                return "Month Sheet saved sucessfully.";
            }
            else
            {
                return "An error has ocurred.";
            }
        }
        #endregion

        #region UpdateMonthSheet(MonthSheetModel monthSheet)
        public string UpdateMonthSheet(MonthSheetModel monthSheet)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_monthsCollection.Find(m => m.UserId == userId
                                       && m.Id == monthSheet.Id).Any())
            {
                monthSheet.UserId = userId;
                _monthsCollection.ReplaceOne(m => m.UserId == userId
                                             && m.Id == monthSheet.Id, monthSheet);
                return "Month Sheet updated successfully.";
            }
            else
            {
                return "The month sheet could not be found.";
            }
        }
        #endregion

        #region MonthSheetModel GetMonthSheet(Guid id)
        public MonthSheetModel GetMonthSheet(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _monthsCollection.Find(m => m.UserId == userId
                                          && m.Id == id).FirstOrDefault();
        }
        #endregion

        #region List<MonthSheetModel> SearchMonthSheets()
        public List<MonthSheetModel> SearchMonthSheets()
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _monthsCollection.Find(m => m.UserId == userId)
                                    .ToList();
        }
        #endregion

        #region DeleteMonthSheet(Guid id)
        public string DeleteMonthSheet(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_monthsCollection.Find(m => m.UserId == userId
                                       && m.Id == id).Any())
            {
                _monthsCollection.DeleteOne(m => m.UserId == userId
                                            && m.Id == id);
                return "Deleted with success.";
            }
            else
            {
                return "The month sheet could not be found.";
            }
        }
        #endregion

        private static void AddSubscriptionExpenses(MonthSheetModel sheet, IEnumerable<SubscriptionModel> subscriptions)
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
