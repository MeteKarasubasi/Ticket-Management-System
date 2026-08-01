using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using TicketManagement.Data.Context;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

// Serilog early initialization
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

Log.Information("🚀 Starting TicketManagementSystem");

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog konfigürasyonu
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "TicketManagementSystem"));

// Konfigürasyon
var configuration = builder.Configuration;

// Connection String
var connectionString = configuration.GetConnectionString("DefaultConnection") 
                      ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Entity Framework ve Identity Konfigürasyonu
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.MigrationsAssembly("TicketManagement.Data");
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    })
    .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
    .EnableDetailedErrors(builder.Environment.IsDevelopment()));

// ASP.NET Identity Konfigürasyonu
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    // Şifre gereksinimleri - BASİT
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
    options.Password.RequiredUniqueChars = 1;

    // Kullanıcı gereksinimleri
    options.User.RequireUniqueEmail = false;
    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedEmail = false;

    // Hesap kilitleme - ÇOK GEVŞETİLDİ
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromSeconds(30);
    options.Lockout.MaxFailedAccessAttempts = 20;
    options.Lockout.AllowedForNewUsers = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Repository ve UnitOfWork Pattern DI
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Business Services DI
builder.Services.AddScoped<TicketManagement.Business.Services.IAuditService, TicketManagement.Business.Services.AuditService>();
builder.Services.AddScoped<TicketManagement.Business.Services.IRequestNoteService, TicketManagement.Business.Services.RequestNoteService>();
builder.Services.AddScoped<TicketManagement.Business.Services.IDashboardService, TicketManagement.Business.Services.DashboardService>();
builder.Services.AddScoped<TicketManagement.Business.Services.INotificationService, TicketManagement.Business.Services.NotificationService>();

// MVC ve API Servisleri
builder.Services.AddControllersWithViews(options =>
{
    // Global exception filter eklenebilir
})
.AddJsonOptions(options =>
{
    // JSON serialization ayarları
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
    options.JsonSerializerOptions.WriteIndented = true;
});

// SignalR Servisleri
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true; // Development için
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

// Session Desteği (gerekirse)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Memory Cache
builder.Services.AddMemoryCache();

// HTTP Context Accessor (SignalR vs. için gerekli)
builder.Services.AddHttpContextAccessor();

// Logging artık Serilog ile yapılıyor

// CORS (gerekirse API için)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader();
        });
});

var app = builder.Build();

// Database Migration ve basit kullanıcı oluşturma
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<User>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = services.GetRequiredService<ILogger<Program>>();
        
        // Veritabanını oluştur
        await context.Database.MigrateAsync();
        logger.LogInformation("Veritabanı migration tamamlandı.");
        
        // Basit kullanıcıları oluştur
        await CreateSimpleUsersAsync(userManager, roleManager, (Microsoft.Extensions.Logging.ILogger)logger);
        
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Veritabanı migration veya seed sırasında hata oluştu.");
    }
}

// HTTP request pipeline konfigürasyonu

// Serilog Request Logging - en başta olmalı
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "🌐 {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (httpContext, elapsed, ex) => ex != null
        ? Serilog.Events.LogEventLevel.Error 
        : httpContext.Response.StatusCode > 499 
            ? Serilog.Events.LogEventLevel.Error
            : httpContext.Response.StatusCode > 399 
                ? Serilog.Events.LogEventLevel.Warning
                : Serilog.Events.LogEventLevel.Information;
    
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].FirstOrDefault());
        if (httpContext.User.Identity?.IsAuthenticated == true)
        {
            diagnosticContext.Set("UserName", httpContext.User.Identity.Name);
        }
    };
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// CORS (gerekirse)
if (app.Environment.IsDevelopment())
{
    app.UseCors("AllowAll");
}

// Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.MapControllerRoute(
    name: "authenticated",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

// SignalR Hub Mapping
app.MapHub<TicketManagement.UI.Hubs.NotificationHub>("/notificationHub");

    Log.Information("🌟 Application configured successfully");
    
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "💥 Application terminated unexpectedly");
    throw;
}
finally
{
    Log.Information("🏁 Application stopping...");
    Log.CloseAndFlush();
}

// BASİT KULLANİCİ OLUŞTURMA METODU
async Task CreateSimpleUsersAsync(UserManager<User> userManager, RoleManager<IdentityRole> roleManager, Microsoft.Extensions.Logging.ILogger logger)
{
    logger.LogInformation("Basit kullanıcı oluşturma işlemi başlıyor...");
    
    // Rolleri oluştur
    await CreateDefaultRoles(roleManager);
    
    // Admin kullanıcısı var mı kontrol et
    var adminUser = await userManager.FindByNameAsync("admin");
    if (adminUser == null)
    {
        adminUser = new User
        {
            UserName = "admin",
            Email = "admin@test.com",
            FullName = "Admin Kullanıcı",
            UserRole = "Admin",
            IsActive = true,
            CreatedAt = DateTime.Now,
            EmailConfirmed = true
        };
        
        // BASİT ŞİFRE: 123456
        var result = await userManager.CreateAsync(adminUser, "123456");
        
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
            logger.LogInformation("Admin kullanıcısı başarıyla oluşturuldu: admin/123456");
        }
        else
        {
            logger.LogError("Admin kullanıcısı oluşturulamadı: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
    else
    {
        logger.LogInformation("Admin kullanıcısı zaten var.");
    }
    
    // Yetkili kullanıcısı var mı kontrol et
    var yetkiliUser = await userManager.FindByNameAsync("yetkili");
    if (yetkiliUser == null)
    {
        yetkiliUser = new User
        {
            UserName = "yetkili",
            Email = "yetkili@test.com",
            FullName = "Yetkili Kullanıcı",
            UserRole = "Yetkili",
            IsActive = true,
            CreatedAt = DateTime.Now,
            EmailConfirmed = true
        };
        
        // BASİT ŞİFRE: 123456
        var result = await userManager.CreateAsync(yetkiliUser, "123456");
        
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(yetkiliUser, "Yetkili");
            logger.LogInformation("Yetkili kullanıcısı başarıyla oluşturuldu: yetkili/123456");
        }
        else
        {
            logger.LogError("Yetkili kullanıcısı oluşturulamadı: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
    else
    {
        logger.LogInformation("Yetkili kullanıcısı zaten var.");
    }
    
    logger.LogInformation("Kullanıcı oluşturma işlemi tamamlandı!");
}

// Varsayılan rolleri oluştur
async Task CreateDefaultRoles(RoleManager<IdentityRole> roleManager)
{
    string[] roleNames = { "Admin", "Yetkili", "Standard" };
    
    foreach (var roleName in roleNames)
    {
        var roleExist = await roleManager.RoleExistsAsync(roleName);
        if (!roleExist)
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }
}

// Eski admin oluşturma metodu (kullanılmıyor)
async Task CreateDefaultAdmin(UserManager<User> userManager, IConfiguration config)
{
    var adminEmail = config["ApplicationSettings:DefaultAdminEmail"] ?? "admin@ticketmanagement.com";
    var adminPassword = config["ApplicationSettings:DefaultAdminPassword"] ?? "Admin123!";
    
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var adminUser = new User
        {
            UserName = "admin",
            Email = adminEmail,
            FullName = "Sistem Yöneticisi",
            UserRole = "Admin",
            IsActive = true,
            CreatedAt = DateTime.Now,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);
        
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }
    }
}
