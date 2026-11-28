using ApiDemo.Data;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Repositories;

public class LeaveBalanceRepository : ILeaveBalanceRepository
{
    private readonly AppDbContext _db;

    public LeaveBalanceRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<LeaveBalance?> GetByUserAndTypeAndYearAsync(int userId, int leaveTypeId, int year)
    {
        return await _db.LeaveBalances
            .Include(b => b.LeaveType)
            .FirstOrDefaultAsync(b => b.UserId == userId && b.LeaveTypeId == leaveTypeId && b.Year == year);
    }

    public async Task<List<LeaveBalance>> GetByUserIdAndYearAsync(int userId, int year)
    {
        return await _db.LeaveBalances
            .Include(b => b.LeaveType)
            .Where(b => b.UserId == userId && b.Year == year)
            .ToListAsync();
    }

    public async Task<List<LeaveBalance>> GetAllAsync()
    {
        return await _db.LeaveBalances
            .Include(b => b.User)
            .Include(b => b.LeaveType)
            .ToListAsync();
    }

    public async Task<LeaveBalance?> GetByIdAsync(int id)
    {
        return await _db.LeaveBalances
            .Include(b => b.User)
            .Include(b => b.LeaveType)
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<LeaveBalance> AddAsync(LeaveBalance balance)
    {
        await _db.LeaveBalances.AddAsync(balance);
        return balance;
    }

    public void Update(LeaveBalance balance)
    {
        _db.LeaveBalances.Update(balance);
    }
}
