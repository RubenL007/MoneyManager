using MoneyManager.Data.Models;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface
{
    public interface IMonthSheet
    {
        Task<ResponseData> CreateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
        Task<ResponseData> UpdateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
        Task<ResponseData<MonthSheetModel>> GetMonthSheetAsync(Guid id, CancellationToken cancellationToken = default);
        Task<ResponseData<List<MonthSheetModel>>> SearchMonthSheetsAsync(CancellationToken cancellationToken = default);
        Task<ResponseData> DeleteMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
    }
}
