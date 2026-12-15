namespace VocabVault.Application.Common.Authorization;

public static class RoleCatalog
{
    public static IReadOnlyCollection<RoleDefinition> All { get; } =
    [
        new(RoleCodes.SuperAdmin, "Super administrator", "All permissions.", PermissionCatalog.All.Select(x => x.Code).ToArray()),
        new(RoleCodes.Admin, "Administrator", "Administrative permissions.",
        [
            PermissionCodes.User.View, PermissionCodes.User.Create, PermissionCodes.User.Update,
            PermissionCodes.User.Lock, PermissionCodes.Vocabulary.View, PermissionCodes.Vocabulary.Create,
            PermissionCodes.Vocabulary.Update, PermissionCodes.Vocabulary.Import
        ]),
        new(RoleCodes.User, "User", "Basic user permissions.",
        [PermissionCodes.User.View, PermissionCodes.Vocabulary.View])
    ];
}
