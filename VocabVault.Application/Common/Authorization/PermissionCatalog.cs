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
        new(PermissionCodes.Vocabulary.Import, "Import vocabulary", "Vocabulary", "Import", "Import vocabulary.")
    ];
}
