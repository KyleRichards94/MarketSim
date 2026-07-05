using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Infrastructure.Persistence;

namespace MarketSimApi.Infrastructure;

public static class DependencyInjection
{
    #region - - - Methods - - -

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");

        services.AddDbContext<MarketSimDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Expose the context through its abstraction, resolving the SAME scoped instance
        // (not a second context) so repositories share the unit of work.
        services.AddScoped<IMarketSimDbContext>(
            sp => sp.GetRequiredService<MarketSimDbContext>());

        return services;
    }

    #endregion
}
