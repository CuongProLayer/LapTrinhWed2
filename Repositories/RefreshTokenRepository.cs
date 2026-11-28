using ApiDemo.Data;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;

    public RefreshTokenRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<RefreshToken?> GetByTokenAsync(string token)
    {
        return await _db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == token);
    }

    public async Task<List<RefreshToken>> GetActiveByUserIdAsync(int userId)
    {
        var now = DateTime.UtcNow;
        return await _db.RefreshTokens
            .Where(r => r.UserId == userId && r.RevokedAt == null && r.ExpiresAt > now)
            .ToListAsync();
    }

    public async Task<RefreshToken> AddAsync(RefreshToken token)
    {
        await _db.RefreshTokens.AddAsync(token);
        return token;
    }

    public void Update(RefreshToken token)
    {
        _db.RefreshTokens.Update(token);
    }

    public async Task RevokeAllUserTokensAsync(int userId)
    {
        var activeTokens = await GetActiveByUserIdAsync(userId);
        foreach (var t in activeTokens)
        {
            t.RevokedAt = DateTime.UtcNow;
        }
    }
}
