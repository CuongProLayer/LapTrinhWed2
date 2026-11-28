using System.Security.Claims;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.LeaveRequests;

namespace ApiDemo.Services;

public interface ILeaveRequestService
{
    Task<LeaveDaysCalculationResultDto> CalculateDaysAsync(CalculateLeaveDaysDto dto, ClaimsPrincipal? currentUser = null);
    Task<PagedResult<LeaveRequestResponseDto>> GetAllAsync(LeaveRequestQueryParameters parameters, ClaimsPrincipal currentUser);
    Task<LeaveRequestResponseDto> GetByIdAsync(int id, ClaimsPrincipal currentUser);
    Task<LeaveRequestResponseDto> CreateAsync(CreateLeaveRequestDto dto, ClaimsPrincipal currentUser);
    Task<LeaveRequestResponseDto> ApproveAsync(int id, int reviewerId, string? reviewNote, ClaimsPrincipal currentUser);
    Task<LeaveRequestResponseDto> RejectAsync(int id, int reviewerId, string reviewNote, ClaimsPrincipal currentUser);
    Task<LeaveRequestResponseDto> CancelAsync(int id, ClaimsPrincipal currentUser);
}
