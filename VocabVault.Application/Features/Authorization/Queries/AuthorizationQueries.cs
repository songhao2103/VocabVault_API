using MediatR;
using VocabVault.Application.Features.Authorization.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Authorization.Queries;

public sealed record GetPermissionsQuery : IRequest<Result<IReadOnlyCollection<PermissionDto>>>;
public sealed record GetPermissionsByResourceQuery(string Resource) : IRequest<Result<IReadOnlyCollection<PermissionDto>>>;
public sealed record GetRolesQuery : IRequest<Result<IReadOnlyCollection<RoleDto>>>;
public sealed record GetRoleByIdQuery(Guid Id) : IRequest<Result<RoleDto>>;
public sealed record GetRolePermissionsQuery(Guid RoleId) : IRequest<Result<IReadOnlyCollection<PermissionDto>>>;
public sealed record GetUserRolesQuery(Guid UserId) : IRequest<Result<IReadOnlyCollection<UserRoleDto>>>;
public sealed record GetUserDirectPermissionsQuery(Guid UserId) : IRequest<Result<IReadOnlyCollection<PermissionDto>>>;
public sealed record GetUserEffectivePermissionsQuery(Guid UserId) : IRequest<Result<IReadOnlyCollection<PermissionDto>>>;
