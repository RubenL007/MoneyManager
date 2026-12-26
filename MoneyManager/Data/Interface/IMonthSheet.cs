using MoneyManager.Data.Models;

namespace MoneyManager.Data.Interface
{
    public interface IMonthSheet
    {
        Task<bool> CreateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
        Task<bool> UpdateMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
        Task<MonthSheetModel?> GetMonthSheetAsync(Guid id, CancellationToken cancellationToken = default);
        Task<List<MonthSheetModel>> SearchMonthSheetsAsync(CancellationToken cancellationToken = default);
        Task<bool> DeleteMonthSheetAsync(MonthSheetModel sheet, CancellationToken cancellationToken = default);
    }
}
