using ApiDemo.Models;

namespace ApiDemo.Repositories;

public interface ILeaveRequestRepository
{
    Task<PagedResult<LeaveRequest>> GetAllAsync(LeaveRequestQueryParameters queryParams);
    Task<LeaveRequest?> GetByIdAsync(int id);
    Task<List<LeaveRequest>> GetOverlappingAsync(int userId, DateTime startDate, DateTime endDate, int? excludeId = null);
    Task<LeaveRequest> AddAsync(LeaveRequest request);
    void Update(LeaveRequest request);
    void Delete(LeaveRequest request);
    Task<List<LeaveRequest>> GetPendingOlderThanAsync(DateTime threshold);
    Task<int> GetCountByStatusAsync(string status, int? year = null);
    Task<int> GetEmployeesOnLeaveCountAsync(DateTime date);
    Task<List<LeaveRequest>> GetByYearAsync(int year);
}
