using MediatR;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Authorization.Commands;

public sealed record AssignRoleToUserCommand(Guid UserId, Guid RoleId) : IRequest<Result<bool>>;
public sealed record RemoveRoleFromUserCommand(Guid UserId, Guid RoleId) : IRequest<Result<bool>>;
public sealed record AssignPermissionToUserCommand(Guid UserId, Guid PermissionId) : IRequest<Result<bool>>;
public sealed record RemovePermissionFromUserCommand(Guid UserId, Guid PermissionId) : IRequest<Result<bool>>;
public sealed record AssignPermissionToRoleCommand(Guid RoleId, Guid PermissionId) : IRequest<Result<bool>>;
public sealed record RemovePermissionFromRoleCommand(Guid RoleId, Guid PermissionId) : IRequest<Result<bool>>;
