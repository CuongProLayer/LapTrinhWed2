using ApiDemo.Models;

namespace ApiDemo.Repositories;

public interface ILeaveBalanceRepository
{
    Task<LeaveBalance?> GetByUserAndTypeAndYearAsync(int userId, int leaveTypeId, int year);
    Task<List<LeaveBalance>> GetByUserIdAndYearAsync(int userId, int year);
    Task<List<LeaveBalance>> GetAllAsync();
    Task<LeaveBalance?> GetByIdAsync(int id);
    Task<LeaveBalance> AddAsync(LeaveBalance balance);
    void Update(LeaveBalance balance);
}
