using ApiDemo.Models;

namespace ApiDemo.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<List<RefreshToken>> GetActiveByUserIdAsync(int userId);
    Task<RefreshToken> AddAsync(RefreshToken token);
    void Update(RefreshToken token);
    Task RevokeAllUserTokensAsync(int userId);
}
