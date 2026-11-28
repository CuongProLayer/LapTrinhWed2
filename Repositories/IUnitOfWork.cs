using ApiDemo.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace ApiDemo.Repositories;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    ILeaveRequestRepository LeaveRequests { get; }
    ILeaveBalanceRepository LeaveBalances { get; }
    IHolidayRepository Holidays { get; }
    IRefreshTokenRepository RefreshTokens { get; }
    AppDbContext Context { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync();
    Task CommitAsync();
    Task RollbackAsync();
}
