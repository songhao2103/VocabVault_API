namespace VocabVault.Application.Common.Authorization;

public static class PermissionCodes
{
    public static class User
    {
        public const string View = "User.View";
        public const string Create = "User.Create";
        public const string Update = "User.Update";
        public const string Delete = "User.Delete";
        public const string Lock = "User.Lock";
    }

    public static class Vocabulary
    {
        public const string View = "Vocabulary.View";
        public const string Create = "Vocabulary.Create";
        public const string Update = "Vocabulary.Update";
        public const string Delete = "Vocabulary.Delete";
        public const string Import = "Vocabulary.Import";
    }
}
