using Microsoft.EntityFrameworkCore;
using VocabVault.Application.Common.Authorization;
using VocabVault.Domain.Aggregates.User;

namespace VocabVault.Infrastructure.Persistence.Seeder;

public sealed class AuthorizationSeeder
{
    private readonly ApplicationDbContext _dbContext;

    public AuthorizationSeeder(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var permissionDefinitions = PermissionCatalog.All.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var permissions = await _dbContext.Permissions.ToListAsync(cancellationToken);
        var permissionsByCode = permissions.ToDictionary(x => x.Code, StringComparer.Ordinal);

        foreach (var definition in permissionDefinitions.Values)
        {
            if (!permissionsByCode.TryGetValue(definition.Code, out var permission))
            {
                permission = Permission.Create(definition.Code, definition.Name, definition.Resource, definition.Action, definition.Description);
                await _dbContext.Permissions.AddAsync(permission, cancellationToken);
                permissionsByCode.Add(permission.Code, permission);
            }
            else
            {
                permission.UpdateDefinition(definition.Name, definition.Resource, definition.Action, definition.Description);
            }
        }

        var roles = await _dbContext.Roles.ToListAsync(cancellationToken);
        var rolesByCode = roles.ToDictionary(x => x.Code, StringComparer.Ordinal);
        var roleDefinitions = RoleCatalog.All.ToDictionary(x => x.Code, StringComparer.Ordinal);

        foreach (var definition in roleDefinitions.Values)
        {
            var unknownCodes = definition.PermissionCodes.Where(code => !permissionDefinitions.ContainsKey(code)).ToArray();
            if (unknownCodes.Length > 0)
                throw new InvalidOperationException($"Role '{definition.Code}' references unknown permissions: {string.Join(", ", unknownCodes)}.");

            if (!rolesByCode.TryGetValue(definition.Code, out var role))
            {
                role = Role.Create(definition.Code, definition.Name, definition.Description);
                await _dbContext.Roles.AddAsync(role, cancellationToken);
                rolesByCode.Add(role.Code, role);
            }
            else
            {
                role.UpdateDefinition(definition.Name, definition.Description);
            }
        }

        var existingLinks = await _dbContext.RolePermissions.ToListAsync(cancellationToken);
        foreach (var definition in roleDefinitions.Values)
        {
            var role = rolesByCode[definition.Code];
            var desiredPermissionIds = definition.PermissionCodes.Select(code => permissionsByCode[code].Id).ToHashSet();
            var currentLinks = existingLinks.Where(x => x.RoleId == role.Id).ToList();

            foreach (var link in currentLinks.Where(x => !desiredPermissionIds.Contains(x.PermissionId)))
                _dbContext.RolePermissions.Remove(link);

            foreach (var permissionId in desiredPermissionIds.Where(id => currentLinks.All(x => x.PermissionId != id)))
                await _dbContext.RolePermissions.AddAsync(RolePermission.Create(role.Id, permissionId), cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
