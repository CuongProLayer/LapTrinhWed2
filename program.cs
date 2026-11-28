using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using ApiDemo;
using ApiDemo.Data;
using ApiDemo.Middleware;
using ApiDemo.Models;
using ApiDemo.Repositories;
using ApiDemo.Services;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ========================================
    // SERILOG CONFIGURATION
    // ========================================
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();
    });

    // ========================================
    // KESTREL & FORM LIMITS (100MB)
    // ========================================
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxRequestBodySize = 100 * 1024 * 1024; // 100MB
    });

    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 100 * 1024 * 1024; // 100MB
    });

    // ========================================
    // CORS
    // ========================================
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins("http://localhost:5173")
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });
    });

    // ========================================
    // DATABASE - SQL SERVER
    // ========================================
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(connectionString));

    // ========================================
    // JWT CONFIGURATION (Hỗ trợ cả JwtSettings và Jwt)
    // ========================================
    var jwtSettings = builder.Configuration.GetSection("JwtSettings");
    var jwtKey = jwtSettings["SecretKey"]
        ?? builder.Configuration["Jwt:Key"]
        ?? "APIdemo-Super-Secret-Key-For-Development-Only-123!";

    var jwtIssuer = jwtSettings["Issuer"]
        ?? builder.Configuration["Jwt:Issuer"]
        ?? "APIdemo";

    var jwtAudience = jwtSettings["Audience"]
        ?? builder.Configuration["Jwt:Audience"]
        ?? "APIdemoClient";

    // ========================================
    // RATE LIMITING
    // ========================================
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, token) =>
        {
            context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
            string msg = "Bạn đã gửi quá nhiều yêu cầu trong thời gian ngắn. Vui lòng thử lại sau ít phút.";
            if (context.HttpContext.Request.Path.StartsWithSegments("/api/assistant/chat", StringComparison.OrdinalIgnoreCase))
            {
                msg = "Bạn đang nhắn quá nhanh (tối đa 20 tin/phút). Vui lòng thử lại sau giây lát.";
            }

            var response = new ApiErrorResponse
            {
                Success = false,
                StatusCode = StatusCodes.Status429TooManyRequests,
                Message = msg,
                Errors = new List<string> { msg },
                TraceId = context.HttpContext.TraceIdentifier,
                Timestamp = DateTime.UtcNow
            };
            await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken: token);
        };

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("LoginLimit", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

        options.AddPolicy("ChatLimit", httpContext =>
        {
            var userId = httpContext.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? httpContext.User?.FindFirst("id")?.Value
                         ?? httpContext.User?.FindFirst("sub")?.Value
                         ?? httpContext.Connection.RemoteIpAddress?.ToString()
                         ?? "anonymous_chat_user";

            return RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: $"chat_{userId}",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
        });

        options.AddPolicy("ApiGeneralLimit", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
    });

    // ========================================
    // CONTROLLERS
    // ========================================
    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(x => x.Value is not null &&
                                x.Value.Errors.Count > 0)
                    .SelectMany(x => x.Value!.Errors)
                    .Select(error => error.ErrorMessage)
                    .Where(error => !string.IsNullOrWhiteSpace(error))
                    .Distinct()
                    .ToList();

                var response = new ApiErrorResponse
                {
                    Success = false,
                    StatusCode = StatusCodes.Status400BadRequest,
                    Message = "Dữ liệu đầu vào không hợp lệ.",
                    Errors = errors,
                    TraceId = context.HttpContext.TraceIdentifier,
                    Timestamp = DateTime.UtcNow
                };

                return new BadRequestObjectResult(response);
            };
        });

    // ========================================
    // FLUENT VALIDATION
    // ========================================
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssemblyContaining<Program>();

    // ========================================
    // SERVICES & REPOSITORIES (DEPENDENCY INJECTION)
    // ========================================
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddSingleton<ApiDemo.Data.AppStore>();
    builder.Services.AddSingleton<JwtTokenService>();
    builder.Services.AddScoped<IAuditLogService, AuditLogService>();
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
    builder.Services.AddScoped<ILeaveBalanceRepository, LeaveBalanceRepository>();
    builder.Services.AddScoped<IHolidayRepository, HolidayRepository>();
    builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<ILeaveRequestService, LeaveRequestService>();
    builder.Services.AddScoped<IFileService, FileService>();
    builder.Services.AddScoped<INotificationService, NotificationService>();
    builder.Services.AddScoped<INotificationSender, NotificationService>();
    builder.Services.AddScoped<IReportService, ReportService>();
    builder.Services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
    builder.Services.AddScoped<IAssistantContextService, AssistantContextService>();
    builder.Services.AddScoped<ILocalAssistantFallbackService, LocalAssistantFallbackService>();
    builder.Services.AddScoped<IAssistantService, AssistantService>();
    builder.Services.AddHttpClient();
    builder.Services.AddHostedService<ApiDemo.BackgroundServices.LeaveReminderBackgroundService>();
    builder.Services.AddHostedService<ApiDemo.BackgroundServices.AnnualLeaveResetBackgroundService>();

    // ========================================
    // SIGNALR
    // ========================================
    builder.Services.AddSignalR();

    // ========================================
    // FILE SETTINGS (OPTIONS PATTERN) & SERVICES
    // ========================================
    builder.Services.Configure<FileSettings>(builder.Configuration.GetSection(FileSettings.SectionName));
    builder.Services.PostConfigure<FileSettings>(options =>
    {
        var rootMaxFileSizeMB = builder.Configuration.GetValue<double?>("MaxFileSizeMB");
        if (rootMaxFileSizeMB.HasValue && rootMaxFileSizeMB.Value > 0)
        {
            options.MaxFileSizeMB = rootMaxFileSizeMB.Value;
        }

        var rootMaxImageSize = builder.Configuration.GetValue<long?>("MaxImageSize");
        if (rootMaxImageSize.HasValue && rootMaxImageSize.Value > 0)
        {
            options.MaxImageSize = rootMaxImageSize.Value;
        }
    });
    builder.Services.AddSingleton<IFileUploadTracker, FileUploadTracker>();

    // ========================================
    // SWAGGER (Cấu hình XML comments và nút Authorize Bearer JWT)
    // ========================================
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "HRM Leave Management API v1",
            Version = "v1",
            Description = "Hệ thống Quản lý Nghỉ phép Nhân sự - API Documentation"
        });

        var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }

        // Định nghĩa khung nhập Token
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Nhập trực tiếp chuỗi Token thu được sau khi Login."
        });

        // Áp dụng khung nhập Token cho toàn bộ API (tương thích .NET 10 & Microsoft.OpenApi 2.x)
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
        });
    });

    // ========================================
    // JWT AUTHENTICATION
    // ========================================
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    (path.StartsWithSegments("/hubs/notifications") || path.StartsWithSegments("/hubs/notification")))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

    // ========================================
    // AUTHORIZATION
    // ========================================
    builder.Services.AddAuthorization();

    var app = builder.Build();

    // ========================================
    // DATABASE SEEDER
    // ========================================
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        DbSeeder.Initialize(dbContext);
    }

    // ========================================
    // MIDDLEWARE: đặt trước Swagger/HTTPS/auth để bắt được lỗi toàn bộ luồng
    // ========================================
    app.UseExceptionHandling();
    app.UseRequestLogging();

    // Configure the HTTP request pipeline.
    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseHttpsRedirection();

    app.UseStaticFiles();
    app.UseCors();
    app.UseRateLimiter();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHub<ApiDemo.Hubs.NotificationHub>("/hubs/notifications");
    app.MapHub<ApiDemo.Hubs.NotificationHub>("/hubs/notification");

    app.Run();
}
catch (HostAbortedException)
{
    throw;
}
catch (Exception ex)
{
    Log.Fatal(ex, "Ứng dụng dừng bất thường khi khởi động.");
}
finally
{
    Log.CloseAndFlush();
}
