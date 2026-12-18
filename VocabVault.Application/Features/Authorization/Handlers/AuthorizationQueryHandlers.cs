using MediatR;
using VocabVault.Application.Features.Authorization.Dtos;
using VocabVault.Application.Features.Authorization.Queries;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Authorization.Handlers;

internal static class AuthorizationMappings
{
    public static PermissionDto ToDto(Permission x) => new(x.Id, x.Code, x.Name, x.Resource, x.Action, x.Description);
    public static RoleDto ToDto(Role x, IReadOnlyCollection<PermissionDto> permissions) => new(x.Id, x.Code, x.Name, x.Description, permissions);
}

internal sealed class GetPermissionsHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetPermissionsQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken)
        => (await unitOfWork.Repository<Permission>().FindAsync(_ => true, cancellationToken)).Select(AuthorizationMappings.ToDto).ToArray();
}

internal sealed class GetPermissionsByResourceHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetPermissionsByResourceQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetPermissionsByResourceQuery request, CancellationToken cancellationToken)
        => (await unitOfWork.Repository<Permission>().FindAsync(x => x.Resource == request.Resource, cancellationToken)).Select(AuthorizationMappings.ToDto).ToArray();
}

internal sealed class GetRolesHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetRolesQuery, Result<IReadOnlyCollection<RoleDto>>>
{
    public async Task<Result<IReadOnlyCollection<RoleDto>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var roles = await unitOfWork.Repository<Role>().FindAsync(_ => true, cancellationToken);
        var links = await unitOfWork.Repository<RolePermission>().FindAsync(_ => true, cancellationToken);
        var permissions = await unitOfWork.Repository<Permission>().FindAsync(_ => true, cancellationToken);
        var permissionMap = permissions.ToDictionary(x => x.Id, AuthorizationMappings.ToDto);
        return roles.Select(role => AuthorizationMappings.ToDto(role, links.Where(x => x.RoleId == role.Id).Select(x => permissionMap[x.PermissionId]).ToArray())).ToArray();
    }
}

internal sealed class GetRoleByIdHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetRoleByIdQuery, Result<RoleDto>>
{
    public async Task<Result<RoleDto>> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await unitOfWork.Repository<Role>().FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (role is null) return AuthorizationErrors.NotFound("Role");
        var links = await unitOfWork.Repository<RolePermission>().FindAsync(x => x.RoleId == role.Id, cancellationToken);
        var ids = links.Select(x => x.PermissionId).ToHashSet();
        var permissions = await unitOfWork.Repository<Permission>().FindAsync(x => ids.Contains(x.Id), cancellationToken);
        return AuthorizationMappings.ToDto(role, permissions.Select(AuthorizationMappings.ToDto).ToArray());
    }
}

internal sealed class GetRolePermissionsHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetRolePermissionsQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetRolePermissionsQuery request, CancellationToken cancellationToken)
    {
        if (!await unitOfWork.Repository<Role>().AnyAsync(x => x.Id == request.RoleId, cancellationToken)) return AuthorizationErrors.NotFound("Role");
        var links = await unitOfWork.Repository<RolePermission>().FindAsync(x => x.RoleId == request.RoleId, cancellationToken);
        var ids = links.Select(x => x.PermissionId).ToHashSet();
        var permissions = await unitOfWork.Repository<Permission>().FindAsync(x => ids.Contains(x.Id), cancellationToken);
        return permissions.Select(AuthorizationMappings.ToDto).ToArray();
    }
}

internal sealed class GetUserRolesHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetUserRolesQuery, Result<IReadOnlyCollection<UserRoleDto>>>
{
    public async Task<Result<IReadOnlyCollection<UserRoleDto>>> Handle(GetUserRolesQuery request, CancellationToken cancellationToken)
    {
        if (!await unitOfWork.Repository<User>().AnyAsync(x => x.Id == request.UserId, cancellationToken)) return AuthorizationErrors.NotFound("User");
        var links = await unitOfWork.Repository<UserRole>().FindAsync(x => x.UserId == request.UserId, cancellationToken);
        var ids = links.Select(x => x.RoleId).ToHashSet();
        var roles = await unitOfWork.Repository<Role>().FindAsync(x => ids.Contains(x.Id), cancellationToken);
        return roles.Select(x => new UserRoleDto(x.Id, x.Code, x.Name, x.Description)).ToArray();
    }
}

internal sealed class GetUserDirectPermissionsHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetUserDirectPermissionsQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetUserDirectPermissionsQuery request, CancellationToken cancellationToken)
    {
        if (!await unitOfWork.Repository<User>().AnyAsync(x => x.Id == request.UserId, cancellationToken)) return AuthorizationErrors.NotFound("User");
        var links = await unitOfWork.Repository<UserPermission>().FindAsync(x => x.UserId == request.UserId, cancellationToken);
        var ids = links.Select(x => x.PermissionId).ToHashSet();
        var permissions = await unitOfWork.Repository<Permission>().FindAsync(x => ids.Contains(x.Id), cancellationToken);
        return permissions.Select(AuthorizationMappings.ToDto).ToArray();
    }
}

internal sealed class GetUserEffectivePermissionsHandler(IUnitOfWork unitOfWork) : IRequestHandler<GetUserEffectivePermissionsQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetUserEffectivePermissionsQuery request, CancellationToken cancellationToken)
    {
        if (!await unitOfWork.Repository<User>().AnyAsync(x => x.Id == request.UserId, cancellationToken)) return AuthorizationErrors.NotFound("User");
        var roleIds = (await unitOfWork.Repository<UserRole>().FindAsync(x => x.UserId == request.UserId, cancellationToken)).Select(x => x.RoleId).ToHashSet();
        var rolePermissionIds = (await unitOfWork.Repository<RolePermission>().FindAsync(x => roleIds.Contains(x.RoleId), cancellationToken)).Select(x => x.PermissionId);
        var directPermissionIds = (await unitOfWork.Repository<UserPermission>().FindAsync(x => x.UserId == request.UserId, cancellationToken)).Select(x => x.PermissionId);
        var ids = rolePermissionIds.Union(directPermissionIds).ToHashSet();
        var permissions = await unitOfWork.Repository<Permission>().FindAsync(x => ids.Contains(x.Id), cancellationToken);
        return permissions.Select(AuthorizationMappings.ToDto).ToArray();
    }
}

internal sealed class GetMyPermissionsHandler(ICurrentUserService currentUser, ISender sender) : IRequestHandler<GetMyPermissionsQuery, Result<IReadOnlyCollection<PermissionDto>>>
{
    public async Task<Result<IReadOnlyCollection<PermissionDto>>> Handle(GetMyPermissionsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.GetCurrentUserId() is not { } userId) return AuthorizationErrors.Unauthenticated;
        return await sender.Send(new GetUserEffectivePermissionsQuery(userId), cancellationToken);
    }
}
