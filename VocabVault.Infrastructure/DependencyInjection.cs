using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Interfaces;
using VocabVault.Infrastructure.Ai;
using VocabVault.Infrastructure.Audio;
using VocabVault.Infrastructure.Authentication;
using VocabVault.Infrastructure.Authorization;
using VocabVault.Infrastructure.Persistence;
using VocabVault.Infrastructure.Persistence.Interceptors;
using VocabVault.Infrastructure.Persistence.Repositories;
using VocabVault.Infrastructure.Persistence.Seeder;
using VocabVault.Infrastructure.Services;

namespace VocabVault.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();
        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
        });

        var redisConnection = configuration.GetConnectionString("Redis");
        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            // Không cấu hình Redis thì cache trong RAM của API.
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "vocabvault:";
            });
        }

        services.AddSingleton<ICacheService, CacheService>();

        services.AddOptions<AdminUserOption>()
            .Bind(configuration.GetSection(AdminUserOption.SectionName));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IWordRepository, WordRepository>();
        services.AddScoped<IExerciseRepository, ExerciseRepository>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddPermissionAuthorization();
        services.AddScoped<ITokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<AuthorizationSeeder>();
        services.AddJwtAuthentication(configuration);
        services.AddOptions<GoogleAuthOptions>()
                .Bind(configuration.GetSection(GoogleAuthOptions.SectionName))
                .Validate(setting => setting.ClientIds.Length > 0 &&
                                     setting.ClientIds.All(id => !string.IsNullOrEmpty(id)),
                                     "GoogleAuth:ClientIds configuration is invalid.")
                .ValidateOnStart();
        services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddAiServices(configuration);
        services.AddPronunciationAudio(configuration);

        RegisterRepositories(services);
        AddLoggingInfrastructure(configuration);

        return services;
    }

    private static void RegisterRepositories(IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // Tìm tất cả interface kế thừa IRepository<T>
        var repositoryInterfaces = assembly.GetTypes()
            .Where(type =>
                type.IsInterface &&
                type != typeof(IRepository<>) &&
                type.GetInterfaces().Any(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IRepository<>)));

        // Tìm tất cả class triển khai Repository
        var implementations = assembly.GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract);

        foreach (var repositoryInterface in repositoryInterfaces)
        {
            var implementation = implementations.FirstOrDefault(type =>
                repositoryInterface.IsAssignableFrom(type));

            if (implementation != null)
            {
                services.AddScoped(repositoryInterface, implementation);
            }
        }
    }

    private static void AddLoggingInfrastructure(IConfiguration configuration)
    {
        Log.Logger = new LoggerConfiguration()
                        .ReadFrom.Configuration(configuration)
                        .CreateLogger();
    }
}
