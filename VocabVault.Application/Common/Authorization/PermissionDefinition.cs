namespace VocabVault.Application.Common.Authorization;

public sealed record PermissionDefinition(string Code, string Name, string Resource, string Action, string? Description);
