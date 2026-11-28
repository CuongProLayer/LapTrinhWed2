using System.Security.Claims;
using ApiDemo.Data;
using ApiDemo.DTOs.LeaveRequests;
using ApiDemo.Exceptions;
using ApiDemo.Models;
using ApiDemo.Repositories;
using ApiDemo.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using Xunit;

namespace APIdemo.Tests;

public class TestUnitOfWork : IUnitOfWork
{
    public AppDbContext Context { get; }
    public IUserRepository Users { get; }
    public ILeaveRequestRepository LeaveRequests { get; }
    public ILeaveBalanceRepository LeaveBalances { get; }
    public IHolidayRepository Holidays { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    public TestUnitOfWork(AppDbContext context)
    {
        Context = context;
        Users = new UserRepository(context);
        LeaveRequests = new LeaveRequestRepository(context);
        LeaveBalances = new LeaveBalanceRepository(context);
        Holidays = new HolidayRepository(context);
        RefreshTokens = new RefreshTokenRepository(context);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Context.SaveChangesAsync(cancellationToken);

    public Task<IDbContextTransaction> BeginTransactionAsync()
    {
        var mock = new Mock<IDbContextTransaction>();
        return Task.FromResult(mock.Object);
    }

    public Task CommitAsync() => Context.SaveChangesAsync();
    public Task RollbackAsync() => Task.CompletedTask;
    public void Dispose() => Context.Dispose();
}

public class LeaveRequestServiceTests
{
    private static (AppDbContext context, IUnitOfWork uow, Mock<INotificationService> notifMock, LeaveRequestService service) CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        var uow = new TestUnitOfWork(context);
        var notifMock = new Mock<INotificationService>();
        var service = new LeaveRequestService(uow, notifMock.Object);

        return (context, uow, notifMock, service);
    }

    private static ClaimsPrincipal CreateClaimsPrincipal(int userId, string role = "Employee", string fullName = "Nguyen Van A", int departmentId = 1)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role),
            new(ClaimTypes.Name, fullName),
            new("sub", userId.ToString()),
            new("DepartmentId", departmentId.ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    private static async Task SeedDefaultLeaveTypeAsync(AppDbContext context)
    {
        if (!await context.LeaveTypes.AnyAsync())
        {
            context.LeaveTypes.Add(new LeaveType
            {
                Id = 1,
                Name = "Nghỉ phép năm (Quỹ chung)",
                DefaultDaysPerYear = 12,
                IsActive = true
            });
            await context.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Test1_CalculateDays_ExcludesWeekendsAndHolidays()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        // 2026-05-15 là Thứ Sáu
        // 2026-05-16 là Thứ Bảy (nghỉ)
        // 2026-05-17 là Chủ Nhật (nghỉ)
        // 2026-05-18 là Thứ Hai (Ngày lễ)
        // 2026-05-19 là Thứ Ba (làm việc)
        context.Holidays.Add(new Holiday
        {
            Name = "Ngày lễ thử nghiệm",
            Date = new DateTime(2026, 5, 18),
            Year = 2026,
            Type = "Public",
            IsActive = true
        });
        await context.SaveChangesAsync();

        var dto = new CalculateLeaveDaysDto
        {
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 5, 15),
            EndDate = new DateTime(2026, 5, 19),
            Session = "FullDay"
        };

        // ACT
        var result = await service.CalculateDaysAsync(dto, null);

        // ASSERT
        // Tổng số ngày trong khoảng là 5 ngày, nhưng T7 + CN = 2 ngày, Lễ = 1 ngày => Còn đúng 2 ngày làm việc (T6 và T3)
        Assert.Equal(2m, result.TotalWorkingDays);
        Assert.Equal(2, result.WeekendDaysCount);
        Assert.Equal(1, result.HolidayDaysCount);
    }

    [Fact]
    public async Task Test2_CreateAsync_ExceedingAnnual12DaysCeiling_ThrowsBadRequest()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        var user = new User
        {
            Id = 10,
            FullName = "Tran Thi B",
            Email = "user10@company.com",
            Password = "password",
            Role = "Employee",
            DepartmentId = 1,
            IsActive = true
        };
        context.Users.Add(user);

        // Nhân viên đã có 10 ngày Approved trong năm 2026 (từ 2026-03-02 đến 2026-03-13: 10 ngày làm việc)
        context.LeaveRequests.Add(new LeaveRequest
        {
            UserId = 10,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 3, 2),
            EndDate = new DateTime(2026, 3, 13),
            Session = "FullDay",
            TotalDays = 10m,
            NumberOfDays = 10,
            Reason = "Đơn nghỉ cũ 10 ngày",
            Status = "Approved"
        });

        context.LeaveBalances.Add(new LeaveBalance
        {
            UserId = 10,
            LeaveTypeId = 1,
            Year = 2026,
            TotalDays = 12m,
            UsedDays = 10m,
            PendingDays = 0m
        });
        await context.SaveChangesAsync();

        // Xin tiếp 3 ngày làm việc (2026-06-01 Thứ Hai đến 2026-06-03 Thứ Tư) -> Tổng 13 > 12 trần quy định
        var dto = new CreateLeaveRequestDto
        {
            UserId = 10,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 6, 1),
            EndDate = new DateTime(2026, 6, 3),
            Session = "FullDay",
            Reason = "Xin nghỉ phép việc gia đình"
        };
        var principal = CreateClaimsPrincipal(10, "Employee", "Tran Thi B");

        // ACT & ASSERT
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto, principal));
        Assert.Contains("Vượt giới hạn tối đa", ex.Message);
    }

    [Fact]
    public async Task Test3_CreateAsync_ZeroRemainingDays_ThrowsBadRequest()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        var user = new User
        {
            Id = 20,
            FullName = "Le Van C",
            Email = "user20@company.com",
            Password = "password",
            Role = "Employee",
            DepartmentId = 1,
            IsActive = true
        };
        context.Users.Add(user);

        // Đã có đơn nghỉ Approved đủ 12 ngày trong năm 2026
        context.LeaveRequests.Add(new LeaveRequest
        {
            UserId = 20,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 4, 1),
            EndDate = new DateTime(2026, 4, 16),
            Session = "FullDay",
            TotalDays = 12m,
            NumberOfDays = 12,
            Reason = "Đã dùng hết 12 ngày",
            Status = "Approved"
        });

        // Đã dùng hết toàn bộ 12 ngày phép (còn lại 0 ngày)
        context.LeaveBalances.Add(new LeaveBalance
        {
            UserId = 20,
            LeaveTypeId = 1,
            Year = 2026,
            TotalDays = 12m,
            UsedDays = 12m,
            PendingDays = 0m
        });
        await context.SaveChangesAsync();

        var dto = new CreateLeaveRequestDto
        {
            UserId = 20,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 8, 3), // Thứ 2
            EndDate = new DateTime(2026, 8, 3),
            Session = "FullDay",
            Reason = "Xin nghỉ phép cá nhân"
        };
        var principal = CreateClaimsPrincipal(20, "Employee", "Le Van C");

        // ACT & ASSERT
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto, principal));
        Assert.Contains("Vượt giới hạn tối đa", ex.Message);
    }

    [Fact]
    public async Task Test4_CreateAsync_SelfOverlappingDates_ThrowsBadRequest()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        var user = new User
        {
            Id = 30,
            FullName = "Pham Thi D",
            Email = "user30@company.com",
            Password = "password",
            Role = "Employee",
            DepartmentId = 1,
            IsActive = true
        };
        context.Users.Add(user);

        context.LeaveBalances.Add(new LeaveBalance
        {
            UserId = 30,
            LeaveTypeId = 1,
            Year = 2026,
            TotalDays = 12m,
            UsedDays = 0m,
            PendingDays = 2m
        });

        // Đã có 1 đơn Pending từ 2026-09-07 đến 2026-09-08
        context.LeaveRequests.Add(new LeaveRequest
        {
            UserId = 30,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 9, 7),
            EndDate = new DateTime(2026, 9, 8),
            Session = "FullDay",
            TotalDays = 2m,
            NumberOfDays = 2,
            Reason = "Đơn nghỉ cũ",
            Status = "Pending"
        });
        await context.SaveChangesAsync();

        // Tạo đơn mới trùng lặp một phần: 2026-09-08 đến 2026-09-09
        var dto = new CreateLeaveRequestDto
        {
            UserId = 30,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 9, 8),
            EndDate = new DateTime(2026, 9, 9),
            Session = "FullDay",
            Reason = "Đơn trùng lặp thời gian"
        };
        var principal = CreateClaimsPrincipal(30, "Employee", "Pham Thi D");

        // ACT & ASSERT
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto, principal));
        Assert.Contains("Bạn đã có đơn nghỉ phép", ex.Message);
    }

    [Fact]
    public async Task Test5_CreateAsync_DailyQuotaMax3PeopleExceeded_ThrowsBadRequest()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        // Tạo 4 nhân viên
        for (int i = 1; i <= 4; i++)
        {
            context.Users.Add(new User
            {
                Id = 100 + i,
                FullName = $"Nhân sự {i}",
                Email = $"emp{i}@company.com",
                Password = "password",
                Role = "Employee",
                DepartmentId = 1,
                IsActive = true
            });
            context.LeaveBalances.Add(new LeaveBalance
            {
                UserId = 100 + i,
                LeaveTypeId = 1,
                Year = 2026,
                TotalDays = 12m,
                UsedDays = 0m,
                PendingDays = (i <= 3 ? 1m : 0m)
            });
        }

        // 3 nhân viên đầu tiên đã có đơn Approved/Pending vào ngày 2026-10-14 (Thứ 4)
        var targetDate = new DateTime(2026, 10, 14);
        for (int i = 1; i <= 3; i++)
        {
            context.LeaveRequests.Add(new LeaveRequest
            {
                UserId = 100 + i,
                LeaveTypeId = 1,
                StartDate = targetDate,
                EndDate = targetDate,
                Session = "FullDay",
                TotalDays = 1m,
                NumberOfDays = 1,
                Reason = $"Nhân viên {i} xin nghỉ",
                Status = i == 1 ? "Approved" : "Pending"
            });
        }
        await context.SaveChangesAsync();

        // Nhân viên thứ 4 nộp đơn vào đúng ngày 2026-10-14
        var dto = new CreateLeaveRequestDto
        {
            UserId = 104,
            LeaveTypeId = 1,
            StartDate = targetDate,
            EndDate = targetDate,
            Session = "FullDay",
            Reason = "Nhân viên thứ 4 xin nghỉ cùng ngày"
        };
        var principal = CreateClaimsPrincipal(104, "Employee", "Nhân sự 4");

        // ACT & ASSERT
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(dto, principal));
        Assert.Contains("tối đa 3 người nghỉ", ex.Message);
    }

    [Fact]
    public async Task Test6_ApproveAsync_MovesPendingDaysToUsedDays()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        var dept = new Department { Id = 5, Name = "Phòng Kỹ thuật", Code = "TECH", ManagerId = 999, IsActive = true };
        context.Departments.Add(dept);

        var employee = new User
        {
            Id = 50,
            FullName = "Hoang Nhan Vien",
            Email = "emp50@company.com",
            Password = "password",
            Role = "Employee",
            DepartmentId = 5,
            LeaveDays = 12,
            IsActive = true
        };
        var manager = new User
        {
            Id = 999,
            FullName = "Tran Truong Phong",
            Email = "manager@company.com",
            Password = "password",
            Role = "Manager",
            DepartmentId = 5,
            IsActive = true
        };
        context.Users.AddRange(employee, manager);

        var balance = new LeaveBalance
        {
            UserId = 50,
            LeaveTypeId = 1,
            Year = 2026,
            TotalDays = 12m,
            UsedDays = 0m,
            PendingDays = 2m
        };
        context.LeaveBalances.Add(balance);

        var leaveReq = new LeaveRequest
        {
            Id = 501,
            UserId = 50,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 11, 2),
            EndDate = new DateTime(2026, 11, 3),
            Session = "FullDay",
            TotalDays = 2m,
            NumberOfDays = 2,
            Reason = "Xin nghỉ phép 2 ngày",
            Status = "Pending"
        };
        context.LeaveRequests.Add(leaveReq);
        await context.SaveChangesAsync();

        var managerPrincipal = CreateClaimsPrincipal(999, "Manager", "Tran Truong Phong", departmentId: 5);

        // ACT
        var result = await service.ApproveAsync(leaveReq.Id, 999, "Duyệt đơn", managerPrincipal);

        // ASSERT
        Assert.Equal("Approved", result.Status);

        var updatedBalance = await context.LeaveBalances.FirstAsync(b => b.UserId == 50 && b.Year == 2026);
        Assert.Equal(0m, updatedBalance.PendingDays);
        Assert.Equal(2m, updatedBalance.UsedDays);
    }

    [Fact]
    public async Task Test7_RejectAndCancel_RefundsPendingDaysToZero()
    {
        // ARRANGE
        var (context, uow, notifMock, service) = CreateService();
        await SeedDefaultLeaveTypeAsync(context);

        var dept = new Department { Id = 6, Name = "Phòng Kinh doanh", Code = "SALES", ManagerId = 888, IsActive = true };
        context.Departments.Add(dept);

        var employee = new User
        {
            Id = 60,
            FullName = "Do Nhan Vien Sales",
            Email = "sales60@company.com",
            Password = "password",
            Role = "Employee",
            DepartmentId = 6,
            IsActive = true
        };
        var manager = new User
        {
            Id = 888,
            FullName = "Pham Truong Phong Sales",
            Email = "mgr.sales@company.com",
            Password = "password",
            Role = "Manager",
            DepartmentId = 6,
            IsActive = true
        };
        context.Users.AddRange(employee, manager);

        var balance = new LeaveBalance
        {
            UserId = 60,
            LeaveTypeId = 1,
            Year = 2026,
            TotalDays = 12m,
            UsedDays = 0m,
            PendingDays = 3m
        };
        context.LeaveBalances.Add(balance);

        var leaveReq = new LeaveRequest
        {
            Id = 601,
            UserId = 60,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 12, 1),
            EndDate = new DateTime(2026, 12, 3),
            Session = "FullDay",
            TotalDays = 3m,
            NumberOfDays = 3,
            Reason = "Xin nghỉ phép cuối năm",
            Status = "Pending"
        };
        context.LeaveRequests.Add(leaveReq);
        await context.SaveChangesAsync();

        var managerPrincipal = CreateClaimsPrincipal(888, "Manager", "Pham Truong Phong Sales", departmentId: 6);

        // ACT: Manager Reject
        var rejectedResult = await service.RejectAsync(leaveReq.Id, 888, "Công ty đang vào đợt chạy doanh số", managerPrincipal);

        // ASSERT: Trạng thái Rejected và PendingDays được hoàn về 0, TotalDays giữ nguyên 12
        Assert.Equal("Rejected", rejectedResult.Status);
        var balanceAfterReject = await context.LeaveBalances.FirstAsync(b => b.UserId == 60 && b.Year == 2026);
        Assert.Equal(0m, balanceAfterReject.PendingDays);
        Assert.Equal(0m, balanceAfterReject.UsedDays);
        Assert.Equal(12m, balanceAfterReject.TotalDays);

        // KIỂM THỬ THÊM CHO LUỒNG TỰ HỦY (Cancel):
        // Giả sử có đơn thứ 2
        var leaveReq2 = new LeaveRequest
        {
            Id = 602,
            UserId = 60,
            LeaveTypeId = 1,
            StartDate = new DateTime(2026, 12, 10),
            EndDate = new DateTime(2026, 12, 10),
            Session = "FullDay",
            TotalDays = 1m,
            NumberOfDays = 1,
            Reason = "Xin nghỉ việc riêng",
            Status = "Pending"
        };
        context.LeaveRequests.Add(leaveReq2);
        balanceAfterReject.PendingDays = 1m;
        await context.SaveChangesAsync();

        var employeePrincipal = CreateClaimsPrincipal(60, "Employee", "Do Nhan Vien Sales", departmentId: 6);
        var cancelledResult = await service.CancelAsync(leaveReq2.Id, employeePrincipal);

        Assert.Equal("Cancelled", cancelledResult.Status);
        var balanceAfterCancel = await context.LeaveBalances.FirstAsync(b => b.UserId == 60 && b.Year == 2026);
        Assert.Equal(0m, balanceAfterCancel.PendingDays);
        Assert.Equal(0m, balanceAfterCancel.UsedDays);
        Assert.Equal(12m, balanceAfterCancel.TotalDays);
    }
}
