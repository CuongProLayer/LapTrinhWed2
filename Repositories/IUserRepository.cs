using ApiDemo.DTOs.Common;
using ApiDemo.Models;

namespace ApiDemo.Repositories;

public interface IUserRepository
{
    // Task<List<User>> GetAllAsync(); => Thay thế bằng phân trang:
    Task<PagedResult<User>> GetAllAsync(UserQueryParameters queryParams);
    Task<User?> GetByIdAsync(int id);
    Task<User> CreateAsync(User user);
    Task<User?> UpdateAsync(User user);
    Task<bool> DeleteAsync(int id);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null);
}

