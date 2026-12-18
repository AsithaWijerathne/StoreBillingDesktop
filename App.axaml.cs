using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Linq;
using StoreBilling.Application;
using StoreBilling.Application.Abstractions;
using StoreBilling.Infrastructure;
using StoreBilling.Infrastructure.Persistence;
using StoreBillingDesktop.Data;
using StoreBillingDesktop.Data.Repositories;
using StoreBillingDesktop.Features.Auth;
using StoreBillingDesktop.Features.Billing;
using StoreBillingDesktop.Features.Employees;
using StoreBillingDesktop.Features.Inventory;
using StoreBillingDesktop.Features.Reports;
using StoreBillingDesktop.Features.Settings;
using StoreBillingDesktop.Features.Shell;
using StoreBillingDesktop.Models;
using StoreBillingDesktop.Shared.Services;

namespace StoreBillingDesktop;

public partial class App : Application
{
    public IServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        var logger = Services.GetRequiredService<ILogger<App>>();
        RegisterGlobalExceptionHandlers(logger);

        InitializeDatabase(Services, logger);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Keep existing local store_billing.db if present so Phase 1 does not disrupt current data.
        var localDbPath = Path.Combine(AppContext.BaseDirectory, "store_billing.db");
        var legacyWorkingDirDb = Path.Combine(Directory.GetCurrentDirectory(), "store_billing.db");
        var resolvedDbOverride = File.Exists(legacyWorkingDirDb)
            ? legacyWorkingDirDb
            : (File.Exists(localDbPath) ? localDbPath : null);

        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(resolvedDbOverride);

        var connectionString = File.Exists(legacyWorkingDirDb)
            ? $"Data Source={legacyWorkingDirDb}"
            : "Data Source=store_billing.db";

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddSingleton<EfUnitOfWork>();
        services.AddSingleton<IUnitOfWork>(sp => sp.GetRequiredService<EfUnitOfWork>());
        services.AddTransient<IProductRepository, ProductRepository>();
        services.AddTransient<IOrderRepository, OrderRepository>();
        services.AddTransient<ICustomerRepository, CustomerRepository>();
        services.AddTransient<IEmployeeRepository, EmployeeRepository>();
        services.AddTransient<IPinAuthService, DatabasePinAuthService>();

        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();

        // Feature-Sliced ViewModels
        services.AddTransient<LoginViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<InventoryViewModel>();
        services.AddTransient<EmployeesViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddSingleton<BillingViewModel>();
        services.AddSingleton<MainShellViewModel>();

        services.AddTransient<MainWindow>();
        services.AddTransient<MainWindow>();
    }

    private static void InitializeDatabase(IServiceProvider services, ILogger logger)
    {
        try
        {
            var factory = services.GetRequiredService<IDbContextFactory<AppDbContext>>();
            using var db = factory.CreateDbContext();
            db.Database.Migrate();
            SqlitePragmaHelper.ApplyPragmas(db);
            SeedDefaultSuperAdmin(db, logger);
            logger.LogInformation("Database initialized and SQLite WAL pragmas applied.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database initialization failed.");
            throw;
        }
    }

    private static void SeedDefaultSuperAdmin(AppDbContext db, ILogger logger)
    {
        if (db.Employees.Any()) return;

        db.Employees.Add(new Employee
        {
            FullName = "Super Admin",
            EmployeeCode = "12345678",
            IsSuperAdmin = true,
            CanManageInventory = true,
            CanConfigureDiscounts = true,
            CanManageEmployees = true,
            IsActive = true,
            CreatedAt = DateTime.Now
        });
        db.SaveChanges();
        logger.LogInformation("Seeded default Super Admin account (ID: 12345678).");
    }

    private static void RegisterGlobalExceptionHandlers(ILogger logger)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                logger.LogCritical(ex, "Unhandled AppDomain exception (IsTerminating={IsTerminating}).", args.IsTerminating);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            logger.LogError(args.Exception, "Unobserved task exception.");
        };
    }
}
