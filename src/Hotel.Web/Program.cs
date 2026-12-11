using Hotel.Core.Abstractions;
using Hotel.Core.Models.Email;
using Hotel.Core.Models.Settings;
using Hotel.Data;
using Hotel.Services.Accounts;
using Hotel.Services.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.File("logs/hotelflow-web-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
    builder.Host.UseSerilog();

    string connection = builder.Configuration.GetConnectionString("Default")
        ?? "Server=localhost;Port=3306;Database=hotelflow;User=root;Password=CHANGE_ME;";
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 0))));
    builder.Services.AddIdentity<IdentityUser, IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();
    builder.Services.Configure<HotelOptions>(builder.Configuration.GetSection("Hotel"));
    builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));
    builder.Services.AddHotelServices();
    builder.Services.AddScoped<ICustomerAccountService, CustomerAccountService>();
    builder.Services.AddScoped<DatabaseInitializer>();
    builder.Services.AddControllersWithViews();

    WebApplication app = builder.Build();

    using (IServiceScope scope = app.Services.CreateScope())
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
    }

    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
