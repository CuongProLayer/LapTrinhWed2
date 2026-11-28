using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ──────────────────────────────────────────────
        // User
        // ──────────────────────────────────────────────
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.HasIndex(u => u.Email)
                  .IsUnique();

            entity.Property(u => u.FullName)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(u => u.Email)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(u => u.Password)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(u => u.Role)
                  .HasMaxLength(20)
                  .IsRequired();

            entity.Property(u => u.Department)
                  .HasMaxLength(50);

            entity.Property(u => u.IsActive)
                  .HasDefaultValue(true);

            // Quan hệ User → Department FK (tuỳ chọn, nhiều nhân viên thuộc một phòng ban)
            entity.HasOne(u => u.DepartmentNav)
                  .WithMany(d => d.Users)
                  .HasForeignKey(u => u.DepartmentId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ──────────────────────────────────────────────
        // Department
        // ──────────────────────────────────────────────
        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.HasIndex(d => d.Code)
                  .IsUnique()
                  .HasFilter("[Code] <> ''");

            entity.Property(d => d.Name)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(d => d.Code)
                  .HasMaxLength(20);

            entity.Property(d => d.Description)
                  .HasMaxLength(500);

            // Trưởng phòng (self-referencing qua User)
            entity.HasOne(d => d.Manager)
                  .WithMany()
                  .HasForeignKey(d => d.ManagerId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ──────────────────────────────────────────────
        // LeaveType
        // ──────────────────────────────────────────────
        modelBuilder.Entity<LeaveType>(entity =>
        {
            entity.HasKey(lt => lt.Id);

            entity.HasIndex(lt => lt.Name)
                  .IsUnique();

            entity.Property(lt => lt.Name)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(lt => lt.Description)
                  .HasMaxLength(500);
        });

        // ──────────────────────────────────────────────
        // LeaveRequest
        // ──────────────────────────────────────────────
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.Property(l => l.Reason)
                  .HasMaxLength(500);

            entity.Property(l => l.Status)
                  .HasMaxLength(20);

            entity.Property(l => l.TotalDays)
                  .HasColumnType("decimal(5,1)");

            entity.Property(l => l.Session)
                  .HasMaxLength(20);

            entity.Property(l => l.AttachmentUrl)
                  .HasMaxLength(500);

            entity.Property(l => l.ReviewNote)
                  .HasMaxLength(500);

            // LeaveRequest → User
            entity.HasOne(l => l.User)
                  .WithMany(u => u.LeaveRequests)
                  .HasForeignKey(l => l.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            // LeaveRequest → Reviewer (User)
            entity.HasOne(l => l.ReviewedBy)
                  .WithMany()
                  .HasForeignKey(l => l.ReviewedById)
                  .OnDelete(DeleteBehavior.Restrict);

            // LeaveRequest → LeaveType
            entity.HasOne(l => l.LeaveType)
                  .WithMany(lt => lt.LeaveRequests)
                  .HasForeignKey(l => l.LeaveTypeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ──────────────────────────────────────────────
        // LeaveBalance
        // ──────────────────────────────────────────────
        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.HasKey(lb => lb.Id);

            // Mỗi nhân viên chỉ có 1 dòng LeaveBalance cho mỗi loại nghỉ và mỗi năm
            entity.HasIndex(lb => new { lb.UserId, lb.LeaveTypeId, lb.Year })
                  .IsUnique();

            entity.Property(lb => lb.TotalDays)
                  .HasColumnType("decimal(5,1)");

            entity.Property(lb => lb.UsedDays)
                  .HasColumnType("decimal(5,1)");

            entity.Property(lb => lb.PendingDays)
                  .HasColumnType("decimal(5,1)");

            entity.Property(lb => lb.CarryOverDays)
                  .HasColumnType("decimal(5,1)");

            // LeaveBalance → User
            entity.HasOne(lb => lb.User)
                  .WithMany(u => u.LeaveBalances)
                  .HasForeignKey(lb => lb.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            // LeaveBalance → LeaveType
            entity.HasOne(lb => lb.LeaveType)
                  .WithMany(lt => lt.LeaveBalances)
                  .HasForeignKey(lb => lb.LeaveTypeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ──────────────────────────────────────────────
        // Notification
        // ──────────────────────────────────────────────
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.Property(n => n.Title)
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(n => n.Message)
                  .HasMaxLength(1000)
                  .IsRequired();

            entity.Property(n => n.Type)
                  .HasMaxLength(50);

            entity.Property(n => n.RedirectUrl)
                  .HasMaxLength(255);

            // Notification → User
            // Dùng ClientSetNull thay vì Cascade để tránh lỗi multiple cascade paths
            // (vì LeaveRequests cũng đã cascade từ Users)
            entity.HasOne(n => n.User)
                  .WithMany(u => u.Notifications)
                  .HasForeignKey(n => n.UserId)
                  .OnDelete(DeleteBehavior.ClientSetNull);

            // Notification → LeaveRequest (optional)
            entity.HasOne(n => n.LeaveRequest)
                  .WithMany()
                  .HasForeignKey(n => n.LeaveRequestId)
                  .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // ──────────────────────────────────────────────
        // Holiday
        // ──────────────────────────────────────────────
        modelBuilder.Entity<Holiday>(entity =>
        {
            entity.HasKey(h => h.Id);

            entity.Property(h => h.Name)
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(h => h.Type)
                  .HasMaxLength(50);

            entity.Property(h => h.Note)
                  .HasMaxLength(500);
        });

        // ──────────────────────────────────────────────
        // AuditLog
        // ──────────────────────────────────────────────
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.EntityName)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(a => a.Action)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(a => a.ActorName)
                  .HasMaxLength(100);

            entity.Property(a => a.ActorRole)
                  .HasMaxLength(50);

            entity.Property(a => a.Details)
                  .HasMaxLength(1000);

            entity.Property(a => a.OldValue)
                  .HasMaxLength(4000);

            entity.Property(a => a.NewValue)
                  .HasMaxLength(4000);

            entity.Property(a => a.Note)
                  .HasMaxLength(200);

            entity.Property(a => a.IpAddress)
                  .HasMaxLength(50);

            // AuditLog → User (người thực hiện)
            entity.HasOne(a => a.PerformedByUser)
                  .WithMany()
                  .HasForeignKey(a => a.PerformedByUserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ──────────────────────────────────────────────
        // RefreshToken
        // ──────────────────────────────────────────────
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.HasIndex(r => r.Token)
                  .IsUnique();

            entity.Property(r => r.Token)
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(r => r.ReplacedByToken)
                  .HasMaxLength(200);

            entity.HasOne(r => r.User)
                  .WithMany(u => u.RefreshTokens)
                  .HasForeignKey(r => r.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        base.OnModelCreating(modelBuilder);
    }
}