using ApiDemo.Data;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Repositories;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly AppDbContext _db;

    public LeaveRequestRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<LeaveRequest>> GetAllAsync(LeaveRequestQueryParameters queryParams)
    {
        var query = _db.LeaveRequests
            .Include(r => r.User)
                .ThenInclude(u => u!.DepartmentNav)
            .Include(r => r.LeaveType)
            .Include(r => r.ReviewedBy)
            .AsNoTracking()
            .AsQueryable();

        if (queryParams.UserId.HasValue)
        {
            query = query.Where(r => r.UserId == queryParams.UserId.Value);
        }

        if (queryParams.DepartmentId.HasValue)
        {
            query = query.Where(r => r.User != null && r.User.DepartmentId == queryParams.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Department) && !queryParams.Department.Equals("Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.User != null && (r.User.Department.Contains(queryParams.Department) || (r.User.DepartmentNav != null && r.User.DepartmentNav.Name.Contains(queryParams.Department))));
        }

        if (queryParams.LeaveTypeId.HasValue && queryParams.LeaveTypeId.Value > 0)
        {
            query = query.Where(r => r.LeaveTypeId == queryParams.LeaveTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.Status) && !queryParams.Status.Equals("Tất cả", StringComparison.OrdinalIgnoreCase))
        {
            var st = queryParams.Status.Trim().ToLower();
            query = query.Where(r => r.Status.ToLower() == st);
        }

        if (queryParams.FromDate.HasValue)
        {
            query = query.Where(r => r.StartDate.Date >= queryParams.FromDate.Value.Date);
        }

        if (queryParams.ToDate.HasValue)
        {
            query = query.Where(r => r.EndDate.Date <= queryParams.ToDate.Value.Date);
        }

        if (queryParams.Year.HasValue)
        {
            var y = queryParams.Year.Value;
            query = query.Where(r => r.StartDate.Year == y || r.EndDate.Year == y);
        }

        if (!string.IsNullOrWhiteSpace(queryParams.SearchTerm))
        {
            var s = queryParams.SearchTerm.Trim().ToLower();
            query = query.Where(r => (r.User != null && (r.User.FullName.ToLower().Contains(s) || r.User.Email.ToLower().Contains(s))) || r.Reason.ToLower().Contains(s));
        }

        query = queryParams.SortBy?.ToLower() switch
        {
            "startdate" => queryParams.IsDescending ? query.OrderByDescending(r => r.StartDate) : query.OrderBy(r => r.StartDate),
            "enddate" => queryParams.IsDescending ? query.OrderByDescending(r => r.EndDate) : query.OrderBy(r => r.EndDate),
            "status" => queryParams.IsDescending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
            _ => queryParams.IsDescending ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((queryParams.PageNumber - 1) * queryParams.PageSize)
            .Take(queryParams.PageSize)
            .ToListAsync();

        return new PagedResult<LeaveRequest>(items, totalCount, queryParams.PageNumber, queryParams.PageSize);
    }

    public async Task<LeaveRequest?> GetByIdAsync(int id)
    {
        return await _db.LeaveRequests
            .Include(r => r.User)
                .ThenInclude(u => u!.DepartmentNav)
            .Include(r => r.LeaveType)
            .Include(r => r.ReviewedBy)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<LeaveRequest>> GetOverlappingAsync(int userId, DateTime startDate, DateTime endDate, int? excludeId = null)
    {
        var sDate = startDate.Date;
        var eDate = endDate.Date;

        var query = _db.LeaveRequests
            .Where(r => r.UserId == userId &&
                        (r.Status == "Pending" || r.Status == "Approved") &&
                        r.StartDate.Date <= eDate &&
                        r.EndDate.Date >= sDate);

        if (excludeId.HasValue)
        {
            query = query.Where(r => r.Id != excludeId.Value);
        }

        return await query.ToListAsync();
    }

    public async Task<LeaveRequest> AddAsync(LeaveRequest request)
    {
        await _db.LeaveRequests.AddAsync(request);
        return request;
    }

    public void Update(LeaveRequest request)
    {
        _db.LeaveRequests.Update(request);
    }

    public void Delete(LeaveRequest request)
    {
        _db.LeaveRequests.Remove(request);
    }

    public async Task<List<LeaveRequest>> GetPendingOlderThanAsync(DateTime threshold)
    {
        return await _db.LeaveRequests
            .Include(r => r.User)
            .Where(r => r.Status == "Pending" && r.CreatedAt <= threshold)
            .ToListAsync();
    }

    public async Task<int> GetCountByStatusAsync(string status, int? year = null)
    {
        var s = status.Trim().ToLower();
        var query = _db.LeaveRequests.Where(r => r.Status.ToLower() == s);
        if (year.HasValue)
        {
            query = query.Where(r => r.StartDate.Year == year.Value || r.EndDate.Year == year.Value);
        }
        return await query.CountAsync();
    }

    public async Task<int> GetEmployeesOnLeaveCountAsync(DateTime date)
    {
        var targetDate = date.Date;
        return await _db.LeaveRequests
            .Where(r => r.Status == "Approved" && r.StartDate.Date <= targetDate && r.EndDate.Date >= targetDate)
            .Select(r => r.UserId)
            .Distinct()
            .CountAsync();
    }

    public async Task<List<LeaveRequest>> GetByYearAsync(int year)
    {
        return await _db.LeaveRequests
            .Include(r => r.User)
                .ThenInclude(u => u!.DepartmentNav)
            .Include(r => r.LeaveType)
            .Where(r => r.StartDate.Year == year || r.EndDate.Year == year)
            .ToListAsync();
    }
}
