using System.Windows;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.ViewModels.Availability;
using Hotel.Admin.ViewModels.Alerts;
using Hotel.Admin.ViewModels.Auth;
using Hotel.Admin.ViewModels.Customers;
using Hotel.Admin.ViewModels.Dashboard;
using Hotel.Admin.ViewModels.ImportExport;
using Hotel.Admin.ViewModels.Payments;
using Hotel.Admin.ViewModels.Reservations;
using Hotel.Admin.ViewModels.RoomTypes;
using Hotel.Admin.ViewModels.Rooms;
using Hotel.Admin.ViewModels.Users;
using Hotel.Admin.Views.Auth;
using Hotel.Core.Abstractions;
using Hotel.Core.Models.Settings;
using Hotel.Data;
using Hotel.Services.DependencyInjection;
using Hotel.Services.ImportExport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Hotel.Admin;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File("logs/hotelflow-admin-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        Microsoft.Extensions.Hosting.IHost host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, configuration) =>
            {
                configuration.SetBasePath(AppContext.BaseDirectory);
                configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                string connection = context.Configuration.GetConnectionString("Default")
                    ?? "Server=localhost;Port=3306;Database=hotelflow;User=root;Password=CHANGE_ME;";
                services.AddDbContext<AppDbContext>(options =>
                    options.UseMySql(connection, new MySqlServerVersion(new Version(8, 0, 0))),
                    ServiceLifetime.Transient,
                    ServiceLifetime.Transient);
                services.AddIdentityCore<IdentityUser>().AddEntityFrameworkStores<AppDbContext>();
                services.Configure<HotelOptions>(context.Configuration.GetSection("Hotel"));
                services.Configure<SeedOptions>(context.Configuration.GetSection("Seed"));
                services.AddHotelServices();
                services.AddScoped<IImportExportService, ImportExportService>();
                services.AddScoped<DatabaseInitializer>();
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<ICurrentUserService, CurrentUserService>();
                services.AddSingleton<MainViewModel>();
                services.AddTransient<LoginViewModel>();
                services.AddTransient<LoginWindow>();
                services.AddTransient<MainWindow>();
                services.AddTransient<UsersViewModel>();
                services.AddTransient<UserEditViewModel>();
                services.AddTransient<ImportExportViewModel>();
                services.AddTransient<CustomersViewModel>();
                services.AddTransient<CustomerEditViewModel>();
                services.AddTransient<CustomerDetailsViewModel>();
                services.AddTransient<RoomTypesViewModel>();
                services.AddTransient<RoomTypeEditViewModel>();
                services.AddTransient<RoomTypeImagesViewModel>();
                services.AddTransient<RoomsViewModel>();
                services.AddTransient<RoomEditViewModel>();
                services.AddTransient<AvailabilityViewModel>();
                services.AddTransient<ReservationsViewModel>();
                services.AddTransient<ReservationEditViewModel>();
                services.AddTransient<ReservationDetailsViewModel>();
                services.AddTransient<PaymentsViewModel>();
                services.AddTransient<PaymentEditViewModel>();
                services.AddTransient<AlertsViewModel>();
                services.AddTransient<DashboardViewModel>();
            })
            .Build();

        Services = host.Services;

        using (IServiceScope scope = Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        }

        LoginWindow login = Services.GetRequiredService<LoginWindow>();
        if (login.ShowDialog() == true)
        {
            Services.GetRequiredService<MainWindow>().Show();
        }
        else
        {
            Shutdown();
        }
    }
}
