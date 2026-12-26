using MediatR;
using VocabVault.Application.Features.Authorization.Commands;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Common.Results;
using VocabVault.Domain.Interfaces;

namespace VocabVault.Application.Features.Authorization.Handlers;

internal static class AuthorizationErrors
{
    public static Error NotFound(string subject) => new($"{subject}.NotFound", $"{subject} was not found.", ErrorType.NotFound);
    public static Error Conflict(string subject) => new($"{subject}.Conflict", $"{subject} is already assigned.", ErrorType.Conflict);
    public static Error Missing(string subject) => new($"{subject}.Missing", $"{subject} is not assigned.", ErrorType.Conflict);
    public static readonly Error Unauthenticated = new("Auth.Unauthenticated", "Không xác định được người dùng hiện tại.", ErrorType.Unauthorized);
}

internal static class PermissionCacheInvalidation
{
    /// <summary>Quyền của role thay đổi → xoá cache của mọi user đang giữ role đó.</summary>
    public static async Task InvalidateRoleMembersAsync(IUnitOfWork unitOfWork, IPermissionService permissionService, Guid roleId, CancellationToken cancellationToken)
    {
        var members = await unitOfWork.Repository<UserRole>().FindAsync(x => x.RoleId == roleId, cancellationToken);
        await permissionService.InvalidateAsync(members.Select(x => x.UserId));
    }
}

internal sealed class AssignRoleToUserHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<AssignRoleToUserCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(AssignRoleToUserCommand request, CancellationToken cancellationToken)
    {
        var users = unitOfWork.Repository<User>();
        var roles = unitOfWork.Repository<Role>();
        var links = unitOfWork.Repository<UserRole>();
        var user = await users.FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        if (user is null) return AuthorizationErrors.NotFound("User");
        if (!await roles.AnyAsync(x => x.Id == request.RoleId, cancellationToken)) return AuthorizationErrors.NotFound("Role");
        if (await links.AnyAsync(x => x.UserId == request.UserId && x.RoleId == request.RoleId, cancellationToken)) return AuthorizationErrors.Conflict("UserRole");
        await links.AddAsync(user.AssignRole(request.RoleId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await permissionService.InvalidateAsync(request.UserId);
        return true;
    }
}

internal sealed class RemoveRoleFromUserHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<RemoveRoleFromUserCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemoveRoleFromUserCommand request, CancellationToken cancellationToken)
    {
        var users = unitOfWork.Repository<User>();
        var links = unitOfWork.Repository<UserRole>();
        var user = await users.FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        if (user is null) return AuthorizationErrors.NotFound("User");
        var link = await links.FirstOrDefaultAsync(x => x.UserId == request.UserId && x.RoleId == request.RoleId, cancellationToken);
        if (link is null) return AuthorizationErrors.Missing("UserRole");
        user.RemoveRole(request.RoleId);
        links.Remove(link);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await permissionService.InvalidateAsync(request.UserId);
        return true;
    }
}

internal sealed class AssignPermissionToUserHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<AssignPermissionToUserCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(AssignPermissionToUserCommand request, CancellationToken cancellationToken)
    {
        var users = unitOfWork.Repository<User>();
        var permissions = unitOfWork.Repository<Permission>();
        var links = unitOfWork.Repository<UserPermission>();
        var user = await users.FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        if (user is null) return AuthorizationErrors.NotFound("User");
        if (!await permissions.AnyAsync(x => x.Id == request.PermissionId, cancellationToken)) return AuthorizationErrors.NotFound("Permission");
        if (await links.AnyAsync(x => x.UserId == request.UserId && x.PermissionId == request.PermissionId, cancellationToken)) return AuthorizationErrors.Conflict("UserPermission");
        await links.AddAsync(user.AssignPermission(request.PermissionId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await permissionService.InvalidateAsync(request.UserId);
        return true;
    }
}

internal sealed class RemovePermissionFromUserHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<RemovePermissionFromUserCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemovePermissionFromUserCommand request, CancellationToken cancellationToken)
    {
        var users = unitOfWork.Repository<User>();
        var links = unitOfWork.Repository<UserPermission>();
        var user = await users.FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        if (user is null) return AuthorizationErrors.NotFound("User");
        var link = await links.FirstOrDefaultAsync(x => x.UserId == request.UserId && x.PermissionId == request.PermissionId, cancellationToken);
        if (link is null) return AuthorizationErrors.Missing("UserPermission");
        user.RemovePermission(request.PermissionId);
        links.Remove(link);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await permissionService.InvalidateAsync(request.UserId);
        return true;
    }
}

internal sealed class AssignPermissionToRoleHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<AssignPermissionToRoleCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(AssignPermissionToRoleCommand request, CancellationToken cancellationToken)
    {
        var roles = unitOfWork.Repository<Role>();
        var permissions = unitOfWork.Repository<Permission>();
        var links = unitOfWork.Repository<RolePermission>();
        var role = await roles.FirstOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);
        if (role is null) return AuthorizationErrors.NotFound("Role");
        if (!await permissions.AnyAsync(x => x.Id == request.PermissionId, cancellationToken)) return AuthorizationErrors.NotFound("Permission");
        if (await links.AnyAsync(x => x.RoleId == request.RoleId && x.PermissionId == request.PermissionId, cancellationToken)) return AuthorizationErrors.Conflict("RolePermission");
        await links.AddAsync(role.AddPermission(request.PermissionId), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PermissionCacheInvalidation.InvalidateRoleMembersAsync(unitOfWork, permissionService, request.RoleId, cancellationToken);
        return true;
    }
}

internal sealed class RemovePermissionFromRoleHandler(IUnitOfWork unitOfWork, IPermissionService permissionService) : IRequestHandler<RemovePermissionFromRoleCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemovePermissionFromRoleCommand request, CancellationToken cancellationToken)
    {
        var roles = unitOfWork.Repository<Role>();
        var links = unitOfWork.Repository<RolePermission>();
        var role = await roles.FirstOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);
        if (role is null) return AuthorizationErrors.NotFound("Role");
        var link = await links.FirstOrDefaultAsync(x => x.RoleId == request.RoleId && x.PermissionId == request.PermissionId, cancellationToken);
        if (link is null) return AuthorizationErrors.Missing("RolePermission");
        role.RemovePermission(request.PermissionId);
        links.Remove(link);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PermissionCacheInvalidation.InvalidateRoleMembersAsync(unitOfWork, permissionService, request.RoleId, cancellationToken);
        return true;
    }
}

