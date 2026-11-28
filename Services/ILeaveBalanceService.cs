using ApiDemo.DTOs.LeaveBalances;

namespace ApiDemo.Services;

public interface ILeaveBalanceService
{
    Task<YearInitializationResultDto> InitializeBalancesForYearAsync(int targetYear);
    Task<List<int>> GetAvailableYearsAsync();
    Task<UserLeaveBalanceSummaryDto> GetMyBalanceSummaryAsync(int userId, int year);
}
