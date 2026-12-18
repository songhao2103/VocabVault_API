using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure.Services;

namespace VocabVault.Infrastructure.Authorization;

public static class PermissionAuthorizationDependencyInjection
{
    public static IServiceCollection AddPermissionAuthorization(this IServiceCollection services)
    {
        services.AddMemoryCache();

        // Scoped: phụ thuộc ApplicationDbContext.
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // Singleton: thay provider mặc định; không giữ state theo request.
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

        return services;
    }
}
