namespace VocabVault.Application.Common.Authorization;

public static class PermissionCatalog
{
    public static IReadOnlyCollection<PermissionDefinition> All { get; } =
    [
        new(PermissionCodes.User.View, "View users", "User", "View", "View users."),
        new(PermissionCodes.User.Create, "Create users", "User", "Create", "Create users."),
        new(PermissionCodes.User.Update, "Update users", "User", "Update", "Update users."),
        new(PermissionCodes.User.Delete, "Delete users", "User", "Delete", "Delete users."),
        new(PermissionCodes.User.Lock, "Lock users", "User", "Lock", "Lock users."),
        new(PermissionCodes.Vocabulary.View, "View vocabulary", "Vocabulary", "View", "View vocabulary."),
        new(PermissionCodes.Vocabulary.Create, "Create vocabulary", "Vocabulary", "Create", "Create vocabulary."),
        new(PermissionCodes.Vocabulary.Update, "Update vocabulary", "Vocabulary", "Update", "Update vocabulary."),
        new(PermissionCodes.Vocabulary.Delete, "Delete vocabulary", "Vocabulary", "Delete", "Delete vocabulary."),
        new(PermissionCodes.Vocabulary.Import, "Import vocabulary", "Vocabulary", "Import", "Import vocabulary."),
        new(PermissionCodes.Role.View, "View roles", "Role", "View", "View roles and their permissions."),
        new(PermissionCodes.Role.Manage, "Manage roles", "Role", "Manage", "Assign or remove permissions of roles."),
        new(PermissionCodes.Permission.View, "View permissions", "Permission", "View", "View the permission catalog."),
        new(PermissionCodes.UserAccess.View, "View user access", "UserAccess", "View", "View roles and permissions of users."),
        new(PermissionCodes.UserAccess.Manage, "Manage user access", "UserAccess", "Manage", "Assign or remove roles and permissions of users."),
        new(PermissionCodes.AiAssistant.Use, "Use AI assistant", "AiAssistant", "Use", "Use AI assistant features."),
        new(PermissionCodes.Exercise.Use, "Use exercises", "Exercise", "Use", "Generate and answer vocabulary exercises.")
    ];
}
