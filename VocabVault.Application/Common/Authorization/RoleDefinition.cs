namespace VocabVault.Application.Common.Authorization;

public sealed record RoleDefinition(string Code, string Name, string? Description, IReadOnlyCollection<string> PermissionCodes);
