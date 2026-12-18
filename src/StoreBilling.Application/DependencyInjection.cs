using Microsoft.Extensions.DependencyInjection;
using StoreBilling.Application.UseCases.Auth;
using StoreBilling.Application.UseCases.Billing;
using StoreBilling.Application.UseCases.Customers;
using StoreBilling.Application.UseCases.Employees;
using StoreBilling.Application.UseCases.Inventory;

namespace StoreBilling.Application;

/// <summary>
/// Registers Application-layer services and use-case handlers.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddTransient<AuthenticatePinUseCase>();
        services.AddTransient<CheckoutOrderUseCase>();
        services.AddTransient<SaveProductBatchUseCase>();
        services.AddTransient<FindOrCreateCustomerUseCase>();
        services.AddTransient<CreateEmployeeUseCase>();
        services.AddTransient<UpdateEmployeePermissionsUseCase>();

        return services;
    }
}
