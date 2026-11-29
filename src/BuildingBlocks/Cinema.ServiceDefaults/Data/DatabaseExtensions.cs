using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cinema.ServiceDefaults;

public static class DatabaseExtensions
{
    private const int MaxAttempts = 20;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    public static IServiceCollection AddSqlServerDbContext<TContext>(this IServiceCollection services)
        where TContext : DbContext =>
        services.AddDbContext<TContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString("Default")
                ?? throw new InvalidOperationException("The connection string 'ConnectionStrings:Default' is missing.");

            options
                .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
                .AddInterceptors(new EntityValidationInterceptor());
        });

    public static async Task InitializeDatabaseAsync<TContext>(
        this WebApplication app,
        Func<IServiceProvider, bool, Task>? seed = null)
        where TContext : DbContext
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Cinema.Database");
        bool? isNewDatabase = null;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<TContext>();

                isNewDatabase ??= !(await context.Database.GetAppliedMigrationsAsync()).Any();
                await context.Database.MigrateAsync();

                if (seed is not null)
                {
                    await seed(scope.ServiceProvider, isNewDatabase.Value);
                }

                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts)
            {
                logger.LogWarning(
                    "Database is not ready (attempt {Attempt} of {MaxAttempts}): {Message}",
                    attempt,
                    MaxAttempts,
                    exception.Message);
                await Task.Delay(RetryDelay);
            }
        }
    }
}

public sealed class EntityValidationInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Validate(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Validate(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Validate(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var changed = context.ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .Select(entry => entry.Entity);

        foreach (var entity in changed)
        {
            Validator.ValidateObject(entity, new ValidationContext(entity), validateAllProperties: true);
        }
    }
}
