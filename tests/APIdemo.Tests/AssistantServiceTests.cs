using ApiDemo.Data;
using ApiDemo.DTOs.Assistant;
using ApiDemo.DTOs.LeaveRequests;
using ApiDemo.Models;
using ApiDemo.Repositories;
using ApiDemo.Services;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace APIdemo.Tests;

public class AssistantServiceTests
{
    private static (AppDbContext context, IUnitOfWork uow, LeaveRequestService leaveService, LocalAssistantFallbackService fallbackService) CreateFallbackService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        var uow = new TestUnitOfWork(context);
        var notifMock = new Mock<INotificationService>();
        var leaveService = new LeaveRequestService(uow, notifMock.Object);
        var fallbackService = new LocalAssistantFallbackService(leaveService, uow);

        return (context, uow, leaveService, fallbackService);
    }

    private static async Task SeedDefaultLeaveTypeAndUserAsync(AppDbContext context, int userId = 10, decimal remainingDays = 12)
    {
        if (!await context.LeaveTypes.AnyAsync(lt => lt.Id == 1))
        {
            context.LeaveTypes.Add(new LeaveType
            {
                Id = 1,
                Name = "Nghỉ phép năm (Quỹ chung)",
                DefaultDaysPerYear = 12,
                IsActive = true
            });
        }

        if (!await context.Users.AnyAsync(u => u.Id == userId))
        {
            context.Users.Add(new User
            {
                Id = userId,
                FullName = "Nguyễn Văn Test",
                Email = "test.assistant@company.com",
                Username = "test.assistant",
                Password = "Password123!",
                Role = "Employee",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
        }

        int year = 2026;
        if (!await context.LeaveBalances.AnyAsync(b => b.UserId == userId && b.Year == year))
        {
            context.LeaveBalances.Add(new LeaveBalance
            {
                UserId = userId,
                LeaveTypeId = 1,
                Year = year,
                TotalDays = 12,
                UsedDays = 12 - remainingDays,
                PendingDays = 0,
                UpdatedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }

    private static AssistantDataContext CreateTestContext(int userId = 10, decimal remaining = 12, int targetYear = 2026)
    {
        return new AssistantDataContext
        {
            UserId = userId,
            FullName = "Nguyễn Văn Test",
            Role = "Employee",
            DepartmentName = "Công nghệ thông tin",
            DepartmentId = 2,
            TargetYear = targetYear,
            AnnualTotalDays = 12,
            AnnualRemainingDays = remaining,
            AnnualUsedDays = 12 - remaining,
            AnnualPendingDays = 0,
            IsBalanceInitialized = true
        };
    }

    [Fact]
    public async Task Chat_UnaccentedRequest_ParsesDateAndCreatesValidDraft()
    {
        // ARRANGE: Câu hỏi không dấu, ngày làm việc tương lai (Thứ Ba, 15/12/2026)
        var (context, uow, leaveService, fallbackService) = CreateFallbackService();
        await SeedDefaultLeaveTypeAndUserAsync(context, userId: 10, remainingDays: 10);
        var assistantContext = CreateTestContext(userId: 10, remaining: 10);

        string prompt = "xin nghi ngay 15/12/2026 ly do viec gia dinh";

        // ACT
        var result = await fallbackService.GenerateResponseAsync(prompt, assistantContext);

        // ASSERT
        Assert.NotNull(result);
        Assert.NotNull(result.DraftLeaveRequest);
        Assert.True(result.DraftLeaveRequest.CanSubmit);
        Assert.Equal("2026-12-15", result.DraftLeaveRequest.StartDate);
        Assert.Equal("2026-12-15", result.DraftLeaveRequest.EndDate);
        Assert.Equal(1.0m, result.DraftLeaveRequest.RequestedDays);
        Assert.Contains("viec gia dinh", result.DraftLeaveRequest.SuggestedReason?.ToLower() ?? "");
    }

    [Fact]
    public async Task Chat_PastDateRequest_RejectsPolitelyWithoutDraft()
    {
        // ARRANGE: Ngày trong quá khứ
        var (context, uow, leaveService, fallbackService) = CreateFallbackService();
        await SeedDefaultLeaveTypeAndUserAsync(context);
        var assistantContext = CreateTestContext();

        string prompt = "Tôi muốn xin nghỉ ngày 01/01/2020 do bị ốm";

        // ACT
        var result = await fallbackService.GenerateResponseAsync(prompt, assistantContext);

        // ASSERT
        Assert.NotNull(result);
        Assert.Null(result.DraftLeaveRequest);
        Assert.Contains("quá khứ", result.Reply);
    }

    [Fact]
    public async Task Chat_WeekendOrHolidayRequest_RejectsAndSuggestsNextWorkingDay()
    {
        // ARRANGE: Ngày 13/12/2026 là Chủ Nhật (cuối tuần)
        var (context, uow, leaveService, fallbackService) = CreateFallbackService();
        await SeedDefaultLeaveTypeAndUserAsync(context);
        var assistantContext = CreateTestContext();

        string prompt = "Tôi muốn xin nghỉ ngày 13/12/2026 lý do đi du lịch";

        // ACT
        var result = await fallbackService.GenerateResponseAsync(prompt, assistantContext);

        // ASSERT
        Assert.NotNull(result);
        Assert.Null(result.DraftLeaveRequest);
        Assert.Contains("Chủ Nhật", result.Reply);
        Assert.Contains("Gợi ý ngày làm việc", result.Reply);
    }

    [Fact]
    public async Task Chat_InvalidDateFormat_ReturnsFriendlyMessageNoException()
    {
        // ARRANGE: Ngày không tồn tại trên lịch (31/02/2026)
        var (context, uow, leaveService, fallbackService) = CreateFallbackService();
        await SeedDefaultLeaveTypeAndUserAsync(context);
        var assistantContext = CreateTestContext();

        string prompt = "xin nghi ngay 31/02/2026 ly do ve que";

        // ACT
        var result = await fallbackService.GenerateResponseAsync(prompt, assistantContext);

        // ASSERT
        Assert.NotNull(result);
        Assert.Null(result.DraftLeaveRequest);
        Assert.Contains("không hợp lệ trên lịch", result.Reply);
    }

    [Fact]
    public async Task Chat_OffTopicQuestion_ReturnsPoliteScopeBoundaryMessage()
    {
        // ARRANGE: Câu hỏi ngoài lề không thuộc phạm vi HRM
        var (context, uow, leaveService, fallbackService) = CreateFallbackService();
        await SeedDefaultLeaveTypeAndUserAsync(context);
        var assistantContext = CreateTestContext();

        string prompt = "Hôm nay ăn gì?";

        // ACT
        var result = await fallbackService.GenerateResponseAsync(prompt, assistantContext);

        // ASSERT
        Assert.NotNull(result);
        Assert.Null(result.DraftLeaveRequest);
        Assert.Contains("chưa hỗ trợ nội dung ngoài công việc này", result.Reply);
    }
}
