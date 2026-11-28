using System.Security.Claims;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.LeaveRequests;
using ApiDemo.Exceptions;
using ApiDemo.Models;
using ApiDemo.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationSender _notificationSender;

    public LeaveRequestService(IUnitOfWork uow, INotificationSender notificationSender)
    {
        _uow = uow;
        _notificationSender = notificationSender;
    }

    /// <summary>
    /// 1. Tính số ngày nghỉ thực tế: Bỏ qua T7, CN và các ngày lễ trong bảng Holidays.
    /// Hỗ trợ nghỉ nửa ngày (0.5) cho ca Sáng/Chiều.
    /// Kiểm soát hạn mức quỹ phép và tính ngày kết thúc tối đa (maxAllowedEndDate).
    /// </summary>
    public async Task<LeaveDaysCalculationResultDto> CalculateDaysAsync(CalculateLeaveDaysDto dto, ClaimsPrincipal? currentUser = null)
    {
        if (dto.EndDate.Date < dto.StartDate.Date)
        {
            throw new BadRequestException("Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.");
        }

        var isHalfDay = dto.Session.Equals("Morning", StringComparison.OrdinalIgnoreCase) ||
                        dto.Session.Equals("Afternoon", StringComparison.OrdinalIgnoreCase);

        if (isHalfDay && dto.StartDate.Date != dto.EndDate.Date)
        {
            throw new BadRequestException("Nghỉ nửa ngày (Sáng hoặc Chiều) chỉ được áp dụng trong 1 ngày duy nhất.");
        }

        var holidays = await _uow.Holidays.GetHolidaysInRangeAsync(dto.StartDate, dto.EndDate);
        var holidayNames = new List<string>();

        decimal totalWorkingDays = 0;
        int weekendDays = 0;
        int holidayDays = 0;

        for (var date = dto.StartDate.Date; date <= dto.EndDate.Date; date = date.AddDays(1))
        {
            // Kiểm tra Thứ 7, Chủ Nhật
            if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
            {
                weekendDays++;
                continue;
            }

            // Kiểm tra Ngày lễ
            var holiday = holidays.FirstOrDefault(h =>
                (h.Year.HasValue && h.Date.Date == date) ||
                (!h.Year.HasValue && h.Date.Day == date.Day && h.Date.Month == date.Month));

            if (holiday != null)
            {
                holidayDays++;
                if (!holidayNames.Contains(holiday.Name))
                {
                    holidayNames.Add($"{holiday.Name} ({date:dd/MM/yyyy})");
                }
                continue;
            }

            // Ngày làm việc hợp lệ
            totalWorkingDays += isHalfDay ? 0.5m : 1.0m;
        }

        decimal? availableDays = null;
        decimal? remainingAfterRequest = null;
        string? maxAllowedEndDate = null;
        bool isLimitedType = false;
        bool isOutOfBalance = false;
        bool isExceedingBalance = false;
        string message = string.Empty;

        int targetUserId = 0;
        if (currentUser != null && currentUser.Identity?.IsAuthenticated == true)
        {
            try
            {
                var (uid, _, _) = GetUserInfo(currentUser);
                targetUserId = uid;
            }
            catch { }
        }
        if (targetUserId == 0 && dto.UserId.HasValue && dto.UserId.Value > 0)
        {
            targetUserId = dto.UserId.Value;
        }

        if (dto.LeaveTypeId.HasValue && dto.LeaveTypeId.Value > 0)
        {
            var leaveType = await _uow.Context.LeaveTypes.FindAsync(dto.LeaveTypeId.Value);
            if (leaveType != null && leaveType.DefaultDaysPerYear > 0)
            {
                isLimitedType = true;
                int year = dto.StartDate.Year;

                if (targetUserId > 0)
                {
                    var balance = await _uow.LeaveBalances.GetByUserAndTypeAndYearAsync(targetUserId, leaveType.Id, year);
                    if (balance != null)
                    {
                        availableDays = Math.Max(0, balance.TotalDays - balance.UsedDays - balance.PendingDays);
                    }
                    else
                    {
                        var targetUser = await _uow.Users.GetByIdAsync(targetUserId);
                        availableDays = targetUser?.LeaveDays > 0 ? targetUser.LeaveDays : leaveType.DefaultDaysPerYear;
                    }
                }
                else
                {
                    availableDays = leaveType.DefaultDaysPerYear;
                }

                if (availableDays.HasValue)
                {
                    isOutOfBalance = availableDays.Value <= 0;
                    isExceedingBalance = totalWorkingDays > availableDays.Value;
                    remainingAfterRequest = availableDays.Value - totalWorkingDays;

                    // Tính maxAllowedEndDate
                    if (availableDays.Value > 0)
                    {
                        int targetDays = (int)Math.Floor(availableDays.Value);
                        if (targetDays < 1 && availableDays.Value >= 0.5m)
                        {
                            targetDays = 1;
                        }

                        if (targetDays >= 1)
                        {
                            var curDate = dto.StartDate.Date;
                            int accumulatedWorkingDays = 0;
                            var upcomingHolidays = await _uow.Holidays.GetHolidaysInRangeAsync(dto.StartDate.Date, dto.StartDate.Date.AddYears(1));

                            while (true)
                            {
                                bool isWeekend = curDate.DayOfWeek == DayOfWeek.Saturday || curDate.DayOfWeek == DayOfWeek.Sunday;
                                bool isHoliday = upcomingHolidays.Any(h =>
                                    (h.Year.HasValue && h.Date.Date == curDate) ||
                                    (!h.Year.HasValue && h.Date.Day == curDate.Day && h.Date.Month == curDate.Month));

                                if (!isWeekend && !isHoliday)
                                {
                                    accumulatedWorkingDays++;
                                    if (accumulatedWorkingDays >= targetDays)
                                    {
                                        maxAllowedEndDate = curDate.ToString("yyyy-MM-dd");
                                        break;
                                    }
                                }
                                curDate = curDate.AddDays(1);
                                if (curDate > dto.StartDate.Date.AddYears(1))
                                {
                                    maxAllowedEndDate = curDate.ToString("yyyy-MM-dd");
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        if (totalWorkingDays <= 0)
        {
            message = "Khoảng thời gian đã chọn không có ngày làm việc nào (rơi vào Thứ 7, Chủ Nhật hoặc Ngày lễ).";
        }
        else if (isLimitedType && isOutOfBalance)
        {
            message = "Bạn đã hết ngày nghỉ cho loại phép này (còn lại 0 ngày). Không thể gửi đơn.";
        }
        else if (isLimitedType && isExceedingBalance)
        {
            message = $"Số ngày xin nghỉ ({totalWorkingDays:0.#} ngày) vượt quá số ngày phép còn lại ({availableDays:0.#} ngày). Vui lòng chọn ngày kết thúc tối đa là {maxAllowedEndDate ?? "hợp lệ"}.";
        }
        else if (isLimitedType)
        {
            message = $"Hợp lệ: Đăng ký {totalWorkingDays:0.#} ngày làm việc. Quỹ phép còn lại sau khi gửi: {remainingAfterRequest:0.#} ngày.";
        }
        else
        {
            message = $"Hợp lệ: Đăng ký {totalWorkingDays:0.#} ngày làm việc (Loại phép không giới hạn số ngày).";
        }

        return new LeaveDaysCalculationResultDto
        {
            TotalWorkingDays = totalWorkingDays,
            RequestedDays = totalWorkingDays,
            AvailableDays = availableDays,
            RemainingAfterRequest = remainingAfterRequest,
            MaxAllowedEndDate = maxAllowedEndDate,
            IsLimitedType = isLimitedType,
            IsOutOfBalance = isOutOfBalance,
            IsExceedingBalance = isExceedingBalance,
            Message = message,
            WeekendDaysCount = weekendDays,
            HolidayDaysCount = holidayDays,
            HolidaysEncountered = holidayNames,
            Session = dto.Session
        };
    }

    /// <summary>
    /// 4. Phân quyền dữ liệu (Authorization) khi xem danh sách đơn nghỉ:
    /// - Employee: chỉ xem đơn của chính mình.
    /// - Manager: chỉ xem các đơn thuộc phòng ban (DepartmentId) của mình.
    /// - HR / Admin: xem toàn bộ hệ thống.
    /// </summary>
    public async Task<PagedResult<LeaveRequestResponseDto>> GetAllAsync(LeaveRequestQueryParameters parameters, ClaimsPrincipal currentUser)
    {
        var (currentUserId, role, userDeptId) = GetUserInfo(currentUser);

        if (role == UserRoles.Employee)
        {
            parameters.UserId = currentUserId;
        }
        else if (role == UserRoles.Manager)
        {
            // Manager xem đơn của phòng ban mình
            if (userDeptId.HasValue)
            {
                parameters.DepartmentId = userDeptId.Value;
            }
            else
            {
                // Nếu Manager chưa được gán DepartmentId, lọc theo chính mình
                parameters.UserId = currentUserId;
            }
        }
        // HR hoặc Admin: không giới hạn, giữ nguyên parameters được truyền từ client

        var pagedRequests = await _uow.LeaveRequests.GetAllAsync(parameters);
        var mappedItems = pagedRequests.Items.Select(MapToResponseDto).ToList();

        return new PagedResult<LeaveRequestResponseDto>(
            mappedItems,
            pagedRequests.TotalCount,
            pagedRequests.PageNumber,
            pagedRequests.PageSize
        );
    }

    public async Task<LeaveRequestResponseDto> GetByIdAsync(int id, ClaimsPrincipal currentUser)
    {
        var request = await _uow.LeaveRequests.GetByIdAsync(id);
        if (request is null)
        {
            throw new NotFoundException($"Không tìm thấy đơn nghỉ có Id = {id}.");
        }

        CheckAccessPermission(request, currentUser);
        return MapToResponseDto(request);
    }

    /// <summary>
    /// Tạo đơn xin nghỉ phép:
    /// - Kiểm tra quyền và tính ngày nghỉ thực tế.
    /// - 2. Chống trùng lịch (Overlap): Chặn nếu đã có đơn PENDING hoặc APPROVED trong khoảng thời gian.
    /// - 3. Quản lý số dư phép trong Transaction: Kiểm tra Total - Used - Pending >= Requested, cộng PendingDays.
    /// </summary>
    public async Task<LeaveRequestResponseDto> CreateAsync(CreateLeaveRequestDto dto, ClaimsPrincipal currentUser)
    {
        var (currentUserId, role, _) = GetUserInfo(currentUser);

        // Employee chỉ được tạo đơn cho chính mình; nếu UserId chưa có thì gán UserId của người đang đăng nhập
        if (role == UserRoles.Employee || dto.UserId <= 0)
        {
            dto.UserId = currentUserId;
        }

        var user = await _uow.Users.GetByIdAsync(dto.UserId);
        if (user is null)
        {
            throw new NotFoundException($"Nhân viên có Id = {dto.UserId} không tồn tại.");
        }

        // Tính ngày làm việc thực tế
        var calcResult = await CalculateDaysAsync(new CalculateLeaveDaysDto
        {
            LeaveTypeId = dto.LeaveTypeId,
            UserId = dto.UserId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Session = dto.Session
        }, currentUser);

        if (calcResult.TotalWorkingDays <= 0)
        {
            throw new BadRequestException("Khoảng thời gian nghỉ đã chọn không có ngày làm việc nào (rơi vào Thứ 7, Chủ Nhật hoặc Ngày lễ).");
        }

        // Kiểm tra chống trùng lịch (Overlap)
        var overlapping = await _uow.LeaveRequests.GetOverlappingAsync(dto.UserId, dto.StartDate, dto.EndDate);
        if (overlapping.Any())
        {
            var first = overlapping.First();
            throw new ConflictException($"Bạn đã có đơn nghỉ phép (Mã LR-{first.CreatedAt.Year:D4}-{first.Id:D3}, trạng thái {first.Status}) giao với khoảng thời gian {dto.StartDate:dd/MM/yyyy} - {dto.EndDate:dd/MM/yyyy}.");
        }

        var year = dto.StartDate.Year;

        // Dùng Transaction để bảo đảm toàn vẹn quỹ phép
        await _uow.BeginTransactionAsync();
        try
        {
            var leaveType = await _uow.Context.LeaveTypes.FindAsync(dto.LeaveTypeId);
            if (leaveType is null)
            {
                throw new NotFoundException($"Không tìm thấy loại nghỉ phép có Id = {dto.LeaveTypeId}.");
            }

            // Với loại phép có giới hạn ngày (DefaultDaysPerYear > 0), bắt buộc kiểm tra và cập nhật LeaveBalance
            if (leaveType.DefaultDaysPerYear > 0)
            {
                var balance = await _uow.LeaveBalances.GetByUserAndTypeAndYearAsync(dto.UserId, dto.LeaveTypeId, year);
                if (balance is null)
                {
                    // Khởi tạo LeaveBalance mặc định
                    balance = new LeaveBalance
                    {
                        UserId = dto.UserId,
                        LeaveTypeId = dto.LeaveTypeId,
                        Year = year,
                        TotalDays = leaveType.DefaultDaysPerYear,
                        UsedDays = 0,
                        PendingDays = 0,
                        CarryOverDays = 0,
                        UpdatedAt = DateTime.Now
                    };
                    await _uow.LeaveBalances.AddAsync(balance);
                    await _uow.SaveChangesAsync();
                }

                // Kiểm tra số dư phép khả dụng: Total - Used - Pending >= RequestedDays
                var availableDays = balance.TotalDays - balance.UsedDays - balance.PendingDays;
                if (availableDays <= 0)
                {
                    throw new BadRequestException("Bạn đã hết ngày nghỉ cho loại phép này (còn lại 0 ngày). Không thể gửi đơn.");
                }

                if (calcResult.TotalWorkingDays > availableDays)
                {
                    throw new BadRequestException($"Số ngày xin nghỉ ({calcResult.TotalWorkingDays:0.#} ngày) vượt quá số ngày phép còn lại ({availableDays:0.#} ngày).");
                }

                // Cộng dồn vào PendingDays
                balance.PendingDays += calcResult.TotalWorkingDays;
                balance.UpdatedAt = DateTime.Now;
                _uow.LeaveBalances.Update(balance);
            }

            var leaveRequest = new LeaveRequest
            {
                UserId = dto.UserId,
                LeaveTypeId = dto.LeaveTypeId,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                Session = dto.Session,
                TotalDays = calcResult.TotalWorkingDays,
                NumberOfDays = (int)Math.Ceiling(calcResult.TotalWorkingDays),
                Reason = dto.Reason.Trim(),
                AttachmentUrl = dto.AttachmentUrl,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            await _uow.LeaveRequests.AddAsync(leaveRequest);
            await _uow.SaveChangesAsync();

            // Gửi Notification cho Employee
            var employeeNotif = new Notification
            {
                UserId = user.Id,
                LeaveRequestId = leaveRequest.Id,
                Title = "Đơn nghỉ phép đang chờ duyệt",
                Message = $"Đơn xin nghỉ từ {dto.StartDate:dd/MM/yyyy} đến {dto.EndDate:dd/MM/yyyy} ({calcResult.TotalWorkingDays:0.#} ngày) đã được gửi thành công.",
                Type = "LeavePending",
                IsRead = false,
                CreatedAt = DateTime.Now
            };
            _uow.Context.Notifications.Add(employeeNotif);

            // Gửi Notification cho Trưởng phòng / HR
            var deptManagerId = user.DepartmentNav?.ManagerId;
            if (deptManagerId.HasValue && deptManagerId.Value != user.Id)
            {
                var managerNotif = new Notification
                {
                    UserId = deptManagerId.Value,
                    LeaveRequestId = leaveRequest.Id,
                    Title = "Đơn nghỉ phép mới cần phê duyệt",
                    Message = $"Nhân viên {user.FullName} ({user.Department}) đã gửi đơn nghỉ phép {calcResult.TotalWorkingDays:0.#} ngày cần bạn duyệt.",
                    Type = "LeavePendingApproval",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                };
                _uow.Context.Notifications.Add(managerNotif);
            }

            await _uow.CommitAsync();

            // Gửi Real-time SignalR Notification
            if (deptManagerId.HasValue && deptManagerId.Value != user.Id)
            {
                await _notificationSender.SendToUserAsync(deptManagerId.Value, "Đơn nghỉ phép mới cần phê duyệt", $"Nhân viên {user.FullName} ({user.Department}) đã gửi đơn nghỉ phép {calcResult.TotalWorkingDays:0.#} ngày cần bạn duyệt.", new { requestId = leaveRequest.Id });
            }
            await _notificationSender.SendToRoleAsync(UserRoles.HR, "Đơn nghỉ phép mới", $"Nhân viên {user.FullName} ({user.Department}) đã nộp đơn nghỉ phép {calcResult.TotalWorkingDays:0.#} ngày.", new { requestId = leaveRequest.Id });

            var loadedRequest = await _uow.LeaveRequests.GetByIdAsync(leaveRequest.Id);
            return MapToResponseDto(loadedRequest ?? leaveRequest);
        }
        catch
        {
            await _uow.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// 3. Duyệt đơn (Approve):
    /// Trong 1 Transaction: status -> APPROVED, trừ PendingDays, cộng UsedDays, tạo bản ghi Notification.
    /// </summary>
    public async Task<LeaveRequestResponseDto> ApproveAsync(int id, int reviewerId, string? reviewNote, ClaimsPrincipal currentUser)
    {
        var request = await _uow.LeaveRequests.GetByIdAsync(id);
        if (request is null)
        {
            throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có Id = {id}.");
        }

        if (request.Status != "Pending")
        {
            throw new ConflictException($"Đơn nghỉ này đang ở trạng thái '{request.Status}', không thể phê duyệt.");
        }

        CheckApprovalPermission(request, currentUser);

        await _uow.BeginTransactionAsync();
        try
        {
            request.Status = "Approved";
            request.ApprovedBy = reviewerId;
            request.ReviewedById = reviewerId;
            request.ReviewedAt = DateTime.Now;
            request.ApprovedAt = DateTime.Now;
            request.ReviewNote = reviewNote?.Trim();
            _uow.LeaveRequests.Update(request);

            // Cập nhật LeaveBalance
            var year = request.StartDate.Year;
            var balance = await _uow.LeaveBalances.GetByUserAndTypeAndYearAsync(request.UserId, request.LeaveTypeId, year);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - request.TotalDays);
                balance.UsedDays += request.TotalDays;
                balance.UpdatedAt = DateTime.Now;
                _uow.LeaveBalances.Update(balance);
            }

            // Đồng bộ User.LeaveDays (tương thích ngược)
            var user = await _uow.Users.GetByIdAsync(request.UserId);
            if (user != null)
            {
                user.LeaveDays = Math.Max(0, user.LeaveDays - (int)Math.Ceiling(request.TotalDays));
                await _uow.Users.UpdateAsync(user);
            }

            // Tạo bản ghi Notification
            var notif = new Notification
            {
                UserId = request.UserId,
                LeaveRequestId = request.Id,
                Title = "Đơn nghỉ phép đã được duyệt",
                Message = $"Đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}) của bạn đã được phê duyệt.",
                Type = "LeaveApproved",
                IsRead = false,
                CreatedAt = DateTime.Now
            };
            _uow.Context.Notifications.Add(notif);

            await _uow.CommitAsync();

            await _notificationSender.SendToUserAsync(request.UserId, "Đơn nghỉ phép đã được duyệt", $"Đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}) của bạn đã được phê duyệt.", new { requestId = request.Id, status = "Approved" });

            var updated = await _uow.LeaveRequests.GetByIdAsync(request.Id);
            return MapToResponseDto(updated ?? request);
        }
        catch
        {
            await _uow.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// 3. Từ chối đơn (Reject):
    /// Bắt buộc có ReviewNote, hoàn trả PendingDays trong Transaction.
    /// </summary>
    public async Task<LeaveRequestResponseDto> RejectAsync(int id, int reviewerId, string reviewNote, ClaimsPrincipal currentUser)
    {
        if (string.IsNullOrWhiteSpace(reviewNote))
        {
            throw new BadRequestException("Bắt buộc phải nhập lý do từ chối (ReviewNote).");
        }

        var request = await _uow.LeaveRequests.GetByIdAsync(id);
        if (request is null)
        {
            throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có Id = {id}.");
        }

        if (request.Status != "Pending")
        {
            throw new ConflictException($"Đơn nghỉ này đang ở trạng thái '{request.Status}', không thể từ chối.");
        }

        CheckApprovalPermission(request, currentUser);

        await _uow.BeginTransactionAsync();
        try
        {
            request.Status = "Rejected";
            request.ApprovedBy = reviewerId;
            request.ReviewedById = reviewerId;
            request.ReviewedAt = DateTime.Now;
            request.ReviewNote = reviewNote.Trim();
            _uow.LeaveRequests.Update(request);

            // Hoàn trả PendingDays trong LeaveBalance
            var year = request.StartDate.Year;
            var balance = await _uow.LeaveBalances.GetByUserAndTypeAndYearAsync(request.UserId, request.LeaveTypeId, year);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - request.TotalDays);
                balance.UpdatedAt = DateTime.Now;
                _uow.LeaveBalances.Update(balance);
            }

            // Tạo bản ghi Notification
            var notif = new Notification
            {
                UserId = request.UserId,
                LeaveRequestId = request.Id,
                Title = "Đơn nghỉ phép bị từ chối",
                Message = $"Đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}) đã bị từ chối. Lý do: {reviewNote.Trim()}",
                Type = "LeaveRejected",
                IsRead = false,
                CreatedAt = DateTime.Now
            };
            _uow.Context.Notifications.Add(notif);

            await _uow.CommitAsync();

            await _notificationSender.SendToUserAsync(request.UserId, "Đơn nghỉ phép bị từ chối", $"Đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}) đã bị từ chối. Lý do: {reviewNote.Trim()}", new { requestId = request.Id, status = "Rejected" });

            var updated = await _uow.LeaveRequests.GetByIdAsync(request.Id);
            return MapToResponseDto(updated ?? request);
        }
        catch
        {
            await _uow.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// 3. Nhân viên tự hủy đơn (Cancel):
    /// Chỉ được hủy khi đơn còn PENDING. Hoàn trả PendingDays trong Transaction.
    /// </summary>
    public async Task<LeaveRequestResponseDto> CancelAsync(int id, ClaimsPrincipal currentUser)
    {
        var request = await _uow.LeaveRequests.GetByIdAsync(id);
        if (request is null)
        {
            throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có Id = {id}.");
        }

        var (currentUserId, role, _) = GetUserInfo(currentUser);

        // Chỉ chủ đơn hoặc HR/Admin mới được hủy đơn
        if (role == UserRoles.Employee && request.UserId != currentUserId)
        {
            throw new ForbiddenException("Bạn chỉ có thể tự hủy đơn nghỉ phép của chính mình.");
        }

        if (request.Status != "Pending")
        {
            throw new ConflictException($"Đơn nghỉ này đang ở trạng thái '{request.Status}', chỉ đơn ở trạng thái 'Pending' mới có thể hủy.");
        }

        await _uow.BeginTransactionAsync();
        try
        {
            request.Status = "Cancelled";
            request.ReviewedAt = DateTime.Now;
            request.ReviewNote = "Nhân viên tự hủy đơn.";
            _uow.LeaveRequests.Update(request);

            // Hoàn trả PendingDays
            var year = request.StartDate.Year;
            var balance = await _uow.LeaveBalances.GetByUserAndTypeAndYearAsync(request.UserId, request.LeaveTypeId, year);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - request.TotalDays);
                balance.UpdatedAt = DateTime.Now;
                _uow.LeaveBalances.Update(balance);
            }

            var notif = new Notification
            {
                UserId = request.UserId,
                LeaveRequestId = request.Id,
                Title = "Đơn nghỉ phép đã được hủy",
                Message = $"Bạn đã hủy thành công đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}).",
                Type = "LeaveCancelled",
                IsRead = false,
                CreatedAt = DateTime.Now
            };
            _uow.Context.Notifications.Add(notif);

            await _uow.CommitAsync();

            await _notificationSender.SendToUserAsync(request.UserId, "Đơn nghỉ phép đã được hủy", $"Bạn đã hủy thành công đơn xin nghỉ ({request.StartDate:dd/MM/yyyy} - {request.EndDate:dd/MM/yyyy}).", new { requestId = request.Id, status = "Cancelled" });

            var updated = await _uow.LeaveRequests.GetByIdAsync(request.Id);
            return MapToResponseDto(updated ?? request);
        }
        catch
        {
            await _uow.RollbackAsync();
            throw;
        }
    }

    // ──────────────── Private Helpers ────────────────
    private static (int UserId, string Role, int? DepartmentId) GetUserInfo(ClaimsPrincipal principal)
    {
        var idStr = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? principal.FindFirst("sub")?.Value
                 ?? "0";
        _ = int.TryParse(idStr, out var userId);

        var role = principal.FindFirst(ClaimTypes.Role)?.Value ?? UserRoles.Employee;

        var deptStr = principal.FindFirst("departmentId")?.Value;
        int? deptId = int.TryParse(deptStr, out var d) ? d : null;

        return (userId, role, deptId);
    }

    private void CheckAccessPermission(LeaveRequest request, ClaimsPrincipal currentUser)
    {
        var (userId, role, deptId) = GetUserInfo(currentUser);

        if (role == UserRoles.Admin || role == UserRoles.HR) return;

        if (role == UserRoles.Employee)
        {
            if (request.UserId != userId)
            {
                throw new ForbiddenException("Bạn không có quyền xem đơn nghỉ phép của nhân viên khác.");
            }
            return;
        }

        if (role == UserRoles.Manager)
        {
            if (deptId.HasValue && request.User?.DepartmentId != deptId.Value && request.UserId != userId)
            {
                throw new ForbiddenException("Bạn chỉ có thể xem đơn nghỉ phép của nhân viên thuộc phòng ban mình quản lý.");
            }
        }
    }

    private void CheckApprovalPermission(LeaveRequest request, ClaimsPrincipal currentUser)
    {
        var (userId, role, deptId) = GetUserInfo(currentUser);

        if (role == UserRoles.Admin || role == UserRoles.HR) return;

        if (role == UserRoles.Manager)
        {
            if (request.UserId == userId)
            {
                throw new BadRequestException("Quản lý không thể tự duyệt đơn nghỉ phép của chính mình.");
            }

            if (deptId.HasValue && request.User?.DepartmentId != deptId.Value)
            {
                throw new ForbiddenException("Bạn chỉ có thể duyệt đơn nghỉ phép của nhân viên thuộc phòng ban mình quản lý.");
            }
            return;
        }

        throw new ForbiddenException("Chỉ Manager, HR hoặc Admin mới có quyền phê duyệt đơn nghỉ phép.");
    }

    private static LeaveRequestResponseDto MapToResponseDto(LeaveRequest r)
    {
        var deptName = r.User?.DepartmentNav?.Name ?? r.User?.Department ?? "Chưa phân bổ";
        var reviewerName = r.ReviewedBy?.FullName;

        return new LeaveRequestResponseDto
        {
            Id = r.Id,
            Code = $"LR-{r.CreatedAt.Year:D4}-{r.Id:D3}",
            UserId = r.UserId,
            EmployeeName = r.User?.FullName ?? "N/A",
            EmployeeCode = $"NV{657912330 + r.UserId}",
            Department = deptName,
            DepartmentId = r.User?.DepartmentId,
            LeaveTypeId = r.LeaveTypeId,
            LeaveTypeName = r.LeaveType?.Name ?? "Phép năm",
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            Session = r.Session ?? "FullDay",
            TotalDays = r.TotalDays,
            Reason = r.Reason,
            AttachmentUrl = r.AttachmentUrl,
            Status = r.Status,
            ReviewedById = r.ReviewedById ?? r.ApprovedBy,
            ReviewerName = reviewerName,
            ReviewNote = r.ReviewNote,
            ReviewedAt = r.ReviewedAt ?? r.ApprovedAt,
            CreatedAt = r.CreatedAt
        };
    }
}
