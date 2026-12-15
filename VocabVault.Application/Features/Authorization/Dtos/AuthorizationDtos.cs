namespace VocabVault.Application.Features.Authorization.Dtos;

public sealed record PermissionDto(Guid Id, string Code, string Name, string Resource, string Action, string? Description);
public sealed record RoleDto(Guid Id, string Code, string Name, string? Description, IReadOnlyCollection<PermissionDto> Permissions);
public sealed record UserRoleDto(Guid RoleId, string Code, string Name, string? Description);
