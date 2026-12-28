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
        private readonly IUserAuthentication _userAuthentication;

        public InvestmentService(IMongoDatabase database, IUserAuthentication userAuthentication)
        {
            _investmentsCollection = database.GetCollection<InvestmentModel>("Investments");

            _userAuthentication = userAuthentication;
        }

        #region CreateInvestment(InvestmentModel investment)
        public string CreateInvestment(InvestmentModel investment)
        {
            var userId = _userAuthentication.GetCurrentUserId();
            if (EntryValidation.Name(investment.Name) is { } error) return error;

            var investmentObj = _investmentsCollection.Find(a => a.UserId == userId
                                                              && a.Id == investment.Id).FirstOrDefault();
            if (investmentObj == null)
            {
                investment.UserId = userId;
                _investmentsCollection.InsertOne(investment);
                return "Investment saved sucessfully.";
            }
            else
            {
                return "An error has ocurred.";
            }
        }
        #endregion

        #region UpdateInvestment(InvestmentModel investment)
        public string UpdateInvestment(InvestmentModel investment)
        {
            var userId = _userAuthentication.GetCurrentUserId();
            if (EntryValidation.Name(investment.Name) is { } error) return error;

            if (_investmentsCollection.Find(a => a.UserId == userId
                                              && a.Id == investment.Id).Any())
            {
                investment.UserId = userId;
                _investmentsCollection.ReplaceOne(a => a.UserId == userId
                                                    && a.Id == investment.Id, investment);
                return "Investment updated sucessfully.";
            }
            else
            {
                return "The investment could not be found.";
            }
        }
        #endregion

        #region InvestmentModel GetInvestment(Guid id)
        public InvestmentModel GetInvestment(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _investmentsCollection.Find(a => a.UserId == userId
                                                 && a.Id == id).FirstOrDefault();
        }
        #endregion

        #region List<InvestmentModel> SearchInvestments()
        public List<InvestmentModel> SearchInvestments()
        {
            var userId = _userAuthentication.GetCurrentUserId();

            return _investmentsCollection.Find(a => a.UserId == userId).ToList();
        }
        #endregion

        #region DeleteInvestment(Guid id)
        public string DeleteInvestment(Guid id)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            if (_investmentsCollection.Find(a => a.UserId == userId
                                              && a.Id == id).Any())
            {
                _investmentsCollection.DeleteOne(a => a.UserId == userId
                                                   && a.Id == id);
                return "Deleted with success.";
            }
            else
            {
                return "The Investment could not be found.";
            }
        }
        #endregion
    }
}
