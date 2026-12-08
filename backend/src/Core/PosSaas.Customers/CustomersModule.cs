// Module entry point: customers (spec 5.4) with search, addresses, tags, tax numbers and the credit (khata) port.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Customers.Application;
using PosSaas.Customers.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Customers;

public sealed class CustomersModule : IModule
{
    public const string ModuleKey = "customers";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(CustomersModule).Assembly);
        services.AddPermissions(CustomersPermissions.Definitions);
        services.AddScoped<CustomerService>();
        services.AddScoped<ICustomerLedger, CustomerLedger>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCustomersEndpoints();
}
