using ApiDemo.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace ApiDemo.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IDbContextTransaction? _transaction;

    public IUserRepository Users { get; }
    public ILeaveRequestRepository LeaveRequests { get; }
    public ILeaveBalanceRepository LeaveBalances { get; }
    public IHolidayRepository Holidays { get; }
    public IRefreshTokenRepository RefreshTokens { get; }
    public AppDbContext Context => _context;

    public UnitOfWork(
        AppDbContext context,
        IUserRepository users,
        ILeaveRequestRepository leaveRequests,
        ILeaveBalanceRepository leaveBalances,
        IHolidayRepository holidays,
        IRefreshTokenRepository refreshTokens)
    {
        _context = context;
        Users = users;
        LeaveRequests = leaveRequests;
        LeaveBalances = leaveBalances;
        Holidays = holidays;
        RefreshTokens = refreshTokens;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
        return _transaction;
    }

    public async Task CommitAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
            }
        }
        finally
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }
    }

    public async Task RollbackAsync()
    {
        try
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
            }
        }
        finally
        {
            if (_transaction != null)
            {
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
