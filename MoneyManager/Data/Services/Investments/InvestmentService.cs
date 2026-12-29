using MoneyManager.Data.Interface.Investments;
using MoneyManager.Data.Models.Investments;
using MoneyManager.Shared;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;

namespace MoneyManager.Data.Services.Investments
{
    public class InvestmentService : IInvestment
    {
        private readonly IMongoCollection<InvestmentModel> _investmentsCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public InvestmentService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _investmentsCollection = database.GetCollection<InvestmentModel>("Investments");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        #region CreateInvestment(InvestmentModel investment)
        public ResponseData CreateInvestment(InvestmentModel investment) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(investment.Name) is { } error) return ResponseData.Failure(error);

                investment.UserId = userId;
                _investmentsCollection.InsertOne(investment);
                return new ResponseData();
            });
        #endregion

        #region UpdateInvestment(InvestmentModel investment)
        public ResponseData UpdateInvestment(InvestmentModel investment) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                if (EntryValidation.Name(investment.Name) is { } error) return ResponseData.Failure(error);

                investment.UserId = userId;
                var result = _investmentsCollection.ReplaceOne(
                    item => item.UserId == userId && item.Id == investment.Id, investment);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Investment not found.");
            });
        #endregion

        #region InvestmentModel? GetInvestment(Guid id)
        public ResponseData<InvestmentModel> GetInvestment(Guid id) =>
            _operations.Run<ResponseData<InvestmentModel>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var item = _investmentsCollection.Find(a => a.UserId == userId
                                                     && a.Id == id).FirstOrDefault();
                return ResponseData<InvestmentModel>.Required(item, "Investment not found.");
            });
        #endregion

        #region List<InvestmentModel> SearchInvestments()
        public ResponseData<List<InvestmentModel>> SearchInvestments() =>
            _operations.Run<ResponseData<List<InvestmentModel>>>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();

                var data = _investmentsCollection.Find(a => a.UserId == userId).ToList();
                return new ResponseData<List<InvestmentModel>> { Data = data };
            });
        #endregion

        #region DeleteInvestment(Guid id)
        public ResponseData DeleteInvestment(Guid id) =>
            _operations.Run<ResponseData>(() =>
            {
                var userId = _userAuthentication.GetCurrentUserId();
                var result = _investmentsCollection.DeleteOne(item => item.UserId == userId && item.Id == id);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Investment not found.");
            });
        #endregion
    }
}
