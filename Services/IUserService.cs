using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Users;

namespace ApiDemo.Services;

public interface IUserService
{
    Task<PagedResult<UserResponseDto>> GetAllAsync(UserQueryParameters queryParams);
    Task<UserResponseDto?> GetByIdAsync(int id);
    Task<UserResponseDto> CreateAsync(UserDto dto);
    Task<UserResponseDto?> UpdateAsync(int id, UserDto dto);
    Task<bool> DeleteAsync(int id);
    Task<bool> RestoreAsync(int id);
    Task<bool> ResetPasswordAsync(int id, AdminResetPasswordDto dto, int currentAdminId);
}
