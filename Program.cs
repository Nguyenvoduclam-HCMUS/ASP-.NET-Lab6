using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Data;
using SportEquipment.Mvc.Options;
using SportEquipment.Mvc.Repositories;
using SportEquipment.Mvc.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình Serilog tự động ghi ra file txt mỗi ngày
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/SportHub-Log-.txt", rollingInterval: RollingInterval.Day));

// Đăng ký ProblemDetails cho API
builder.Services.AddProblemDetails(options => {
    options.CustomizeProblemDetails = context => {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;
    };
});

// Đăng ký Health Check (Kiểm tra app và database)[cite: 1]
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Application is running."), tags: new[] { "live" })
    .AddDbContextCheck<SportEquipment.Mvc.Data.AppDbContext>("database", tags: new[] { "ready" });

// Add services to the container.
builder.Services.AddControllersWithViews();

// Đăng ký cấu hình Options Pattern
builder.Services.Configure<SportHubSettings>(builder.Configuration.GetSection("SportHubSettings"));

// Đăng ký DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"))); // Đổi chữ UseSqlServer thành UseSqlite

// ĐĂNG KÝ IDENTITY[cite: 1]
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Cấu hình độ khó mật khẩu
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Thêm HttpContextAccessor để lát nữa AuditLogService có thể lấy được IP và tên User[cite: 1]
builder.Services.AddHttpContextAccessor();

// CẤU HÌNH PHÂN QUYỀN (POLICY) - Đã gộp và lược bỏ phần trùng lặp[cite: 1]
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanViewEquipment", policy => policy.RequireRole("Admin", "Staff"));
    options.AddPolicy("CanManageEquipment", policy => policy.RequireRole("Admin"));
    options.AddPolicy("CanAdjustStock", policy => policy.RequireRole("Admin", "Staff"));
    options.AddPolicy("CanViewAuditLog", policy => policy.RequireRole("Admin"));
    options.AddPolicy("CanUploadEquipmentImage", policy => policy.RequireRole("Admin"));
});

// CẤU HÌNH COOKIE (Đường dẫn khi bị từ chối truy cập)[cite: 1]
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});

// Đăng ký Repository và Service dưới dạng Scoped (chỉ giữ lại 1 khối)[cite: 1]
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<IEquipmentService, EquipmentService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>(); 
builder.Services.AddScoped<IFileUploadService, FileUploadService>();


var app = builder.Build();

// DÒNG NÀY ĐỂ KÍCH HOẠT VIỆC TẠO TÀI KHOẢN TỰ ĐỘNG KHI CHẠY APP
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await SportEquipment.Mvc.Data.DataSeeder.SeedRolesAndUsersAsync(services);
    }
    catch (Exception ex)
    {
        Console.WriteLine("Lỗi khi tạo dữ liệu mẫu: " + ex.Message);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Đảm bảo Authentication phải nằm trước Authorization[cite: 1]
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Kích hoạt đường dẫn /health/live và /health/ready
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions {
    Predicate = check => check.Tags.Contains("live")
});
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions {
    Predicate = check => check.Tags.Contains("ready")
});

// Tạo API test lỗi ProblemDetails[cite: 1]
app.MapGet("/api/equipments/{id:int}", async (int id, SportEquipment.Mvc.Data.AppDbContext db, HttpContext http) => {
    var equipment = await db.Equipments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    if (equipment == null) {
        return Results.Problem(
            type: "https://example.com/problems/equipment-not-found",
            title: "Equipment not found",
            detail: $"Dụng cụ với ID {id} không tồn tại.",
            statusCode: StatusCodes.Status404NotFound,
            instance: http.Request.Path);
    }
    return Results.Ok(equipment);
});

// ĐOẠN CODE BẮT ĐƯỜNG DẪN API TRỰC TIẾP
app.MapGet("/api/equipments/{id}", async (int id, HttpContext context, SportEquipment.Mvc.Services.IEquipmentService equipmentService) =>
{
    var equipment = await equipmentService.GetByIdAsync(id);
    
    // Nếu không tìm thấy -> Trả về ProblemDetails JSON
    if (equipment == null)
    {
        var problemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Title = "Not Found",
            Status = StatusCodes.Status404NotFound,
            Detail = $"Không tìm thấy dụng cụ thể thao nào sở hữu mã ID = {id}.",
            Instance = context.Request.Path
        };
        problemDetails.Extensions["traceId"] = System.Diagnostics.Activity.Current?.Id ?? context.TraceIdentifier;
        problemDetails.Extensions["errorCode"] = "ERR_EQUIPMENT_NOT_FOUND";

        return Results.NotFound(problemDetails);
    }

    // Nếu tìm thấy -> Trả về dữ liệu JSON
    return Results.Ok(new
    {
        id = equipment.Id,
        code = equipment.Code,
        name = equipment.Name,
        brand = equipment.Brand,
        price = equipment.Price,
        quantity = equipment.Quantity
    });
});

app.Run();