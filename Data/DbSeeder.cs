using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Data;

public static class DbSeeder
{
    public static void Initialize(AppDbContext context)
    {
        const int currentYear = 2026;

        // ─────────────────────────────────────────────────────────────
        // 1. Seed 4 Loại phép chuẩn (LeaveTypes)
        // ─────────────────────────────────────────────────────────────
        var annualType = context.LeaveTypes.FirstOrDefault(lt => lt.Name.Contains("Phép năm"));
        if (annualType == null)
        {
            annualType = new LeaveType
            {
                Name = "Phép năm",
                Description = "Nghỉ phép hưởng nguyên lương theo quy định hàng năm",
                DefaultDaysPerYear = 12,
                IsCarryOverAllowed = true,
                RequiresDocument = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            context.LeaveTypes.Add(annualType);
        }
        else
        {
            annualType.DefaultDaysPerYear = 12;
            annualType.IsActive = true;
        }

        var sickType = context.LeaveTypes.FirstOrDefault(lt => lt.Name.Contains("Nghỉ ốm"));
        if (sickType == null)
        {
            sickType = new LeaveType
            {
                Name = "Nghỉ ốm",
                Description = "Nghỉ ốm đau có xác nhận của cơ sở y tế",
                DefaultDaysPerYear = 5,
                IsCarryOverAllowed = false,
                RequiresDocument = true,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            context.LeaveTypes.Add(sickType);
        }
        else
        {
            sickType.DefaultDaysPerYear = 5;
            sickType.IsActive = true;
        }

        var personalType = context.LeaveTypes.FirstOrDefault(lt => lt.Name.Contains("việc riêng"));
        if (personalType == null)
        {
            personalType = new LeaveType
            {
                Name = "Nghỉ việc riêng",
                Description = "Nghỉ kết hôn, gia đình có việc hiếu hỷ theo quy định",
                DefaultDaysPerYear = 3,
                IsCarryOverAllowed = false,
                RequiresDocument = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            context.LeaveTypes.Add(personalType);
        }
        else
        {
            personalType.DefaultDaysPerYear = 3;
            personalType.IsActive = true;
        }

        var unpaidType = context.LeaveTypes.FirstOrDefault(lt => lt.Name.Contains("không lương"));
        if (unpaidType == null)
        {
            unpaidType = new LeaveType
            {
                Name = "Nghỉ không lương",
                Description = "Nghỉ việc riêng không hưởng lương",
                DefaultDaysPerYear = 0,
                IsCarryOverAllowed = false,
                RequiresDocument = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            context.LeaveTypes.Add(unpaidType);
        }
        else
        {
            unpaidType.DefaultDaysPerYear = 0;
            unpaidType.IsActive = true;
        }

        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 2. Seed Ngày lễ Việt Nam năm 2026 (Holidays)
        // ─────────────────────────────────────────────────────────────
        var holidays2026 = new List<Holiday>
        {
            new() { Name = "Tết Dương Lịch", Date = new DateTime(2026, 1, 1), Year = 2026, Type = "National", Note = "Nghỉ Tết Dương Lịch toàn quốc", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Tết Nguyên Đán (29 Tết)", Date = new DateTime(2026, 2, 16), Year = 2026, Type = "National", Note = "Nghỉ Tết Âm lịch", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Tết Nguyên Đán (30 Tết)", Date = new DateTime(2026, 2, 17), Year = 2026, Type = "National", Note = "Giao thừa Tết Bính Ngọ", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Tết Nguyên Đán (Mùng 1)", Date = new DateTime(2026, 2, 18), Year = 2026, Type = "National", Note = "Mùng 1 Tết Âm lịch", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Tết Nguyên Đán (Mùng 2)", Date = new DateTime(2026, 2, 19), Year = 2026, Type = "National", Note = "Mùng 2 Tết Âm lịch", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Tết Nguyên Đán (Mùng 3)", Date = new DateTime(2026, 2, 20), Year = 2026, Type = "National", Note = "Mùng 3 Tết Âm lịch", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Giỗ Tổ Hùng Vương", Date = new DateTime(2026, 4, 26), Year = 2026, Type = "National", Note = "10/3 Âm lịch", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Ngày Giải phóng miền Nam", Date = new DateTime(2026, 4, 30), Year = 2026, Type = "National", Note = "Chiến thắng 30/4", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Ngày Quốc tế Lao động", Date = new DateTime(2026, 5, 1), Year = 2026, Type = "National", Note = "Quốc tế lao động 1/5", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Ngày Quốc khánh", Date = new DateTime(2026, 9, 2), Year = 2026, Type = "National", Note = "Quốc khánh nước CHXHCN Việt Nam", IsActive = true, CreatedAt = DateTime.Now },
            new() { Name = "Ngày Quốc khánh (Nghỉ thêm)", Date = new DateTime(2026, 9, 3), Year = 2026, Type = "National", Note = "Nghỉ liền kề Quốc khánh", IsActive = true, CreatedAt = DateTime.Now }
        };

        foreach (var h in holidays2026)
        {
            if (!context.Holidays.Any(item => item.Name == h.Name && item.Date.Date == h.Date.Date))
            {
                context.Holidays.Add(h);
            }
        }
        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 3. Seed 4 Phòng ban chuẩn (Departments)
        // ─────────────────────────────────────────────────────────────
        var bodDept = context.Departments.FirstOrDefault(d => d.Code == "BOD" || d.Name == "Ban Giám Đốc");
        if (bodDept == null)
        {
            bodDept = new Department { Name = "Ban Giám Đốc", Code = "BOD", Description = "Ban Giám Đốc điều hành công ty", IsActive = true, CreatedAt = DateTime.Now };
            context.Departments.Add(bodDept);
        }

        var itDept = context.Departments.FirstOrDefault(d => d.Code == "IT" || d.Name.Contains("Công Nghệ"));
        if (itDept == null)
        {
            itDept = new Department { Name = "Phòng Công Nghệ", Code = "IT", Description = "Phát triển phần mềm và hạ tầng công nghệ", IsActive = true, CreatedAt = DateTime.Now };
            context.Departments.Add(itDept);
        }
        else
        {
            itDept.Name = "Phòng Công Nghệ";
            itDept.Code = "IT";
        }

        var hrDept = context.Departments.FirstOrDefault(d => d.Code == "HR" || d.Name.Contains("Nhân Sự"));
        if (hrDept == null)
        {
            hrDept = new Department { Name = "Phòng Nhân Sự", Code = "HR", Description = "Quản lý nhân sự, tuyển dụng và chế độ chính sách", IsActive = true, CreatedAt = DateTime.Now };
            context.Departments.Add(hrDept);
        }
        else
        {
            hrDept.Name = "Phòng Nhân Sự";
            hrDept.Code = "HR";
        }

        var accDept = context.Departments.FirstOrDefault(d => d.Code == "ACC" || d.Name.Contains("Kế Toán"));
        if (accDept == null)
        {
            accDept = new Department { Name = "Phòng Kế Toán", Code = "ACC", Description = "Quản lý tài chính, kiểm toán và ngân sách doanh nghiệp", IsActive = true, CreatedAt = DateTime.Now };
            context.Departments.Add(accDept);
        }
        else
        {
            accDept.Name = "Phòng Kế Toán";
            accDept.Code = "ACC";
        }

        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 4. Seed 18 Nhân sự mẫu chuẩn (Users) phân bổ 4 phòng ban
        // ─────────────────────────────────────────────────────────────
        var sampleUsers = new List<User>
        {
            // Ban Giám Đốc (4)
            new() { FullName = "Trần Giám Đốc", Username = "director.bod", Email = "director.bod@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Manager@123"), Role = UserRoles.Manager, Department = bodDept.Name, DepartmentId = bodDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Lê Phó Giám Đốc", Username = "deputy.bod", Email = "deputy.bod@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Manager@123"), Role = UserRoles.Manager, Department = bodDept.Name, DepartmentId = bodDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Nguyễn Thư Ký BOD", Username = "secretary.bod", Email = "secretary.bod@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = bodDept.Name, DepartmentId = bodDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Phạm Trợ Lý BOD", Username = "assistant.bod", Email = "assistant.bod@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = bodDept.Name, DepartmentId = bodDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },

            // Phòng Nhân Sự (4)
            new() { FullName = "Nguyễn Văn Admin", Username = "hr.admin", Email = "hr.admin@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Admin@123"), Role = UserRoles.Admin, Department = hrDept.Name, DepartmentId = hrDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Trần Tuyển Dụng HR", Username = "recruiter.hr", Email = "recruiter.hr@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = hrDept.Name, DepartmentId = hrDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Lê Chế Độ HR", Username = "cb.hr", Email = "cb.hr@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = hrDept.Name, DepartmentId = hrDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Hoàng Đào Tạo HR", Username = "trainer.hr", Email = "trainer.hr@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = hrDept.Name, DepartmentId = hrDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },

            // Phòng Công Nghệ (5)
            new() { FullName = "Trần Trưởng Phòng IT", Username = "manager.it", Email = "manager.it@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Manager@123"), Role = UserRoles.Manager, Department = itDept.Name, DepartmentId = itDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Phạm Nhân Viên IT 1", Username = "emp1.it", Email = "emp1.it@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = itDept.Name, DepartmentId = itDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Hoàng Nhân Viên IT 2", Username = "emp2.it", Email = "emp2.it@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = itDept.Name, DepartmentId = itDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Vũ Nhân Viên IT 3", Username = "emp3.it", Email = "emp3.it@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = itDept.Name, DepartmentId = itDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Đặng Kiểm Thử IT", Username = "qa.it", Email = "qa.it@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = itDept.Name, DepartmentId = itDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },

            // Phòng Kế Toán (5)
            new() { FullName = "Phạm Trưởng Phòng Kế Toán", Username = "manager.acc", Email = "manager.acc@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Manager@123"), Role = UserRoles.Manager, Department = accDept.Name, DepartmentId = accDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Bùi Kế Toán 1", Username = "emp1.acc", Email = "emp1.acc@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = accDept.Name, DepartmentId = accDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Đỗ Kế Toán 2", Username = "emp2.acc", Email = "emp2.acc@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = accDept.Name, DepartmentId = accDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Võ Kế Toán 3", Username = "emp3.acc", Email = "emp3.acc@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = accDept.Name, DepartmentId = accDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now },
            new() { FullName = "Dương Thủ Quỹ ACC", Username = "cashier.acc", Email = "cashier.acc@company.com", Password = BCrypt.Net.BCrypt.HashPassword("Emp@123"), Role = UserRoles.Employee, Department = accDept.Name, DepartmentId = accDept.Id, LeaveDays = 12, IsActive = true, CreatedAt = DateTime.Now }
        };

        foreach (var u in sampleUsers)
        {
            var existing = context.Users.FirstOrDefault(x => x.Email == u.Email);
            if (existing == null)
            {
                context.Users.Add(u);
            }
            else
            {
                // Chỉ cập nhật mật khẩu nếu mật khẩu trong DB chưa được hash bằng BCrypt
                if (string.IsNullOrEmpty(existing.Password) || !existing.Password.StartsWith("$2"))
                {
                    existing.Password = u.Password;
                }
                existing.IsActive = true;
            }
        }
        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 5. Cập nhật ManagerId cho từng phòng ban
        // ─────────────────────────────────────────────────────────────
        var dirUser = context.Users.First(u => u.Email == "director.bod@company.com");
        var adminUser = context.Users.First(u => u.Email == "hr.admin@company.com");
        var itMgrUser = context.Users.First(u => u.Email == "manager.it@company.com");
        var accMgrUser = context.Users.First(u => u.Email == "manager.acc@company.com");

        bodDept.ManagerId = dirUser.Id;
        hrDept.ManagerId = adminUser.Id;
        itDept.ManagerId = itMgrUser.Id;
        accDept.ManagerId = accMgrUser.Id;
        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 6. Seed 30 Đơn nghỉ phép (LeaveRequests) phân bổ đều 4 phòng ban
        // ─────────────────────────────────────────────────────────────
        var userDict = context.Users.ToDictionary(u => u.Email);

        var sampleRequests = new List<LeaveRequest>
        {
            // === [A] ĐƠN NGHỈ HÔM NAY (APPROVED) ĐỂ KPI "NGHỈ HÔM NAY" = 2 ===
            new()
            {
                UserId = userDict["emp1.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 11, 27),
                EndDate = new DateTime(2026, 11, 30),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 4,
                Reason = "Tham gia hội thảo quốc tế công nghệ phần mềm Tech Summit",
                Status = "Approved",
                ReviewedById = itMgrUser.Id,
                ApprovedBy = itMgrUser.Id,
                ReviewNote = "Đã duyệt, công việc bàn giao cho emp2.",
                ReviewedAt = new DateTime(2026, 11, 26, 14, 0, 0),
                ApprovedAt = new DateTime(2026, 11, 26, 14, 0, 0),
                CreatedAt = new DateTime(2026, 11, 25, 9, 30, 0)
            },
            new()
            {
                UserId = userDict["emp1.acc@company.com"].Id,
                LeaveTypeId = personalType.Id,
                StartDate = new DateTime(2026, 11, 28),
                EndDate = new DateTime(2026, 11, 28),
                Session = "FullDay",
                TotalDays = 1m,
                NumberOfDays = 1,
                Reason = "Nghỉ giải quyết thủ tục hành chính gia đình đột xuất",
                Status = "Approved",
                ReviewedById = accMgrUser.Id,
                ApprovedBy = accMgrUser.Id,
                ReviewNote = "Duyệt việc riêng 1 ngày.",
                ReviewedAt = new DateTime(2026, 11, 27, 16, 30, 0),
                ApprovedAt = new DateTime(2026, 11, 27, 16, 30, 0),
                CreatedAt = new DateTime(2026, 11, 27, 8, 15, 0)
            },

            // === [B] BAN GIÁM ĐỐC (BOD) - APPROVED (4 đơn) ===
            new()
            {
                UserId = userDict["secretary.bod@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 1, 12),
                EndDate = new DateTime(2026, 1, 13),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép thăm gia đình đầu năm mới",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Đã sắp xếp lịch họp, duyệt.",
                ReviewedAt = new DateTime(2026, 1, 10, 10, 0, 0),
                ApprovedAt = new DateTime(2026, 1, 10, 10, 0, 0),
                CreatedAt = new DateTime(2026, 1, 8, 15, 0, 0)
            },
            new()
            {
                UserId = userDict["assistant.bod@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 3, 16),
                EndDate = new DateTime(2026, 3, 17),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép giải quyết việc gia đình",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Đồng ý.",
                ReviewedAt = new DateTime(2026, 3, 14, 11, 0, 0),
                ApprovedAt = new DateTime(2026, 3, 14, 11, 0, 0),
                CreatedAt = new DateTime(2026, 3, 12, 9, 0, 0)
            },
            new()
            {
                UserId = userDict["deputy.bod@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 5, 14),
                EndDate = new DateTime(2026, 5, 15),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép thường niên",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Duyệt nghỉ phép năm.",
                ReviewedAt = new DateTime(2026, 5, 12, 16, 0, 0),
                ApprovedAt = new DateTime(2026, 5, 12, 16, 0, 0),
                CreatedAt = new DateTime(2026, 5, 10, 8, 30, 0)
            },
            new()
            {
                UserId = userDict["director.bod@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 7, 9),
                EndDate = new DateTime(2026, 7, 10),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép cá nhân",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Bàn giao công việc cho Phó Giám đốc.",
                ReviewedAt = new DateTime(2026, 7, 7, 9, 0, 0),
                ApprovedAt = new DateTime(2026, 7, 7, 9, 0, 0),
                CreatedAt = new DateTime(2026, 7, 5, 14, 0, 0)
            },

            // === [C] PHÒNG NHÂN SỰ (HR) - APPROVED (4 đơn) ===
            new()
            {
                UserId = userDict["recruiter.hr@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 2, 9),
                EndDate = new DateTime(2026, 2, 10),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ về quê chuẩn bị Tết gia đình",
                Status = "Approved",
                ReviewedById = adminUser.Id,
                ApprovedBy = adminUser.Id,
                ReviewNote = "Đã hoàn thành KPI tuyển dụng tháng 1, duyệt.",
                ReviewedAt = new DateTime(2026, 2, 7, 11, 0, 0),
                ApprovedAt = new DateTime(2026, 2, 7, 11, 0, 0),
                CreatedAt = new DateTime(2026, 2, 5, 10, 0, 0)
            },
            new()
            {
                UserId = userDict["cb.hr@company.com"].Id,
                LeaveTypeId = sickType.Id,
                StartDate = new DateTime(2026, 4, 8),
                EndDate = new DateTime(2026, 4, 9),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ điều trị sốt phát ban theo chỉ định cơ sở y tế",
                Status = "Approved",
                ReviewedById = adminUser.Id,
                ApprovedBy = adminUser.Id,
                ReviewNote = "Đã nộp giấy xác nhận y tế hợp lệ.",
                ReviewedAt = new DateTime(2026, 4, 8, 8, 30, 0),
                ApprovedAt = new DateTime(2026, 4, 8, 8, 30, 0),
                CreatedAt = new DateTime(2026, 4, 7, 20, 0, 0)
            },
            new()
            {
                UserId = userDict["trainer.hr@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 6, 11),
                EndDate = new DateTime(2026, 6, 12),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép sau khóa đào tạo hội nhập tân sinh viên",
                Status = "Approved",
                ReviewedById = adminUser.Id,
                ApprovedBy = adminUser.Id,
                ReviewNote = "Khóa đào tạo hoàn thành xuất sắc, duyệt nghỉ phép.",
                ReviewedAt = new DateTime(2026, 6, 9, 14, 0, 0),
                ApprovedAt = new DateTime(2026, 6, 9, 14, 0, 0),
                CreatedAt = new DateTime(2026, 6, 8, 9, 0, 0)
            },
            new()
            {
                UserId = userDict["hr.admin@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 8, 13),
                EndDate = new DateTime(2026, 8, 14),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép cá nhân",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Duyệt nghỉ phép năm cho Quản trị viên HR.",
                ReviewedAt = new DateTime(2026, 8, 11, 10, 0, 0),
                ApprovedAt = new DateTime(2026, 8, 11, 10, 0, 0),
                CreatedAt = new DateTime(2026, 8, 9, 11, 0, 0)
            },

            // === [D] PHÒNG CÔNG NGHỆ (IT) - APPROVED (4 đơn khác) ===
            new()
            {
                UserId = userDict["emp2.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 3, 5),
                EndDate = new DateTime(2026, 3, 6),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép đi du lịch cùng gia đình",
                Status = "Approved",
                ReviewedById = itMgrUser.Id,
                ApprovedBy = itMgrUser.Id,
                ReviewNote = "Duyệt nghỉ 2 ngày, đã giao task cho emp1.",
                ReviewedAt = new DateTime(2026, 3, 3, 15, 0, 0),
                ApprovedAt = new DateTime(2026, 3, 3, 15, 0, 0),
                CreatedAt = new DateTime(2026, 3, 1, 10, 0, 0)
            },
            new()
            {
                UserId = userDict["emp3.it@company.com"].Id,
                LeaveTypeId = personalType.Id,
                StartDate = new DateTime(2026, 5, 21),
                EndDate = new DateTime(2026, 5, 22),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Gia đình tổ chức đám cưới em ruột",
                Status = "Approved",
                ReviewedById = itMgrUser.Id,
                ApprovedBy = itMgrUser.Id,
                ReviewNote = "Chúc mừng gia đình, đồng ý cho nghỉ.",
                ReviewedAt = new DateTime(2026, 5, 19, 11, 0, 0),
                ApprovedAt = new DateTime(2026, 5, 19, 11, 0, 0),
                CreatedAt = new DateTime(2026, 5, 18, 9, 0, 0)
            },
            new()
            {
                UserId = userDict["qa.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 7, 23),
                EndDate = new DateTime(2026, 7, 24),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép giải quyết việc gia đình",
                Status = "Approved",
                ReviewedById = itMgrUser.Id,
                ApprovedBy = itMgrUser.Id,
                ReviewNote = "Đã test xong release sprint 14, duyệt.",
                ReviewedAt = new DateTime(2026, 7, 21, 16, 0, 0),
                ApprovedAt = new DateTime(2026, 7, 21, 16, 0, 0),
                CreatedAt = new DateTime(2026, 7, 20, 10, 0, 0)
            },
            new()
            {
                UserId = userDict["manager.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 9, 10),
                EndDate = new DateTime(2026, 9, 11),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép thường niên",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Duyệt nghỉ phép năm cho Trưởng phòng IT.",
                ReviewedAt = new DateTime(2026, 9, 8, 9, 0, 0),
                ApprovedAt = new DateTime(2026, 9, 8, 9, 0, 0),
                CreatedAt = new DateTime(2026, 9, 6, 14, 0, 0)
            },

            // === [E] PHÒNG KẾ TOÁN (ACC) - APPROVED (4 đơn khác) ===
            new()
            {
                UserId = userDict["emp2.acc@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 4, 21),
                EndDate = new DateTime(2026, 4, 22),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép cá nhân sau mùa quyết toán thuế quý 1",
                Status = "Approved",
                ReviewedById = accMgrUser.Id,
                ApprovedBy = accMgrUser.Id,
                ReviewNote = "Hoàn thành tốt quyết toán quý 1, duyệt nghỉ bù.",
                ReviewedAt = new DateTime(2026, 4, 19, 15, 0, 0),
                ApprovedAt = new DateTime(2026, 4, 19, 15, 0, 0),
                CreatedAt = new DateTime(2026, 4, 17, 11, 0, 0)
            },
            new()
            {
                UserId = userDict["emp3.acc@company.com"].Id,
                LeaveTypeId = sickType.Id,
                StartDate = new DateTime(2026, 6, 24),
                EndDate = new DateTime(2026, 6, 25),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Đi khám bệnh theo lịch hẹn chuyên khoa",
                Status = "Approved",
                ReviewedById = accMgrUser.Id,
                ApprovedBy = accMgrUser.Id,
                ReviewNote = "Đã có phiếu hẹn khám, duyệt nghỉ ốm.",
                ReviewedAt = new DateTime(2026, 6, 22, 14, 0, 0),
                ApprovedAt = new DateTime(2026, 6, 22, 14, 0, 0),
                CreatedAt = new DateTime(2026, 6, 21, 9, 0, 0)
            },
            new()
            {
                UserId = userDict["cashier.acc@company.com"].Id,
                LeaveTypeId = personalType.Id,
                StartDate = new DateTime(2026, 8, 26),
                EndDate = new DateTime(2026, 8, 27),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ đưa con đi nhập học đầu năm học mới",
                Status = "Approved",
                ReviewedById = accMgrUser.Id,
                ApprovedBy = accMgrUser.Id,
                ReviewNote = "Đồng ý cho nghỉ việc riêng.",
                ReviewedAt = new DateTime(2026, 8, 24, 10, 0, 0),
                ApprovedAt = new DateTime(2026, 8, 24, 10, 0, 0),
                CreatedAt = new DateTime(2026, 8, 22, 16, 0, 0)
            },
            new()
            {
                UserId = userDict["manager.acc@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 10, 15),
                EndDate = new DateTime(2026, 10, 16),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép thường niên",
                Status = "Approved",
                ReviewedById = dirUser.Id,
                ApprovedBy = dirUser.Id,
                ReviewNote = "Duyệt nghỉ phép năm cho Kế toán trưởng.",
                ReviewedAt = new DateTime(2026, 10, 13, 11, 0, 0),
                ApprovedAt = new DateTime(2026, 10, 13, 11, 0, 0),
                CreatedAt = new DateTime(2026, 10, 11, 14, 0, 0)
            },

            // === [F] ĐƠN CHỜ DUYỆT (PENDING - 6 đơn) TRẢI ĐỀU 4 PHÒNG BAN ===
            new()
            {
                UserId = userDict["secretary.bod@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 12, 3),
                EndDate = new DateTime(2026, 12, 4),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Đăng ký nghỉ phép cuối năm để xử lý việc riêng",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-10)
            },
            new()
            {
                UserId = userDict["assistant.bod@company.com"].Id,
                LeaveTypeId = personalType.Id,
                StartDate = new DateTime(2026, 12, 10),
                EndDate = new DateTime(2026, 12, 11),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ hỗ trợ việc sửa nhà ở quê",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-52) // > 48h để BackgroundService kiểm tra
            },
            new()
            {
                UserId = userDict["recruiter.hr@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 12, 7),
                EndDate = new DateTime(2026, 12, 8),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép cá nhân",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-8)
            },
            new()
            {
                UserId = userDict["emp2.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 12, 14),
                EndDate = new DateTime(2026, 12, 15),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ tham dự kỳ thi lấy chứng chỉ quốc tế AWS Solutions Architect",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-60) // > 48h để BackgroundService kiểm tra
            },
            new()
            {
                UserId = userDict["emp3.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 12, 17),
                EndDate = new DateTime(2026, 12, 18),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép đi du lịch cuối năm cùng bạn bè",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-15)
            },
            new()
            {
                UserId = userDict["emp2.acc@company.com"].Id,
                LeaveTypeId = sickType.Id,
                StartDate = new DateTime(2026, 12, 21),
                EndDate = new DateTime(2026, 12, 22),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ điều trị vật lý trị liệu cột sống",
                Status = "Pending",
                CreatedAt = DateTime.Now.AddHours(-18)
            },

            // === [G] ĐƠN TỪ CHỐI (REJECTED - 3 đơn) ===
            new()
            {
                UserId = userDict["emp3.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 2, 11),
                EndDate = new DateTime(2026, 2, 12),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép việc riêng cá nhân",
                Status = "Rejected",
                ReviewedById = itMgrUser.Id,
                ApprovedBy = itMgrUser.Id,
                ReviewNote = "Thời điểm này dự án đang trong đợt release cao điểm trước Tết, không thể sắp xếp người thay thế.",
                ReviewedAt = new DateTime(2026, 2, 8, 16, 0, 0),
                CreatedAt = new DateTime(2026, 2, 7, 10, 0, 0)
            },
            new()
            {
                UserId = userDict["cb.hr@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 6, 25),
                EndDate = new DateTime(2026, 6, 26),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép cá nhân",
                Status = "Rejected",
                ReviewedById = adminUser.Id,
                ApprovedBy = adminUser.Id,
                ReviewNote = "Thời điểm chốt công tính lương 6 tháng đầu năm toàn công ty, bắt buộc nhân sự C&B phải có mặt.",
                ReviewedAt = new DateTime(2026, 6, 23, 14, 0, 0),
                CreatedAt = new DateTime(2026, 6, 22, 9, 30, 0)
            },
            new()
            {
                UserId = userDict["emp3.acc@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 9, 17),
                EndDate = new DateTime(2026, 9, 18),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ việc riêng",
                Status = "Rejected",
                ReviewedById = accMgrUser.Id,
                ApprovedBy = accMgrUser.Id,
                ReviewNote = "Trùng đợt kiểm toán nội bộ cuối quý 3, phòng Kế toán không duyệt vắng mặt thời gian này.",
                ReviewedAt = new DateTime(2026, 9, 15, 11, 0, 0),
                CreatedAt = new DateTime(2026, 9, 14, 8, 0, 0)
            },

            // === [H] ĐƠN ĐÃ HỦY (CANCELLED - 3 đơn) ===
            new()
            {
                UserId = userDict["qa.it@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 3, 25),
                EndDate = new DateTime(2026, 3, 26),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Đăng ký nghỉ phép đi du lịch",
                Status = "Cancelled",
                ReviewNote = "Nhân viên tự hủy đơn do kế hoạch cá nhân bị hoãn.",
                ReviewedAt = new DateTime(2026, 3, 22, 10, 0, 0),
                CreatedAt = new DateTime(2026, 3, 20, 14, 0, 0)
            },
            new()
            {
                UserId = userDict["trainer.hr@company.com"].Id,
                LeaveTypeId = personalType.Id,
                StartDate = new DateTime(2026, 5, 27),
                EndDate = new DateTime(2026, 5, 28),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ việc riêng gia đình",
                Status = "Cancelled",
                ReviewNote = "Nhân viên tự hủy đơn do việc gia đình đã giải quyết xong.",
                ReviewedAt = new DateTime(2026, 5, 25, 15, 0, 0),
                CreatedAt = new DateTime(2026, 5, 24, 11, 0, 0)
            },
            new()
            {
                UserId = userDict["cashier.acc@company.com"].Id,
                LeaveTypeId = annualType.Id,
                StartDate = new DateTime(2026, 10, 22),
                EndDate = new DateTime(2026, 10, 23),
                Session = "FullDay",
                TotalDays = 2m,
                NumberOfDays = 2,
                Reason = "Nghỉ phép thường niên",
                Status = "Cancelled",
                ReviewNote = "Nhân viên tự hủy đơn.",
                ReviewedAt = new DateTime(2026, 10, 20, 9, 0, 0),
                CreatedAt = new DateTime(2026, 10, 19, 16, 0, 0)
            }
        };

        foreach (var req in sampleRequests)
        {
            var exists = context.LeaveRequests.Any(r =>
                r.UserId == req.UserId &&
                r.LeaveTypeId == req.LeaveTypeId &&
                r.StartDate.Date == req.StartDate.Date &&
                r.EndDate.Date == req.EndDate.Date);

            if (!exists)
            {
                context.LeaveRequests.Add(req);
            }
        }
        context.SaveChanges();

        // ─────────────────────────────────────────────────────────────
        // 7. Đồng bộ tự động LeaveBalances từ LeaveRequests
        // ─────────────────────────────────────────────────────────────
        SyncLeaveBalances(context, currentYear);
    }

    /// <summary>
    /// Đồng bộ hóa chính xác số dư phép (LeaveBalances) của từng nhân sự từ dữ liệu thực tế trong LeaveRequests.
    /// UsedDays = Tổng TotalDays của các đơn APPROVED trong năm.
    /// PendingDays = Tổng TotalDays của các đơn PENDING trong năm.
    /// </summary>
    public static void SyncLeaveBalances(AppDbContext context, int year)
    {
        var activeUsers = context.Users.Where(u => u.IsActive).ToList();
        var trackedLeaveTypes = context.LeaveTypes
            .Where(lt => lt.IsActive && lt.DefaultDaysPerYear > 0)
            .ToList();

        var allYearRequests = context.LeaveRequests
            .Where(r => r.StartDate.Year == year || r.EndDate.Year == year)
            .ToList();

        foreach (var user in activeUsers)
        {
            foreach (var lt in trackedLeaveTypes)
            {
                var bal = context.LeaveBalances.FirstOrDefault(b =>
                    b.UserId == user.Id &&
                    b.LeaveTypeId == lt.Id &&
                    b.Year == year);

                if (bal == null)
                {
                    bal = new LeaveBalance
                    {
                        UserId = user.Id,
                        LeaveTypeId = lt.Id,
                        Year = year,
                        TotalDays = lt.DefaultDaysPerYear,
                        CarryOverDays = 0,
                        UsedDays = 0,
                        PendingDays = 0,
                        UpdatedAt = DateTime.Now
                    };
                    context.LeaveBalances.Add(bal);
                }
                else
                {
                    bal.TotalDays = lt.DefaultDaysPerYear;
                }

                // Tính toán chính xác từ LeaveRequests
                var approvedDays = allYearRequests
                    .Where(r => r.UserId == user.Id &&
                                r.LeaveTypeId == lt.Id &&
                                r.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                    .Sum(r => r.TotalDays);

                var pendingDays = allYearRequests
                    .Where(r => r.UserId == user.Id &&
                                r.LeaveTypeId == lt.Id &&
                                r.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                    .Sum(r => r.TotalDays);

                bal.UsedDays = approvedDays;
                bal.PendingDays = pendingDays;
                bal.UpdatedAt = DateTime.Now;
            }
        }

        context.SaveChanges();
    }
}
