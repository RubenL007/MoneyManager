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

        #region CreateInvestmentAsync
        public Task<ResponseData> CreateInvestmentAsync(InvestmentModel investment, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(investment.Name) is { } error) return ResponseData.Failure(error);

                investment.UserId = userId;
                await _investmentsCollection.InsertOneAsync(investment, cancellationToken: cancellationToken);
                return new ResponseData();
            });
        #endregion

        #region UpdateInvestmentAsync
        public Task<ResponseData> UpdateInvestmentAsync(InvestmentModel investment, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                if (EntryValidation.Name(investment.Name) is { } error) return ResponseData.Failure(error);

                investment.UserId = userId;
                var result = await _investmentsCollection.ReplaceOneAsync(
                    item => item.UserId == userId && item.Id == investment.Id, investment, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Investment not found.");
            });
        #endregion

        #region GetInvestmentAsync
        public Task<ResponseData<InvestmentModel>> GetInvestmentAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<InvestmentModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var item = await _investmentsCollection.Find(a => a.UserId == userId
                                                     && a.Id == id).FirstOrDefaultAsync(cancellationToken);
                return ResponseData<InvestmentModel>.Required(item, "Investment not found.");
            });
        #endregion

        #region SearchInvestmentsAsync
        public Task<ResponseData<List<InvestmentModel>>> SearchInvestmentsAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<List<InvestmentModel>>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);

                var data = await _investmentsCollection.Find(a => a.UserId == userId).ToListAsync(cancellationToken);
                return new ResponseData<List<InvestmentModel>> { Data = data };
            });
        #endregion

        #region DeleteInvestmentAsync
        public Task<ResponseData> DeleteInvestmentAsync(Guid id, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var result = await _investmentsCollection.DeleteOneAsync(item => item.UserId == userId && item.Id == id, cancellationToken: cancellationToken);
                return result.DeletedCount == 1 ? new ResponseData() : ResponseData.Failure("Investment not found.");
            });
        #endregion
    }
}
