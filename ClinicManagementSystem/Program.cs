using ClinicManagementSystem.Extensions;
using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Identity;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

// DbContext — регистрируем и как обычный контекст, и как фабрику (нужна AuditService)
builder.Services.AddDbContext<ClinicContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Clinic")));

builder.Services.AddDbContextFactory<ClinicContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Clinic")),
    ServiceLifetime.Scoped);

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength       = 8;
        options.Password.RequireDigit         = true;
        options.Password.RequireUppercase     = true;
        options.Password.RequireLowercase     = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail       = true;
    })
    .AddEntityFrameworkStores<ClinicContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath       = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Наши сервисы
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IClinicDbRoutinesService, ClinicDbRoutinesService>();
builder.Services.AddScoped<BackupService>();
builder.Services.AddHostedService<ScheduledBackupService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

await app.Services.SeedIdentityAsync(app.Configuration);

//Add migrations before start app
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicContext>();
    db.Database.Migrate();
}

app.Run();
